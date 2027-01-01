using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

static class CommunityFeedTests {
    static readonly UTF8Encoding Utf8=new UTF8Encoding(false);
    static readonly JavaScriptSerializer Json=new JavaScriptSerializer();
    static readonly CancellationToken Token=CancellationToken.None;
    static readonly DateTime Epoch=new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]
    static extern bool CreateHardLink(string link,string target,IntPtr flags);
    static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
    static string Agent(string root,string id,string skin="gemini",string alias=null,string name="测试 Agent"){
        string dir=Path.Combine(root,id);
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir,"agent.json"),Json.Serialize(new {id=alias??id,name=name,skin=skin}),Utf8);
        return Path.Combine(dir,"events.jsonl");
    }
    static string Event(DateTime at,string kind,string turn="opaque-1",params string[] items){
        var row=new Dictionary<string,object>{
            {"time",(at.ToUniversalTime()-Epoch).Ticks/TimeSpan.TicksPerMillisecond},
            {"session","private-session"},{"turn",turn},{"kind",kind}
        };
        if(items.Length>0)row.Add("items",items);
        return Json.Serialize(row)+"\n";
    }
    static void History(string root){
        string a=Agent(root,"fox"),b=Agent(root,"owl","dsh"),off=Agent(root,"wolf","codex");
        Agent(root,"antigravity");Agent(root,"dsh");Agent(root,"codex");Agent(root,"Bad");Agent(root,"wrong",alias:"fox");
        Agent(root,"unsafe",name:"name\r\nunsafe");Agent(root,"invalid","../image.png");
        Agent(root,"very_long_identifier_name_123456789");
        string script=Agent(root,"script");
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(script),"agent.json"),
            "{\"id\":\"script\",\"name\":\"x\",\"skin\":\"gemini\",\"command\":\"ignored\"}",Utf8);
        var visible=CommunityFeed.Discover(root);
        Check(String.Join(",",visible.Select(v=>v.Id))=="fox,owl,wolf","discover fixed schemas and reserved ids");
        Check(visible.Select(v=>v.Skin).SequenceEqual(new[]{"gemini","dsh","codex"}),"adapter skin choices");
        var enabled=visible.Take(2).Concat(new[]{visible[0],new CommunityAgent{Id=@"..\wolf"}}).ToArray();
        var now=DateTime.Today.AddHours(12);
        var boundary=now.Date.AddDays(-6);
        string start=Event(boundary,"start"),last=Event(now,"write","opaque-1","markdown","markdown","python");
        File.WriteAllText(a,start+Event(boundary.AddSeconds(-1),"start","old")+Event(now.AddSeconds(1),"start","future")+
            Event(now,"wait")+Event(now,"end")+Event(now,"tool")+Event(now,"unknown")+
            start.Replace("{","{\"prompt\":\"private\",")+start.Replace("{","{\"kind\":\"wait\",")+
            start.Replace("opaque-1","file/path.py")+Event(now,"write","raw","badtype")+
            Event(now,"start","extra","java")+Event(now,"write","missing")+
            new string('a',75000)+"\n"+last+start.TrimEnd(),Utf8);
        File.WriteAllText(b,start,Utf8);
        File.WriteAllText(off,start,Utf8);
        var result=CommunityFeed.Read(root,enabled,now,Token);
        Check(result.Files==2 && result.Rows.Count==3 && result.Skipped>=7,"invalid, disabled, incomplete and oversized rows");
        var fox=result.Rows.Where(r=>r.Agent=="fox").ToArray();
        Check(fox.Length==2 && fox[0].Submitted && fox[0].At==boundary && !fox[1].Submitted &&
            fox[1].Turn==fox[0].Turn && fox[1].Items.Length==3 &&
            new HashSet<string>(fox[1].Items).SetEquals(new[]{"markdown","docs","python"}),"typed history credits and local dates");
        Check(result.Rows.Single(r=>r.Agent=="owl").Turn!=fox[0].Turn &&
            result.Rows.All(r=>Regex.IsMatch(r.Turn,"^4[0-9a-f]{31}$")),"opaque identity per adapter");
        Check(!Json.Serialize(result.Rows).Contains("private") && !Json.Serialize(result.Rows).Contains("opaque-1"),
            "do not expose original identifiers");
        Check(CommunityFeed.Read(root,enabled,now,Token).Rows.Select(r=>r.Turn).SequenceEqual(result.Rows.Select(r=>r.Turn)),
            "stable replay keys");
        Check(CommunityFeed.Read(root,new CommunityAgent[0],now,Token).Rows.Count==0,"empty allowlist");
        bool cancelled=false;
        try{CommunityFeed.Read(root,enabled,now,new CancellationToken(true));}
        catch(OperationCanceledException){cancelled=true;}
        Check(cancelled,"history cancellation");
        string linked=Agent(root,"linked");
        if(CreateHardLink(linked,off,IntPtr.Zero)){
            var link=CommunityFeed.Discover(root).Where(v=>v.Id=="linked").ToArray();
            Check(CommunityFeed.Read(root,link,now,Token).Files==0,"skip multiply-linked files");
        }
        for(int i=0;i<30;i++)Agent(root,"entry"+i);
        Check(CommunityFeed.Discover(root).Length==24,"agent bound");
    }
    static List<AgentNotice> Collect(CommunityFeed feed,int milliseconds,int expected){
        var rows=new List<AgentNotice>();
        var sw=Stopwatch.StartNew();
        do{
            AgentNotice item;
            while(feed.Take(out item))rows.Add(item);
            if(rows.Count>=expected)break;
            Thread.Sleep(15);
        }while(sw.ElapsedMilliseconds<milliseconds);
        return rows;
    }
    static void Live(string root){
        string file=Agent(root,"live"),next=Agent(root,"new_agent");
        var agents=CommunityFeed.Discover(root);
        string stale=Event(DateTime.Now.AddMinutes(-1),"start","old");
        File.WriteAllText(file,stale+stale.TrimEnd(),Utf8);
        using(var feed=new CommunityFeed(root,agents)){
            string start=Event(DateTime.Now,"start");
            File.AppendAllText(file,"\n"+stale+start.TrimEnd(),Utf8);
            Check(Collect(feed,780,1).Count==0,"cold start, stale append and incomplete line");
            var t=DateTime.Now;
            File.AppendAllText(file,"\n"+Event(t,"wait")+Event(t,"busy")+Event(t,"model")+
                Event(t,"write","opaque-1","latex")+Event(t,"end"),Utf8);
            var notices=Collect(feed,3500,8);
            var edges=notices.Where(n=>n.Edge!=null).Select(n=>n.Edge).ToArray();
            Check(String.Join(",",edges.Select(e=>e.Kind))=="start,wait,busy,model,tool,end","live boundary order");
            var credits=notices.Where(n=>n.Credit!=null).Select(n=>n.Credit).ToArray();
            Check(credits.Length==2 && credits[0].Submitted && credits[1].Items.Contains("docs") &&
                credits.All(c=>c.Agent=="live"&&c.Turn==edges[0].Turn),"live credits");
            Check(edges.All(e=>e.Agent=="live"&&e.At>=feed.Since&&Regex.IsMatch(e.Session,"^5[0-9a-f]{31}$") &&
                Regex.IsMatch(e.Turn,"^4[0-9a-f]{31}$")),"session and turn namespaces");
            File.WriteAllText(next,Event(DateTime.Now,"start")+Event(DateTime.Now,"abort"),Utf8);
            var late=Collect(feed,3500,3);
            Check(late.Count==3 && late.Last().Edge.Kind=="abort" && late[0].Edge.Session!=edges[0].Session,
                "first log created after enable, independent agent and interruption");
            File.WriteAllText(file,Event(DateTime.Now,"start","replaced")+Event(DateTime.Now,"error","replaced"),Utf8);
            Check(Collect(feed,3500,3).Last().Edge.Kind=="error","truncation and failure");
            Check(Collect(feed,450,1).Count==0 && !feed.Fault,"idle polls never replay");
        }
    }
    static int Main(){
        string root=Path.Combine(Path.GetTempPath(),"Lighthouse-community-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try{
            string history=Path.Combine(root,"History"),live=Path.Combine(root,"Live");
            Check(CommunityFeed.Discover(history).Length==0 && !Directory.Exists(history),"no automatic installation");
            History(history);Live(live);
            Console.WriteLine("Community: manifests, path isolation, bounded summaries, identity, history and incremental feed passed.");
            return 0;
        }catch(Exception e){Console.WriteLine(e);return 1;}
        finally{Directory.Delete(root,true);}
    }
}
