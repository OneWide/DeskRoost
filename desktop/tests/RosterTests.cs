using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using System.Web.Script.Serialization;

static class RosterTests {
    static void Check(bool yes,string test){if(!yes)throw new Exception(test);}
    static string Id(int n){return "1"+n.ToString("x31");}
    static HistoryEntry Submit(string agent,int n,DateTime at){
        return new HistoryEntry{Agent=agent,Turn=Id(n),Submitted=true,At=at,Items=new string[0]};
    }
    static void Expect(CastChoice[] choices, int limit,params string[] ids){
        string[] actual=Roster.Seats(choices,limit).Select(c=>c.Id).ToArray();
        Check(actual.SequenceEqual(ids),"expected "+String.Join("/",ids)+", got "+String.Join("/",actual));
    }
    static void Center(){
        var c=new CastChoice{Id="codex",Connected=true,Mode="auto",Count=67,Last=10};
        var d=new CastChoice{Id="dsh",Connected=true,Mode="pin",Active=true,Count=1,Last=100};
        var g=new CastChoice{Id="antigravity",Connected=true,Mode="auto",Count=51,Last=24};
        var choices=new[]{c,d,g};
        Expect(choices,3,"dsh","codex","antigravity");
        Expect(choices,2,"codex","dsh");
        g.Count=67;
        Expect(choices,3,"codex","antigravity","dsh");
        g.Last=c.Last;
        Expect(choices,3,"dsh","codex","antigravity");
        d.Count=70;
        Expect(choices,3,"codex","dsh","antigravity");
        c.Count=60;
        Expect(choices,3,"codex","dsh","antigravity");
        d.Mode="hide";Expect(choices,3,"codex","antigravity");
        foreach(var guest in choices){guest.Mode="pin";guest.Count=0;guest.Last=0;}
        Expect(choices,3,"codex","dsh","antigravity");
        Check(choices[0]==c&&choices[1]==d&&choices[2]==g,"seating must not reorder settings");
    }
    static int Main(){
        Center();
        string path=Path.Combine(Path.GetTempPath(),"SceneTable-Roster-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        string file=Path.Combine(path,"activity.json");
        var now=DateTime.Today.AddHours(15);
        var known=new[]{"python","docs","rust"};
        var ext=new[]{new CommunityAgent{Id="editor",Name="Editor",Skin="gemini"},new CommunityAgent{Id="writer",Name="Writer",Skin="codex"}};
        var prefs=new Preferences{Dsh=true,Community=true};
        Activity a=null;
        try{
            a=new Activity(path,known);
            Func<CastChoice[]> current=()=>Roster.Choices(a,prefs,ext,now);
            Expect(current(),3);
            // A saved skin can disappear between versions. Preserve the user's
            // seat preferences and use each source's own default on reload.
            foreach(var c in current())prefs.Cast[c.Id]=new SeatPreference{Mode="pin",Skin="retired"};
            Check(prefs.Save(path),"save legacy fixture");
            prefs=Preferences.Load(path);
            var recovered=current();
            Check(recovered.All(c=>c.Mode=="pin")&&recovered.Select(c=>c.Skin).SequenceEqual(
                new[]{"codex","dsh","gemini","gemini","codex"}),"unknown skin falls back to the source default");
            prefs.Cast.Clear();
            a.Import(new[]{Submit("codex",1,now.AddMinutes(-20))},now);
            Expect(current(),3,"codex");
            a.Import(new[]{Submit("codex",1,now.AddMinutes(-18)),
                new HistoryEntry{Agent="dsh",Turn=Id(75),Items=new[]{"docs","python"},At=now}},now);
            Expect(current(),3,"codex");
            Check(a.Books==1&&a.CompanionDays==1&&current()[0].Count==1,"edits and steering do not inflate frequency");
            a.Import(new[]{Submit("editor",50,now.AddDays(-7)),Submit("dsh",2,now.AddMinutes(-12))},now);
            Expect(current(),3,"codex","dsh");
            Expect(current(),1,"dsh");
            a.Import(new[]{Submit("codex",3,now.AddMinutes(-30)),Submit("editor",4,now.AddMinutes(-9)),
                Submit("writer",5,now.AddMinutes(-1)),Submit("writer",6,now.AddMinutes(-2))},now);
            Expect(current(),3,"codex","writer","editor");
            Expect(current(),2,"codex","writer");
            Expect(current(),1,"writer");
            var edge=new TurnEdge{Kind="start",Agent="dsh",At=now,Session=Id(121),Turn=Id(120)};
            Check(a.Observe(edge,now,now),"dsh start");
            Expect(current(),1,"dsh");
            Expect(current(),3,"codex","writer","dsh");
            var settings=current();
            settings[0].Mode="pin";settings[0].Skin="gemini";
            settings.Single(c=>c.Id=="writer").Mode="hide";
            Roster.Apply(prefs,settings,2);
            Expect(current(),1,"codex");
            Expect(current(),3,"dsh","codex","editor");
            Check(prefs.Save(path),"save choices");
            prefs=Preferences.Load(path);
            Check(prefs.Seats==2&&current()[0].Skin=="gemini"&&current().Single(c=>c.Id=="writer").Mode=="hide","personalization survives restart");
            var persisted=a.Today(now);
            Check(persisted==6&&a.CompanionDays==1,"global progress unchanged by placements");
            a.Flush();
            a=new Activity(path,known);
            Check(current().Single(c=>c.Id=="writer").Count==2,"hidden source maintains history");
            Expect(Roster.Choices(a,prefs,ext,now.AddDays(7)),3,"codex");
            prefs=new Preferences{Dsh=true};
            Expect(Roster.Choices(a,prefs,ext,now.AddDays(7)),3);
            Check(a.Books==1&&a.CompanionDays==1&&a.ActiveDays("python")==1,"expiry only affects attendance");
            a.Clear();a.Flush();
            a.Import(new[]{Submit("dsh",10,now)},now);
            Expect(current(),3,"dsh");
            prefs.Dsh=false;Expect(current(),3);
            prefs.Dsh=true;
            a.Clear();a.Flush();
            string old;
            using(var sha=SHA256.Create())
                old=Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(Id(1)+"|@submit")),0,12);
            var date=(int)(now.Ticks/TimeSpan.TicksPerDay);
            File.WriteAllText(file,new JavaScriptSerializer().Serialize(new {version=2,books=7,companionDays=3,activeDays=new{},
                days=new[]{new {turns=1,date=date,companion=true,items=new string[0],marks=new[]{old}}}}));
            a=new Activity(path,known);
            Check(a.Import(new[]{Submit("codex",1,now)},now)==0,"v0.6 replay must not award extra credit");
            a.Flush();a=new Activity(path,known);
            Expect(current(),3,"codex");
            Check(current()[0].Count==1&&a.Today(now)==1&&a.CompanionDays==3&&a.Books==7,"migrate attendance only");
            for(int i=0;i<6;i++)
                a.Receive(new JavaScriptSerializer().Serialize(new{turn=Id(1),phase=i==0?"start":"tool",family="gpt",evidence="selected",items=new string[0]}),true,now);
            Check(current()[0].Count==1,"no duplicate live vote");
            a.Clear();a.Flush();Expect(current(),3);
            Console.WriteLine("Roster: 0–3 seats, most used in center, stable sides, frequency, recent ties, active work, pins, hide, skins, legacy recovery and expiry passed.");
            return 0;
        }finally{
            if(a!=null)a.Flush();
            File.Delete(file);File.Delete(Path.Combine(path,"settings.json"));Directory.Delete(path);
        }
    }
}
