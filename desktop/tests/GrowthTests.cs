using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

// Deterministic clock, synthetic IDs and an isolated save. No live pipe or Codex directory.
static class GrowthTests {
    static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
    static string Signal(string phase,int turn,params string[] items){
        return "{\"phase\":\""+phase+"\",\"turn\":\""+Key(turn)+"\",\"family\":\"gpt\","
            +"\"evidence\":\"selected\",\"items\":["+String.Join(",",items.Select(id=>"\""+id+"\""))+"]}";
    }
    static string Key(int i){return "1"+i.ToString("x31");}
    static HistoryEntry Row(DateTime t,int i,params string[] items){
        return new HistoryEntry{At=t,Turn=Key(i),Items=items};
    }
    static void Timeline(Scene scene,string home){
        var a=new Activity(home,scene.Names.Keys);
        var m=new Moments();
        var now=new DateTime(2027,1,8,14,0,0);
        try {
            Check(!m.Preview(a,"stretch",now,0)&&!m.Preview(a,"deliver",now,0),"locked previews");
            a.Receive(Signal("tool",1,"python"),true,now);
            m.LiveChange(a,0,0,now,0);
            var f=m.Sample(a,now,0,true);
            Check(f.Stage==1&&f.Hatching&&f.ArrivalFrame==0,"egg hatches on first live write");
            Check(!m.Sample(a,now,1600,true).Arriving,"one arrival only");
            a.Receive(Signal("end",1),true,now);
            Check(!m.Sample(a,now,1700,true).Stretch,"one day cannot stretch");
            now=now.AddMinutes(1);
            a.Import(Enumerable.Range(1,6).Select(i=>Row(now.AddDays(-i),i+1,"python","docs")),now);
            a.Import(Enumerable.Range(8,8).Select(i=>Row(now,i,"docs")),now);
            f=m.Sample(a,now,3000,true);
            Check(!f.Deliver&&!f.Stretch&&!f.Arriving&&f.BindingFrame<0,"import is silent");
            Check(f.Stage==3&&a.Books==14&&a.CompanionDays==7,"seven verified days");
            Check(m.Preview(a,"stretch",now,3100)&&m.Sample(a,now,3225,true).Stretch,"stretch preview");
            a.Receive(Signal("wait",16),true,now);
            Check(!m.Sample(a,now,3250,true).Stretch&&!m.Preview(a,"deliver",now,3300),"wait preempts preview");
            a.Receive(Signal("tool",16,"docs"),true,now);
            m.LiveChange(a,7,14,now,3500);
            Check(m.Sample(a,now,3625,true).BindingFrame==1&&a.Books==15,"new binding");
            a.Receive(Signal("end",16),true,now);
            f=m.Sample(a,now,3750,true);
            Check(f.Deliver&&f.Stretch&&f.FinishFrame==0,"earned interaction");
            a.Receive(Signal("end",16),true,now);
            f=m.Sample(a,now.AddMilliseconds(1500),5250,true);
            Check(f.FinishFrame==12&&f.Deliver,"repeated stop cannot restart");
            Check(!m.Sample(a,now,5300,false).Stretch&&!m.Sample(a,now,5450,true).Deliver,"hidden scene skips the rest");
            now=now.AddDays(10);
            f=m.Sample(a,now,6000,true);
            Check(f.Stage==3&&f.Sleep&&!f.Pinned,"dormant progress retained");
            a.PinPython=true;a.PythonByLamp=true;
            Check(m.Preview(a,"deliver",now,6100),"manual delivery preview after rest");
            f=m.Sample(a,now,6200,true);
            Check(f.Deliver&&f.Lamp&&!f.Sleep&&f.Pinned,"visit from rest");
            f=m.Sample(a,now,9200,true);
            Check(!f.Deliver&&f.Sleep&&a.CompanionDays==7&&a.Books==15,"preview expires without credit");
            a.Receive(Signal("tool",17,"python","docs"),true,now);
            m.LiveChange(a,0,15,now,9300);
            f=m.Sample(a,now,9300,true);
            Check(f.Arriving&&!f.Hatching,"wake up without hatching again");
            a.Receive(Signal("error",17),true,now);
            f=m.Sample(a,now,9500,true);
            Check(!f.Deliver&&!f.Stretch&&!f.Arriving,"errors take priority");
            now=now.AddMinutes(1);
            a.Receive(Signal("end",18),true,now);
            Check(!m.Sample(a,now,9700,false).Stretch&&!m.Sample(a,now,9800,true).Stretch,"no catch-up on resume");
            now=now.AddMinutes(1);
            a.Receive(Signal("end",19),true,now);
            f=m.Sample(a,now,10000,true);
            Check(f.Stretch&&!f.Deliver,"normal end");
            a.Receive(Signal("tool",19,"docs"),true,now);
            f=m.Sample(a,now,10125,true);
            Check(f.Stretch&&f.Deliver&&f.FinishFrame==1,"late live document joins end");
        } finally {a.Flush();}
    }
    static int Pixels(Bitmap b, Rectangle r){
        int n=0;
        for(int x=r.X;x<r.Right;x++)for(int y=r.Y;y<r.Bottom;y++)if(b.GetPixel(x,y).A>0)n++;
        return n;
    }
    static void Render(Scene s,string output){
        foreach(string id in s.Names.Keys.Concat(new[]{"books","dragon"}))
            using(var icon=s.Portrait(id,2))Check(Pixels(icon,new Rectangle(0,0,48,48))>0,"empty portrait "+id);
        var items=new[]{"rust","java","react","csharp","cpp","markdown","latex"};
        // Only tool events should show typing hands and code on the laptop.
        s.Paint(12,false,true,"idle",items,0);
        using(var idle=s.Frame.Clone(new Rectangle(104,105,49,18),PixelFormat.Format32bppPArgb)){
            foreach(string name in new[]{"start","model","tool"}){
                s.Paint(12,false,true,name,items,0);
                int changed=0;
                for(int y=0;y<idle.Height;y++)for(int x=0;x<idle.Width;x++)
                    if(idle.GetPixel(x,y)!=s.Frame.GetPixel(104+x,105+y))changed++;
                Check(name=="tool"?changed>100:changed==0,"typing animation mismatch: "+name);
            }
        }
        var rest=GrowthFrame.Still(3,0);
        s.Paint(12,false,true,"idle",items,15,rest);
        int absent=Pixels(s.Frame,new Rectangle(67,87,30,29));
        rest.Pinned=true;
        s.Paint(12,false,true,"idle",items,15,rest);
        Check(Pixels(s.Frame,new Rectangle(67,87,30,29))>absent,"pinned sleeper in mini mode");
        foreach(int stage in new[]{1,2,3})foreach(bool lamp in new[]{false,true})
        foreach(int days in new[]{0,1,4}){
            var v=GrowthFrame.Still(stage,days);v.Pinned=true;v.Lamp=stage>1&&lamp;
            s.Paint(13,false,false,"idle",items,14,v);
            Check(s.Frame.GetPixel(0,0).A==0,"transparent background");
        }
        var state=GrowthFrame.Still(3,5);
        state.Lamp=true;state.Stretch=state.Deliver=true;
        for(int j=0;j<24;j++){
            state.FinishFrame=j;
            s.Paint(j,true,false,"end",items,28,state);
            if(j==12)s.Save(Path.Combine(output,"Growth.png"),false,3);
            state.Lamp=false;
            s.Paint(j,false,true,"end",items,30,state);
            state.Lamp=true;
        }
        var still=GrowthFrame.Still(2,3);
        s.Paint(14,false,false,"idle",items,14,still);
        int empty=s.Frame.GetPixel(217,71).ToArgb();
        s.Paint(14,false,false,"idle",items,15,still);
        Check(s.Frame.GetPixel(217,71).ToArgb()!=empty,"gold binding at 15");
        int shelf=s.Frame.GetPixel(239,102).ToArgb();
        s.Paint(14,false,false,"idle",items,29,still);
        Check(s.Frame.GetPixel(239,102).ToArgb()!=shelf,"a full 14 loose spines");
        s.Paint(14,false,false,"idle",items,30,still);
        Check(s.Frame.GetPixel(239,102).ToArgb()==shelf,"second volume clears loose spines");
    }
    [STAThread]
    static int Main(){
        string home=Path.Combine(Path.GetTempPath(),"Lighthouse-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(home);
        try{
            using(var scene=new Scene()){
                Timeline(scene,home);
                Render(scene,AppDomain.CurrentDomain.BaseDirectory);
            }
            Console.WriteLine("Growth: previews, hidden state, priority, live milestones, sprites, sleep and book rollover passed.");
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
        finally{File.Delete(Path.Combine(home,"activity.json"));Directory.Delete(home);}
    }
}
