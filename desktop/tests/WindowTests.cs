using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

internal static class WindowTests {
    sealed class SimulatedHost : IHostProbe {
        public HostStamp[] Find(string path,DateTime startedAt){return new[]{new HostStamp{Id=1,Created=1}};}
        public bool? Alive(HostStamp stamp){return true;}
        public bool? Holds(string path,HostStamp[] original){return true;}
    }
    const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int Style(IntPtr h,int n);
    static T Field<T>(Desktop window,string name){return (T)typeof(Desktop).GetField(name,Private).GetValue(window);}
    static void Call(Desktop window,string name,params object[] args){typeof(Desktop).GetMethod(name,Private).Invoke(window,args);}
    static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
    static void Wait(int ms){var timer=Stopwatch.StartNew();while(timer.ElapsedMilliseconds<ms){Application.DoEvents();Thread.Sleep(10);}}
    static void Send(string exe,string name){
        var config=new ProcessStartInfo(exe){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true};
        using(var child=Process.Start(config)){
            child.StandardInput.Write("{\"session_id\":\"fixture-private\",\"turn_id\":\"test01\",\"hook_event_name\":\""+name+"\",\"model\":\"gpt-test\",\"tool_name\":\"apply_patch\",\"tool_input\":{\"command\":\"*** Begin Patch\\n*** Add File: C:/fixture-private/code.py\\n+foo\\n*** Update File: hello.tsx\\n+bar\\n*** Update File: readme.md\\n+x\\n*** End Patch\"}}");
            child.StandardInput.Close();Check(child.WaitForExit(4000)&&child.ExitCode==0,"hook");
        }
        Wait(190);
    }
    [STAThread]
    static int Main(string[] args){
        try{
            bool owner;
            using(var gate=new Mutex(true,@"Local\"+DesktopIdentity.PipeName+".lock",out owner)){
                if(!owner)throw new Exception("Exit existing desktop before running tests");
                Run(args);gate.ReleaseMutex();
            }
            return 0;
        }catch(Exception e){Console.WriteLine(e);return 1;}
    }
    static void Run(string[] args){
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        var local=AppDomain.CurrentDomain.BaseDirectory;
        var home=Path.Combine(local,"test-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(home);
        var hook=Path.Combine(args[0],@"CodexPlugin\plugins\lighthouse\SceneTableHook.exe");
        // The installed hook uses the current user's pipe. Parallel real
        // activity must not leak into this disposable test profile.
        var fixtureKey=CodexHistory.Key("fixture-private","test01");
        // A v0.8.2 user may have exited with animation paused.
        var prefs=new Preferences{Language=Ui.Chinese,X=96,Y=96,Located=true,Zoom=1,Pinned=false,Collect=true};prefs.Save(home);
        string settings=Path.Combine(home,"settings.json");
        File.WriteAllText(settings,File.ReadAllText(settings).Insert(1,"\"Paused\":true,"));
        try{
            using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset))
            using(var w=new Desktop(home,signal,new SimulatedHost(),line=>line.Contains(fixtureKey),new[]{home})){
                try{
                    w.Show();Wait(280);
                    Check(w.Size==new Size(256,164),"full size: "+w.Size);
                    Check((Style(w.Handle,-20)&0x8080080)==0x8080080,"alpha, toolwindow and no-activate styles");
                    Check(!Field<bool>(w,"dirty"),"UpdateLayeredWindow");
                    var art=Field<Scene>(w,"art");
                    Check(art.Frame.GetPixel(0,0).A==0&&art.Frame.GetPixel(128,119).A==255,"per-pixel transparency");
                    Call(w,"Through",true);Check((Style(w.Handle,-20)&32)!=0,"click through");
                    SignalRestore(w,signal);
                    var p=Field<Preferences>(w,"pref");
                    p.Mini=true;p.Zoom=2;Call(w,"Reposition",false);
                    Check(w.Size==new Size(288,288),"mini size: "+w.Size);
                    p.Mini=false;Call(w,"Reposition",false);
                    for(int i=0;i<3;i++)Call(w,"RebuildMenu");
                    var items=Field<ContextMenuStrip>(w,"menu").Items.OfType<ToolStripMenuItem>().ToArray();
                    var commands=items.Select(i=>i.Text).ToArray();
                    var tray=Field<NotifyIcon>(w,"tray");
                    Check(w.Text=="DeskRoost"&&tray.Visible&&tray.Text.StartsWith("DeskRoost")&&!tray.Text.Contains("\u00b7"),
                        "window and notification area use the product name");
                    Check(commands.Contains("退出 DeskRoost")&&commands.Contains("接入 dsh")&&commands.Contains("接入 Antigravity")&&
                        !commands.Any(t=>t.Contains("\u00b7")),"plain menu and agent names");
                    var more=items.Single(i=>i.Text=="更多").DropDownItems.OfType<ToolStripMenuItem>().Select(i=>i.Text).ToArray();
                    Check(more.Contains("登录 Windows 时启动")&&more.Contains("导出透明 PNG…"),"startup and export actions");
                    Check(!commands.Any(t=>t.Contains("试演")||t.Contains("暂停动画")||t.Contains("继续动画")),"retired menu actions");
                    Check(commands.Any(t=>t.StartsWith("角色与座位"))&&commands.Any(t=>t.StartsWith("成长图鉴"))&&
                        commands.Contains("大小、光线与透明度")&&commands.Contains("隐藏到托盘"),"core controls available");
                    int currentFrame=Field<int>(w,"frame");w.Pulse();
                    Check(Field<int>(w,"frame")!=currentFrame&&p.Collect&&!p.Pinned,"legacy paused setting ignored, preferences kept");
                    items.Single(i=>i.Text=="连接 Codex…").PerformClick();
                    var dialog=Field<ConnectDialog>(w,"setup");
                    Check(dialog.Visible&&dialog.Text=="DeskRoost 连接 Codex","connection window");
                    var install=(string)typeof(ConnectDialog).GetField("commands",Private).GetValue(dialog);
                    Check(install.EndsWith("codex plugin add lighthouse@scenetable-desktop"),"installed plugin ID stays compatible");
                    dialog.Close();
                    Console.WriteLine("Layered rendering, alpha, menu, zoom, click-through and recovery OK");
                    string[] demo={"python","rust","java","typescript","react","cpp","latex","art"};
                    art.Paint(12,false,false,"tool",demo,12);art.Save(Path.Combine(local,"Day.png"),false,3);
                    art.Paint(13,true,false,"wait",demo,8);art.Save(Path.Combine(local,"Night.png"),false,3);
                    art.Paint(7,false,true,"end",demo,12);art.Save(Path.Combine(local,"Mini.png"),true,3);
                    art.Paint(8,false,false,"idle",new string[0],0);art.Save(Path.Combine(local,"Empty.png"),false,2);
                    CheckGrowth(w,local);
                    Send(hook,"UserPromptSubmit");w.Pulse();
                    var a=Field<Activity>(w,"history");
                    Expect(w,"start");
                    Check(a.Today(DateTime.Now)==1,"hook start over named pipe, turns="+a.Today(DateTime.Now));
                    Send(hook,"PermissionRequest");w.Pulse();
                    Check(Field<string>(w,"phase")=="wait","permission");
                    Send(hook,"PostToolUse");Send(hook,"PostToolUse");w.Pulse();
                    Check(Field<string>(w,"phase")=="tool","tool");
                    Check(a.Items(DateTime.Now).Contains("python")&&a.Items(DateTime.Now).Contains("react")&&a.Books==1,"dedup");
                    var menu=Field<ContextMenuStrip>(w,"menu");
                    menu.Show(w,new Point(0,0));
                    Check(menu.Items[0].Text.StartsWith("工具活动")&&menu.Items[1].Text.Contains("最近信号"),"recent activity label");
                    Wait(3220);w.Pulse();
                    Check(Field<string>(w,"phase")=="idle"&&menu.Items[0].Text=="休息中"&&menu.Items[1].Text.Contains("工具活动"),
                        "missing Stop must expire in both desktop and open menu");
                    menu.Close();
                    Check(a.Books==1&&a.Today(DateTime.Now)==1,"animation timeout cannot count as a new turn");
                    Send(hook,"Stop");w.Pulse();
                    Check(Field<string>(w,"phase")=="end","stop");
                    a.Flush();Check(!File.ReadAllText(Path.Combine(home,"activity.json")).Contains("fixture-private"),"private input");
                    Console.WriteLine("Real EXE hook -> pipe -> desktop state and persisted items OK");
                    CheckImport(w,a,home);
                    // The preceding test ends with Codex's three-second
                    // interruption pose. Start the two-seat case at rest.
                    Wait(3100);Expect(w,"idle");
                    CheckDuo(w,a,home,local);
                }finally{w.Close();}
            }
            Wait(350);
            Check(Preferences.Load(home).Zoom==2&&!File.ReadAllText(settings).Contains("Paused"),"legacy flag removed on save");
        }finally{
            foreach(string name in new[]{"settings.json","activity.json"})File.Delete(Path.Combine(home,name));
            Directory.Delete(home);
        }
    }
    static void CheckDuo(Desktop w,Activity a,string home,string local){
        var previous=Environment.GetEnvironmentVariable("DSH_HOME");
        var previousCodex=Environment.GetEnvironmentVariable("CODEX_HOME");
        string root=Path.Combine(home,"sessions"),ws=Path.Combine(root,"--demo--"),session=Path.Combine(ws,"session-private");
        string file=Path.Combine(session,"session.v4.jsonl");
        Directory.CreateDirectory(session);
        var json=new System.Web.Script.Serialization.JavaScriptSerializer();
        int seq=0;
        Func<string,object,string> row=(name,payload)=>json.Serialize(new{
            type=name,seq=seq++,time=(long)(DateTime.UtcNow-new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc)).TotalMilliseconds,data=payload
        })+"\n";
        try{
            Environment.SetEnvironmentVariable("DSH_HOME",home);
            Environment.SetEnvironmentVariable("CODEX_HOME",home);
            File.WriteAllText(file,json.Serialize(new{type="session",version=4,id="session-private"})+"\n");
            int before=a.Today(DateTime.Now);
            using(var owner=new Semaphore(0,1,DshLease.Name(file))){
                w.SetDsh(true);Wait(160);
                Check(Field<string[]>(w,"skins").SequenceEqual(new[]{"codex"}),"enabling unused dsh must not seat it");
                File.AppendAllText(file,row("turn/start",new{turn=1})+row("user/message",new{source=new{kind="user"}})+row("approval/asked",new{id="a"}));
                Expect(w,"wait");
                Check(a.Today(DateTime.Now)==before+1,"dsh prompt credited");
                Check(Field<string[]>(w,"skins").SequenceEqual(new[]{"codex","dsh"})&&
                    Field<string[]>(w,"actions").SequenceEqual(new[]{"idle","wait"}),"independent dsh seat");
                ClickTaskAction(w,"仅隐藏本轮");Expect(w,"idle");
                ClickTaskAction(w,"恢复显示本轮");Expect(w,"wait");
                File.AppendAllText(file,row("turn/end",new{turn=1,reason=new{kind="completed"}}));
                Expect(w,"end");
                w.ImportWeek(false);
                for(int j=0;j<200&&Field<CancellationTokenSource>(w,"scan")!=null;j++)Wait(15);
                Check(a.Today(DateTime.Now)==before+1 && Field<string>(w,"importSummary").Contains("dsh"),"dsh replay in shared import");
                Call(w,"OpenGrowth");Wait(100);
                var album=Field<GrowthDialog>(w,"album");
                Shot(album,Path.Combine(local,"DuoAlbum.png"));album.Close();
                // Give Codex a clear lead even across a minute boundary.
                a.Import(new[]{new HistoryEntry{Agent="codex",Turn="1"+new string('f',31),Submitted=true,
                    At=DateTime.Now.AddDays(-1),Items=new string[0]}},DateTime.Now);
                CheckCommunity(w,a,home);
                CheckAntigravity(w,a,home);
            }
            Console.WriteLine("Desktop: dsh live seat, menu hide/restore, end, merged import and growth UI passed.");
        }finally{
            w.SetDsh(false);
            Environment.SetEnvironmentVariable("DSH_HOME",previous);
            Environment.SetEnvironmentVariable("CODEX_HOME",previousCodex);
            File.Delete(file);Directory.Delete(session);Directory.Delete(ws);Directory.Delete(root);
        }
    }
    static void CheckAntigravity(Desktop w,Activity a,string home){
        string brain=Path.Combine(home,"brain"),chat=Path.Combine(brain,Guid.NewGuid().ToString("D"));
        string system=Path.Combine(chat,".system_generated"),logs=Path.Combine(system,"logs");
        Directory.CreateDirectory(logs);
        string file=Path.Combine(logs,"transcript.jsonl");
        var json=new System.Web.Script.Serialization.JavaScriptSerializer();
        int before=a.Today(DateTime.Now);
        try{
            File.WriteAllText(file,"");
            w.SetAntigravity(true);Wait(160);
            Check(Field<string[]>(w,"skins").Length==2,"empty Antigravity does not need a seat");
            var stamp=DateTime.UtcNow.ToString("o");
            File.AppendAllText(file,json.Serialize(new{step_index=0,source="USER_EXPLICIT",type="USER_INPUT",status="DONE",created_at=stamp})+"\n"+
                json.Serialize(new{step_index=1,type="PLANNER_RESPONSE",status="DONE",model="claude-test",created_at=stamp})+"\n");
            for(int n=0;n<120&&a.Today(DateTime.Now)==before;n++)Wait(40);
            Check(a.Today(DateTime.Now)==before+1&&Field<string[]>(w,"skins").SequenceEqual(new[]{"dsh","codex","gemini"}),"Antigravity independent seat");
            Check(Field<string>(w,"latest").Contains("Antigravity (Claude)"),"model family belongs to current source");
            File.AppendAllText(file,json.Serialize(new{step_index=2,type="PLANNER_RESPONSE",status="DONE",model="gemini-test",created_at=DateTime.UtcNow.ToString("o")})+"\n");
            for(int n=0;n<50&&!Field<string>(w,"latest").Contains("Gemini");n++)Wait(40);
            Check(Field<string>(w,"latest").Contains("Antigravity (Gemini)")&&a.Today(DateTime.Now)==before+1,"model change reuses seat and turn");
            w.ImportWeek(false);
            for(int n=0;n<200&&Field<CancellationTokenSource>(w,"scan")!=null;n++)Wait(15);
            Check(a.Today(DateTime.Now)==before+1&&Field<string>(w,"importSummary").Contains("Antigravity"),"Antigravity import merges");
            foreach(int i in new[]{3,4})
                File.AppendAllText(file,json.Serialize(new{step_index=i,type="USER_INPUT",source="USER_EXPLICIT",
                    status="DONE",created_at=DateTime.UtcNow.ToString("o")})+"\n");
            for(int n=0;n<70&&a.Today(DateTime.Now)!=before+3;n++)Wait(40);
            Check(a.Today(DateTime.Now)==before+3&&Field<string[]>(w,"skins").SequenceEqual(new[]{"codex","gemini","dsh"})&&
                Field<string[]>(w,"actions")[1]=="start","new leader automatically moves to center with its own action");
            Console.WriteLine("Desktop: Antigravity feed, model switch, import and live center seat reassignment passed.");
        }finally{
            w.SetAntigravity(false);
            File.Delete(file);Directory.Delete(logs);Directory.Delete(system);Directory.Delete(chat);Directory.Delete(brain);
        }
        Check(Field<string[]>(w,"skins").Length==2&&a.Today(DateTime.Now)==before+3,"Antigravity opt-out keeps shared progress");
    }
    static void CheckCommunity(Desktop w,Activity a,string home){
        string root=Path.Combine(home,"Community"),folder=Path.Combine(root,"writer");
        string meta=Path.Combine(folder,"agent.json"),events=Path.Combine(folder,"events.jsonl");
        var json=new System.Web.Script.Serialization.JavaScriptSerializer();
        Directory.CreateDirectory(folder);
        try{
            int before=a.Today(DateTime.Now);
            File.WriteAllText(meta,json.Serialize(new{id="writer",name="Writer",skin="gemini"}));
            w.SetCommunity(true);
            Check(Field<string[]>(w,"skins").Length==2,"no placeholder for an unused adapter");
            var start=new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc);
            Action<string> send=kind=>File.AppendAllText(events,json.Serialize(new{
                time=(long)(DateTime.UtcNow-start).TotalMilliseconds,session="s1",turn="t1",kind=kind
            })+"\n");
            send("start");
            for(int i=0;i<60&&Field<string[]>(w,"skins").Length<3;i++)Wait(40);
            Check(a.Today(DateTime.Now)==before+1&&Field<string[]>(w,"skins").SequenceEqual(new[]{"dsh","codex","gemini"}),"third seat from adapter");
            send("wait");Expect(w,"wait");
            send("end");Expect(w,"end");
            w.ImportWeek(false);
            for(int n=0;n<200&&Field<CancellationTokenSource>(w,"scan")!=null;n++)Wait(15);
            Check(a.Today(DateTime.Now)==before+1,"all sources share import deduplication");
            Console.WriteLine("Desktop: 1/2/3 automatic seats, no placeholders and community ingestion passed.");
        }finally{
            w.SetCommunity(false);
            File.Delete(events);File.Delete(meta);
            Directory.Delete(folder);Directory.Delete(root);
        }
    }
    static T Part<T>(GrowthDialog album,string name){
        return (T)typeof(GrowthDialog).GetField(name,Private).GetValue(album);
    }
    static void Shot(GrowthDialog album,string path){
        using(var b=new Bitmap(album.Width,album.Height)){
            album.DrawToBitmap(b,new Rectangle(Point.Empty,b.Size));
            b.Save(path,System.Drawing.Imaging.ImageFormat.Png);
        }
    }
    static void SwitchLanguage(Desktop w,string option){
        Call(w,"RebuildMenu");
        var menu=Field<ContextMenuStrip>(w,"menu");
        var lang=menu.Items.OfType<ToolStripMenuItem>().Single(i=>i.Text.Contains("Language"));
        lang.DropDownItems.OfType<ToolStripMenuItem>().Single(i=>i.Text==option).PerformClick();
        Wait(80);
        Call(w,"RebuildMenu");
        var updated=menu.Items.OfType<ToolStripMenuItem>().Single(i=>i.Text.Contains("Language"));
        Check(updated.DropDownItems.OfType<ToolStripMenuItem>().Single(i=>i.Checked).Text==option,"checked language");
    }
    static GrowthDialog CheckEnglish(Desktop w,string local,GrowthDialog previous){
        Call(w,"OpenSetup");Wait(50);
        var originalSetup=Field<ConnectDialog>(w,"setup");
        SwitchLanguage(w,"English");
        Check(previous.IsDisposed&&originalSetup.IsDisposed,"refresh open dialogs");
        var setup=Field<ConnectDialog>(w,"setup");
        Check(setup.Text=="DeskRoost Connect Codex","English setup");
        setup.Close();
        var album=Field<GrowthDialog>(w,"album");
        var menu=Field<ContextMenuStrip>(w,"menu");
        var entries=menu.Items.OfType<ToolStripMenuItem>().Select(i=>i.Text).ToArray();
        Check(Ui.En&&entries.Contains("Connect Codex…")&&entries.Contains("Track file writes")&&
            entries.Any(t=>t.StartsWith("Growth Journal"))&&entries.Contains("Exit DeskRoost"),"English menu");
        Check(Field<Scene>(w,"art").Names["docs"]=="Documents"&&album.Text=="DeskRoost Growth Journal","English journal");
        Check(Preferences.Load(Field<string>(w,"directory")).Language==Ui.English,"English persisted");
        var list=Part<ListBox>(album,"roster");
        list.SelectedItem="C++";
        Check(Part<Button[]>(album,"awards").All(b=>b.Enabled),"keepsakes intact");
        Shot(album,Path.Combine(local,"Awards.en.png"));
        list.SelectedItem="Go";
        Shot(album,Path.Combine(local,"Recovery.en.png"));
        return album;
    }
    static void CheckGrowth(Desktop w,string local){
        var a=Field<Activity>(w,"history");
        var now=DateTime.Now;
        var rows=Enumerable.Range(0,28).Select(i=>new HistoryEntry{
            At=now.AddDays(-(i%5)),Turn="1"+(i+1).ToString("x31"),
            Items=new[]{"docs","typescript"}
                .Concat(i%5<3?new[]{"python","react"}:new[]{"latex","css"})
                .Concat(i<21?new[]{"rust"}:new[]{"html"})
                .Concat(i<14?new[]{"java"}:new[]{"markdown"})
                .Concat(i<9?new[]{"csharp"}:new[]{"cpp"}).ToArray()
        }).ToArray();
        a.Import(rows,now);
        Call(w,"RebuildMenu");
        var entry=Field<ContextMenuStrip>(w,"menu").Items.OfType<ToolStripMenuItem>()
            .Single(item=>item.Text.StartsWith("成长图鉴"));
        entry.PerformClick();Wait(60);
        var album=Field<GrowthDialog>(w,"album");
        Check(album.Visible&&album.Text=="DeskRoost 成长图鉴"&&a.CompanionDays==5&&a.Books==28,"growth menu");
        var list=Part<ListBox>(album,"roster");
        var stick=Part<Button>(album,"stick");
        var preview=Part<Button>(album,"show");
        var forms=Part<Button[]>(album,"forms");
        var awards=Part<Button[]>(album,"awards");
        Check(list.Visible&&list.Items.Count==Partners.Ids.Length&&list.SelectedIndex==0&&
            (string)list.SelectedItem=="TypeScript"&&a.WriteTurns("typescript",now)==28,"weekly leader selected");
        Check((string)list.Items[1]=="Rust"&&a.WriteTurns("rust",now)==21,"ordered by successful turns");
        Check(forms.Count(b=>b.Enabled)==2&&!awards.Any(b=>b.Enabled),"only earned cards can be previewed");
        list.SelectedItem="Go";
        Check(!stick.Enabled&&!preview.Enabled&&!forms.Any(b=>b.Enabled)&&String.IsNullOrEmpty(a.PinnedPartner),
            "locked collection is view only");
        list.SelectedItem="Python";
        Check(!Part<Button>(album,"deliver").Visible&&stick.Enabled&&preview.Enabled,"bookmarks still locked");
        stick.PerformClick();Wait(45);
        Check(a.PinnedPartner=="python"&&a.Front(now)=="python"&&Field<GrowthFrame>(w,"growth").Partner=="python",
            "pin changes the live desk");
        Part<RadioButton>(album,"lamp").PerformClick();Wait(50);
        Check(a.PythonByLamp&&Field<GrowthFrame>(w,"growth").Lamp,"location change paints immediately");
        Part<Button>(album,"automatic").PerformClick();Wait(45);
        Check(String.IsNullOrEmpty(a.PinnedPartner)&&a.Front(now)=="typescript"&&(string)list.SelectedItem=="TypeScript",
            "restore automatic ranking");
        list.SelectedItem="Rust";preview.PerformClick();Wait(80);
        Check(Field<GrowthFrame>(w,"growth").Partner=="rust"&&a.Front(now)=="typescript"&&
            a.WriteTurns("rust",now)==21&&a.ActiveDays("rust")==5,"temporary preview never credits work");
        Part<Button>(album,"journal").PerformClick();Wait(60);
        Check(!Part<Button>(album,"stretch").Visible&&Part<Button>(album,"journal").Text.Contains("12"),"journal list");
        Shot(album,Path.Combine(local,"Journal.png"));
        Part<Button>(album,"home").PerformClick();Wait(40);
        Check(!list.Visible&&!forms.Concat(awards).Any(b=>b.Visible)&&Part<Button>(album,"stretch").Visible,
            "diary shows only its own unlocked actions");
        Shot(album,Path.Combine(local,"Home.png"));
        Part<Button>(album,"stretch").PerformClick();Wait(160);
        Check(Field<GrowthFrame>(w,"growth").Stretch&&a.Books==28&&a.Today(DateTime.Now)==0,
            "preview shows with no fake history");
        // Replay an archive while the album is open. The older dates should
        // unlock the collection without moving anyone up the weekly ranking.
        var older=Enumerable.Range(7,400).Select(i=>new HistoryEntry{
            At=now.AddDays(-i),Turn="1"+(i+1000).ToString("x31"),
            Items=new[]{"cpp"}.Concat(i>=31&&i<=90?new[]{"go"}:new string[0])
                .Concat(i<32?new[]{"typescript"}:new string[0]).ToArray()
        }).ToArray();
        a.ImportArchive(older,now);
        typeof(GrowthDialog).GetMethod("UpdateAlbum",Private).Invoke(album,null);
        Part<Button>(album,"partners").PerformClick();
        list.SelectedItem="TypeScript";
        Check(a.Front(now)=="typescript"&&a.ActiveDays("typescript")==30&&awards.Count(b=>b.Enabled)==2,
            "archive synchronizes the open album");
        Shot(album,Path.Combine(local,"Album.png"));
        list.SelectedItem="Go";
        var sleep=a.Progress("go",now);
        Check(sleep.Level==0&&sleep.Best==3&&sleep.Away==29&&sleep.RecoverDays==3&&sleep.Days==60&&
            forms.All(b=>b.Enabled)&&awards.Count(b=>b.Enabled)==3,"hibernating partner retains earned cards");
        Shot(album,Path.Combine(local,"Recovery.png"));
        preview.PerformClick();Wait(50);
        var current=Field<GrowthFrame>(w,"growth");
        Check(current.Previewing&&current.Partner=="go"&&current.Level==0,"current preview preserves sleep");
        forms[2].PerformClick();Wait(50);
        current=Field<GrowthFrame>(w,"growth");
        Check(current.Previewing&&current.Partner=="go"&&current.Level==3&&current.Rank==0,
            "replay a collected stage during sleep");
        awards[0].PerformClick();Wait(50);
        current=Field<GrowthFrame>(w,"growth");
        Check(current.Previewing&&current.Partner=="go"&&current.Rank==1&&current.ShowTrick,
            "play the earned animation");
        list.SelectedItem="C++";
        Check(awards.All(b=>b.Enabled)&&awards[4].AccessibleName.Contains("365"),"anniversary unlocked");
        Shot(album,Path.Combine(local,"Awards.png"));
        awards[4].PerformClick();Wait(50);
        current=Field<GrowthFrame>(w,"growth");
        Check(current.Previewing&&current.Partner=="cpp"&&current.Rank==5&&a.Progress("go",now).Level==0&&
            a.ActiveDays("go")==60&&a.Books==28&&a.Front(now)=="typescript","reward previews never restore or credit");
        list.SelectedItem="Go";
        album=CheckEnglish(w,local,album);
        list=Part<ListBox>(album,"roster");
        awards=Part<Button[]>(album,"awards");
        a.Import(new[]{new HistoryEntry{At=now,Turn="2"+new string('1',31),Items=new[]{"go"}}},now);
        typeof(GrowthDialog).GetMethod("UpdateAlbum",Private).Invoke(album,null);
        var restored=a.Progress("go",now);
        Check((string)list.SelectedItem=="Go"&&restored.Level==1&&restored.RecoverDays==2&&restored.Away==0&&
            awards.Count(b=>b.Enabled)==3,"one active day restores one stage, preserving the selection and rewards");
        Shot(album,Path.Combine(local,"Reviving.en.png"));
        SwitchLanguage(w,"简体中文");
        album=Field<GrowthDialog>(w,"album");
        Check(!Ui.En&&album.Text=="DeskRoost 成长图鉴"&&a.Front(now)=="typescript"&&a.Books==28&&
            a.Progress("go",now).Level==1&&a.Progress("go",now).Rank==3,"language round trip preserves growth");
        Part<ListBox>(album,"roster").SelectedItem="Go";
        Shot(album,Path.Combine(local,"Reviving.png"));
        album.Close();Wait(40);
        Check(album.IsDisposed,"album closes");
        a.Clear();a.Flush();
        Field<Moments>(w,"moments").Cancel();w.Pulse();
        Console.WriteLine("Growth dialog: ranking, pin, auto, previews, locations, journal, diary, sleep and awards OK");
    }
    static void CheckImport(Desktop w,Activity a,string home){
        var previous=Environment.GetEnvironmentVariable("CODEX_HOME");
        var dir=Path.Combine(home,"sessions");
        var file=Path.Combine(dir,"rollout-test.jsonl");
        Directory.CreateDirectory(dir);
        try{
            Environment.SetEnvironmentVariable("CODEX_HOME",home);
            var changes=new System.Collections.Generic.Dictionary<string,object>{
                {"fixture-private-test.tex",new {type="add"}},{"fixture-private-test.rs",new {type="update"}}
            };
            var line=new {timestamp=DateTime.UtcNow.AddMinutes(-2).ToString("o"),type="event_msg",
                payload=new {type="item_completed",thread_id="scene-test",turn_id="before-activation",
                    item=new {type="FileChange",status="completed",changes=changes}}};
            File.WriteAllText(file,new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(line));
            for(int i=0;i<2;i++){
                w.ImportWeek(false);
                for(int j=0;j<200&&Field<CancellationTokenSource>(w,"scan")!=null;j++)Wait(15);
                Check(Field<string[]>(w,"items").Contains("rust")&&a.Books==2&&a.Today(DateTime.Now)==1,"history UI");
                Check(Field<string[]>(w,"items").Contains("latex"),"new items not painted");
            }
            Console.WriteLine("Desktop: import, scene refresh, duplicate suppression and live counts OK");
            CheckFeed(w,a,file);
        }finally{
            if(Field<TaskFeed>(w,"tasks")!=null)w.SetTaskFollow(false);
            Environment.SetEnvironmentVariable("CODEX_HOME",previous);
            File.Delete(file);Directory.Delete(dir);
        }
    }
    static string Boundary(string type,string turn,int seconds=0){
        return new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(new {
            timestamp=DateTime.UtcNow.AddSeconds(seconds).ToString("o"),type="event_msg",
            payload=new { type=type, turn_id=turn }
        })+"\n";
    }
    static void Expect(Desktop w,string phase) {
        for(int k=0;k<90&&Field<string>(w,"phase")!=phase;k++)Wait(35);
        Check(Field<string>(w,"phase")==phase,"wanted "+phase+" got "+Field<string>(w,"phase"));
    }
    static void ClickTaskAction(Desktop w,string text){
        Call(w,"RebuildMenu");
        var menu=Field<ContextMenuStrip>(w,"menu").Items.OfType<ToolStripMenuItem>().Single(i=>i.Text.StartsWith("对话状态"));
        var row=menu.DropDownItems.OfType<ToolStripMenuItem>().Single(i=>i.HasDropDownItems);
        row.DropDownItems.OfType<ToolStripMenuItem>().Single(i=>i.Text==text).PerformClick();
    }
    static void CheckFeed(Desktop w, Activity a, string file){
        var before=a.CompanionDays;
        File.WriteAllText(file,"{\"type\":\"session_meta\",\"payload\":{\"id\":\"fixture-private\",\"source\":\"cli\"}}\n"+
            Boundary("task_started","in-flight",-900));
        w.SetTaskFollow(true);
        Expect(w,"busy");
        Check(Field<string>(w,"latest").Contains("任务进行中"),"recover task after 15 minutes of silence");
        File.AppendAllText(file,Boundary("task_complete","in-flight"));
        Expect(w,"end");
        File.AppendAllText(file,Boundary("task_started","another"));
        Expect(w,"busy");
        Wait(3250);
        Check(a.Phase(DateTime.Now)=="busy","tool pulse expiry must not hide ongoing work");
        ClickTaskAction(w,"仅隐藏本轮");
        Expect(w,"idle");
        ClickTaskAction(w,"恢复显示本轮");
        Expect(w,"busy");
        File.AppendAllText(file,Boundary("turn_aborted","another"));
        Expect(w,"abort");
        Check(a.EndOrder(DateTime.Now)==0,"no success on interruption");
        Check(a.CompanionDays==before&&a.Books==2&&a.Today(DateTime.Now)==1,"log feed cannot earn progress");
        w.SetTaskFollow(false);
        Check(Field<TaskFeed>(w,"tasks")==null,"dispose listener");
        Console.WriteLine("Desktop: log watcher, long quiet task, live append, stop and abort passed.");
    }
    static void SignalRestore(Desktop w,EventWaitHandle signal){
        w.Hide();signal.Set();w.Pulse();Wait(30);
        Check(w.Visible&&(Style(w.Handle,-20)&32)==0,"tray restore");
    }
}
