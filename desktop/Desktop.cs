using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Diagnostics;
using Microsoft.Win32;

internal sealed class Desktop : Form {
    internal const string Brand="DeskRoost";
    const int Layered=0x80000,ToolWindow=0x80,PassThrough=0x20,NoActivate=0x08000000;
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int GetStyle(IntPtr h,int n);
    [DllImport("user32.dll",EntryPoint="SetWindowLongW")] static extern int SetStyle(IntPtr h,int n,int value);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
    readonly Scene art;
    readonly Surface surface=new Surface();
    readonly System.Windows.Forms.Timer ticker=new System.Windows.Forms.Timer{Interval=125};
    readonly Stopwatch elapsed=Stopwatch.StartNew();
    readonly Preferences pref;
    readonly Signals inbox;
    readonly Predicate<string> acceptSignal;
    TaskFeed tasks;
    DshFeed dsh;
    AntigravityFeed ag;
    readonly string[] agRoots;
    CommunityFeed community;
    CommunityAgent[] plugins=new CommunityAgent[0];
    string PluginData {get{return Path.Combine(directory,"Community");}}
    CastChoice[] seated=new CastChoice[0];
    string[] skins=new string[0],actions=new string[0];
    long checkSeats;
    readonly IHostProbe hostProbe;
    readonly Activity history;
    readonly Moments moments=new Moments();
    GrowthFrame growth;
    readonly string directory;
    readonly NotifyIcon tray;
    readonly ContextMenuStrip menu;
    ToolStripMenuItem statusLine,signalLine;
    readonly EventWaitHandle wake;
    readonly Icon lamp;
    bool dragging,dirty=true,locked,failed,closing;
    Point anchor,origin;
    int frame;
    string phase="idle";
    string[] items=new string[0];
    string latest;
    int day;
    ConnectDialog setup;
    GrowthDialog album;
    CancellationTokenSource scan;
    string importSummary;
    public static string PluginRoot { get {return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"CodexPlugin");}}
    public Desktop(string data,EventWaitHandle signal,IHostProbe probe=null,Predicate<string> acceptSignal=null,string[] antigravityRoots=null) {
        agRoots=antigravityRoots??AntigravityHistory.Roots;
        hostProbe=probe;
        this.acceptSignal=acceptSignal;
        directory=data; wake=signal; pref=Preferences.Load(directory);
        Ui.Use(pref.Language);
        art=new Scene();
        latest=Ui.T("等待第一轮工作","Waiting for the first task");
        history=new Activity(directory,art.Names.Keys);
        items=history.Items(DateTime.Now);
        day=DateTime.Today.DayOfYear;
        Text=Brand;
        FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
        ShowInTaskbar=false; AutoScaleMode=AutoScaleMode.None;
        TopMost=pref.Pinned;
        Cursor=Cursors.SizeAll;
        lamp=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Icon=lamp;
        var screen=pref.Located?Screen.FromPoint(new Point(pref.X,pref.Y)):Screen.PrimaryScreen;
        var work=screen.WorkingArea;
        Size=Target(work);
        Location=Keep(pref.Located?new Point(pref.X,pref.Y):Corner(work),work,Size);
        menu=new ContextMenuStrip();
        menu.ShowImageMargin=true;
        menu.Font=new Font("Microsoft YaHei UI",9f);
        menu.Renderer=new ToolStripProfessionalRenderer(new NightColors()){RoundedEdges=false};
        menu.BackColor=NightColors.Bg;
        menu.ForeColor=NightColors.Text;
        menu.Opening+=(s,e)=>RebuildMenu();
        tray=new NotifyIcon{Icon=lamp,Visible=true,ContextMenuStrip=menu,Text=Text};
        tray.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left)Reveal();};
        inbox=new Signals();
        SystemEvents.DisplaySettingsChanged+=DisplayChanged;
        SystemEvents.SessionSwitch+=SessionChanged;
        ticker.Tick+=(s,e)=>Pulse();
    }
    protected override bool ShowWithoutActivation{get{return true;}}
    protected override CreateParams CreateParams{get{
        var p=base.CreateParams;
        p.ExStyle |= Layered|ToolWindow|NoActivate;
        if(pref!=null&&pref.Through)p.ExStyle|=PassThrough;
        return p;
    }}
    protected override void OnPaintBackground(PaintEventArgs e){}
    protected override void OnPaint(PaintEventArgs e){}
    protected override void OnShown(EventArgs e){
        if(pref.FollowTasks)BeginTaskFeed();
        if(pref.Dsh)BeginDsh();
        if(pref.Antigravity)BeginAntigravity();
        if(pref.Community)BeginCommunity();
        base.OnShown(e); Pulse();ticker.Start();
        if(!pref.Located)tray.ShowBalloonTip(5000,Brand+Ui.T(" 已启动"," is ready"),Ui.T("右键接入工具，再补录近 7 天布景。可在「角色与座位」里自定义出场。","Right-click to connect agents and import the last 7 days. Pick your lineup in Characters and Seats."),ToolTipIcon.Info);
    }
    void BeginTaskFeed(){
        try{tasks=new TaskFeed(CodexHistory.Sessions,hostProbe);}
        catch(Exception){tasks=null;}
    }
    void BeginDsh(){
        try{dsh=new DshFeed(DshHistory.Sessions);}
        catch(Exception){dsh=null;}
    }
    internal void SetDsh(bool enable){
        if(dsh!=null){dsh.Dispose();dsh=null;}
        if(scan!=null)scan.Cancel();
        if(album!=null&&!album.IsDisposed)album.Close();
        history.ForgetTasks("dsh");
        pref.Dsh=enable;
        if(enable)BeginDsh();
        Save();dirty=true;Pulse();
    }
    void BeginAntigravity(){
        try{ag=new AntigravityFeed(agRoots);}
        catch(Exception){ag=null;}
    }
    internal void SetAntigravity(bool enable){
        if(ag!=null){ag.Dispose();ag=null;}
        if(scan!=null)scan.Cancel();
        if(album!=null&&!album.IsDisposed)album.Close();
        history.ForgetTasks("antigravity");
        pref.Antigravity=enable;
        if(enable)BeginAntigravity();
        Save();dirty=true;Pulse();
    }
    internal void SetTaskFollow(bool enable){
        if(tasks!=null){tasks.Dispose();tasks=null;}
        history.ForgetTasks("codex");
        pref.FollowTasks=enable;
        if(enable)BeginTaskFeed();
        Save();dirty=true;Pulse();
    }
    void BeginCommunity(){
        try{
            plugins=CommunityFeed.Discover(PluginData);
            if(plugins.Length>0)community=new CommunityFeed(PluginData,plugins);
        }catch(Exception){community=null;}
    }
    internal void SetCommunity(bool enable){
        if(scan!=null)scan.Cancel();
        if(community!=null){community.Dispose();community=null;}
        foreach(var a in plugins)history.ForgetTasks(a.Id);
        plugins=new CommunityAgent[0];pref.Community=enable;
        if(enable)BeginCommunity();
        Save();dirty=true;Pulse();
    }
    void OpenFolder(string path){
        try{
            if(path==PluginData)Directory.CreateDirectory(path);
            if(!Directory.Exists(path))throw new DirectoryNotFoundException();
            Process.Start(new ProcessStartInfo(path){UseShellExecute=true});
        }catch(Exception){MessageBox.Show(Ui.T("无法打开目录，请检查安装位置和访问权限。","Could not open this folder. Check its location and permissions."),Text);}
    }
    string AgentName(string id){
        if(id=="codex")return "Codex";
        if(id=="dsh")return "dsh";
        if(id=="antigravity")return "Antigravity";
        var info=plugins.FirstOrDefault(p=>p.Id==id);
        return info==null?id:info.Name;
    }
    void OpenCast(){
        var choices=Roster.Choices(history,pref,plugins,DateTime.Now);
        using(var dialog=new CastDialog(art,choices,pref.Seats)){
            dialog.Icon=lamp;
            if(dialog.ShowDialog()!=DialogResult.OK||closing)return;
            Roster.Apply(pref,dialog.Choices,dialog.Limit);
        }
        Save();dirty=true;Pulse();
    }
    void DisplayChanged(object sender,EventArgs e){
        if(!closing&&IsHandleCreated)BeginInvoke((Action)(()=>Reposition(false)));
    }
    void SessionChanged(object s,SessionSwitchEventArgs e){
        if(closing||!IsHandleCreated)return;
        BeginInvoke((Action)(()=>{if(e.Reason==SessionSwitchReason.SessionLock)locked=true;
            if(e.Reason==SessionSwitchReason.SessionUnlock){locked=false;dirty=true;}}));
    }
    Point Corner(Rectangle work){return new Point(work.Right-Width-22,work.Bottom-Height-14);}
    static Point Keep(Point p,Rectangle work,Size size){
        return new Point(Math.Max(work.Left,Math.Min(p.X,work.Right-size.Width)),Math.Max(work.Top,Math.Min(p.Y,work.Bottom-size.Height)));
    }
    Rectangle Area {get{return pref.Mini?Scene.Mini:Scene.Full;}}
    int Zoom(Rectangle work){return Math.Max(1,Math.Min(pref.Zoom,Math.Min(work.Width/Area.Width,work.Height/Area.Height)));}
    Size Target(Rectangle work){int z=Zoom(work);return new Size(Area.Width*z,Area.Height*z);}
    void Save(){
        pref.X=Left;pref.Y=Top;pref.Located=true;
        failed=!pref.Save(directory);
    }
    void Reposition(bool reset){
        var work=(reset?Screen.PrimaryScreen:Screen.FromControl(this)).WorkingArea;
        var p=new Point(Right,Bottom);
        Size=Target(work);
        Location=Keep(reset?Corner(work):new Point(p.X-Width,p.Y-Height),work,Size);
        dirty=true;Save();UpdateScene();
    }
    void Through(bool value){
        pref.Through=value;
        int ex=GetStyle(Handle,-20);
        SetStyle(Handle,-20,value?(ex|PassThrough):(ex&~PassThrough));
        SetWindowPos(Handle,IntPtr.Zero,0,0,0,0,0x37);
        Save();dirty=true;
    }
    void Reveal(){
        if(!Visible)Show();
        Through(false);Reposition(false);
    }
    protected override void OnMouseDown(MouseEventArgs e) {
        base.OnMouseDown(e);
        if(e.Button==MouseButtons.Left&&e.Clicks==1){
            dragging=true;anchor=Cursor.Position;origin=Location;Capture=true;
        }
    }
    protected override void OnMouseMove(MouseEventArgs e) {
        base.OnMouseMove(e);if(!dragging)return;
        var p=Cursor.Position;
        Location=Keep(new Point(origin.X+p.X-anchor.X,origin.Y+p.Y-anchor.Y),Screen.FromPoint(p).WorkingArea,Size);
    }
    protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);if(dragging&&!Capture){dragging=false;Save();}}
    protected override void OnMouseUp(MouseEventArgs e){
        base.OnMouseUp(e);
        if(dragging){dragging=false;Capture=false;Save();}
        if(e.Button==MouseButtons.Right)menu.Show(Cursor.Position);
    }
    protected override void OnMouseDoubleClick(MouseEventArgs e){
        base.OnMouseDoubleClick(e);if(e.Button==MouseButtons.Left){pref.Mini=!pref.Mini;Reposition(false);}
    }
    static string Caption(string value){
        switch(value){
            case "start":return Ui.T("收到任务","Task received");case "model":return Ui.T("模型请求返回","Model replied");
            case "tool":return Ui.T("工具活动","Using a tool");case "wait":return Ui.T("等待确认","Awaiting approval");
            case "busy":return Ui.T("任务进行中","Working");case "abort":return Ui.T("任务中断","Interrupted");
            case "lost":return Ui.T("任务进程已退出","Process exited");
            case "detached":return Ui.T("对话状态待确认","Status unknown");
            case "attached":return Ui.T("对话日志已重新连接","Log reconnected");
            case "end":return Ui.T("本轮结束","Turn ended");case "error":return Ui.T("调用异常","Request failed");default:return Ui.T("休息中","Idle");
        }
    }
    static string FamilyLabel(string family){
        return family=="gemini"?"Gemini":family=="claude"?"Claude":family=="gpt"?"GPT":family=="other"?Ui.T("其他模型","Other model"):"";
    }
    string SeatState(CastChoice seat,string action,DateTime now){
        var model=seat.Id=="antigravity"?FamilyLabel(history.Family(now,seat.Id)):"";
        return seat.Name+(model.Length>0?" ("+model+")":"")+" "+Caption(action);
    }
    string State(DateTime now){
        if(seated.Length==0)return Ui.T("空桌，点击安排座位","No agents seated. Click to choose seats.");
        if(seated.Length>1||seated[0].Id!="codex")
            return String.Join("    ",seated.Select((s,i)=>SeatState(s,actions[i],now)));
        if(phase=="idle"&&inbox.Fault)return Ui.T("本机接收器启动失败","Local receiver failed to start");
        if(phase!=actions[0])return "Codex "+Caption(actions[0]);
        string model=FamilyLabel(history.Family(now,"codex"));
        if(model.Length>0)model+=(history.Evidence(now,"codex")=="observed"?Ui.T(" 已调用"," used"):Ui.T(" 已选"," selected"));
        return Caption(phase)+(model.Length==0?"":"  "+model);
    }
    void HandleNotice(AgentNotice ev,DateTime since,DateTime now){
        if(ev.Edge!=null){
            if(history.Observe(ev.Edge,now,since)){dirty=true;}
        }else{
            int recent=history.RecentDays("python",now),books=history.Books;
            if(history.Credit(ev.Credit,now,pref.Collect)){
                dirty=true;
                moments.LiveChange(history,recent,books,now,elapsed.ElapsedMilliseconds);
            }
        }
    }
    void UpdateSeats(DateTime now){
        long ms=elapsed.ElapsedMilliseconds;
        if(dirty||ms>=checkSeats){
            checkSeats=ms+500;
            var next=Roster.Seats(Roster.Choices(history,pref,plugins,now),pref.Seats);
            if(!next.Select(c=>c.Id).SequenceEqual(seated.Select(c=>c.Id)) ||
                !next.Select(c=>c.Skin).SequenceEqual(skins)){
                seated=next;skins=next.Select(c=>c.Skin).ToArray();actions=new string[next.Length];dirty=true;
            }else seated=next;
        }
        for(int i=0;i<seated.Length;i++){
            string state=history.Phase(now,seated[i].Id);
            if(actions[i]!=state){actions[i]=state;dirty=true;}
        }
    }
    public void Pulse(){
        if(closing)return;
        if(wake.WaitOne(0))Reveal();
        DateTime now=DateTime.Now;
        if(tasks!=null){
            TurnEdge edge;
            for(int n=0;n<128&&tasks.Take(out edge);n++){
                if(history.Observe(edge,now,tasks.Since)){dirty=true;}
            }
        }
        AgentNotice ev;
        for(int n=0;n<128&&dsh!=null&&dsh.Take(out ev);n++)HandleNotice(ev,dsh.Since,now);
        for(int n=0;n<128&&ag!=null&&ag.Take(out ev);n++)HandleNotice(ev,ag.Since,now);
        for(int n=0;n<128&&community!=null&&community.Take(out ev);n++)HandleNotice(ev,community.Since,now);
        string line;
        for(int n=0;n<24&&inbox.Take(out line);n++){
            if(acceptSignal!=null && !acceptSignal(line))continue;
            int priorRecent=history.RecentDays("python",now),priorBooks=history.Books;
            if(history.Receive(line,pref.Collect,now)){
                dirty=true;
                moments.LiveChange(history,priorRecent,priorBooks,now,elapsed.ElapsedMilliseconds);
            }
        }
        if(day!=now.DayOfYear){day=now.DayOfYear;dirty=true;}
        if(dirty)items=history.Items(now);
        string action=history.Phase(now);
        if(phase!=action){phase=action;dirty=true;}
        UpdateSeats(now);
        growth=moments.Sample(history,now,elapsed.ElapsedMilliseconds,!locked&&Visible);
        string label=State(now);
        if(latest!=label||dirty){
            latest=label;
            string tip=Brand+"  "+latest+"\n"+(Ui.En
                ?Ui.Count(history.CompanionDays,"day")+"    "+Ui.Count(history.Books,"book")
                :"陪伴 "+history.CompanionDays+" 天    书架 "+history.Books+" 本");
            tray.Text=tip.Substring(0,Math.Min(63,tip.Length));
            if(menu.Visible)RefreshStatusLines();
        }
        if(locked||!Visible)return;
        frame=(frame+1)%9600;
        UpdateScene();
    }
    bool Night{get{return pref.Sky==2||pref.Sky==0&&(DateTime.Now.Hour>=19||DateTime.Now.Hour<6);}}
    void UpdateScene(){
        if(!Visible||closing)return;
        art.Paint(frame,Night,pref.Mini,skins,actions,items,history.Books,growth);
        int zoom=Width/Area.Width;
        if(zoom<1||zoom>4)zoom=Zoom(Screen.FromControl(this).WorkingArea);
        dirty=!surface.Present(Handle,art.Frame,Area,zoom,Location,(byte)(255*pref.Opacity/100));
    }
    void OpenSetup(){
        if(setup!=null&&!setup.IsDisposed){setup.Activate();return;}
        setup=new ConnectDialog(PluginRoot,()=>history.LastSeen,lamp);
        setup.Show();setup.Activate();
    }
    internal void OpenGrowth(){
        if(album!=null&&!album.IsDisposed){
            if(album.WindowState==FormWindowState.Minimized)album.WindowState=FormWindowState.Normal;
            album.Activate();return;
        }
        album=new GrowthDialog(history,art,PreviewGrowth,()=>skins);
        album.Icon=lamp;
        album.Changed+=delegate{moments.Cancel();dirty=true;Pulse();};
        album.Show();album.Activate();
    }
    void PreviewGrowth(string action){
        if(closing)return;
        if(!moments.Preview(history,action,DateTime.Now,elapsed.ElapsedMilliseconds)){
            string note=Ui.T("还有角色在工作，等大家休息时再试试。","An agent is working. Try again when everyone is idle.");
            tray.ShowBalloonTip(3000,Brand+Ui.T(" 成长图鉴"," Growth Journal"),note,ToolTipIcon.Info);
            return;
        }
        if(!Visible)Show();
        SetWindowPos(Handle,pref.Pinned?new IntPtr(-1):IntPtr.Zero,0,0,0,0,0x13);
        dirty=true;Pulse();
    }
    public async void ImportWeek(bool confirm,bool archive=false){
        if(scan!=null||closing)return;
        bool includeDsh=pref.Dsh,includeAg=pref.Antigravity;
        var enabled=plugins;
        Func<string> sources=()=> "Codex"+(includeDsh?Ui.T("、dsh",", dsh"):"")+
            (includeAg?Ui.T("、Antigravity",", Antigravity"):"")+
            (enabled.Length==0?"":Ui.En?" and "+Ui.Count(enabled.Length,"community adapter"):" 及 "+enabled.Length+" 个社区来源");
        if(confirm){
            string explanation=archive
                ?Ui.T("读取本机 {0} 的历史记录？\r\n\r\n按实际工作日重算伙伴的退化、复苏和长期收藏。近 7 天还会补齐排名、座位与书架。社区来源只读取近 7 天。\r\n\r\n记录较多时可能需要几分钟，可从右键菜单取消。",
                    "Import local history from {0}?\r\n\r\nRecalculate companion growth, recovery and keepsakes. Rankings, seats, books and community adapters use the last 7 days only.\r\n\r\nThis can take a few minutes. Right-click the room to cancel.",sources())
                :Ui.T("读取本机 {0} 最近 7 天的工作记录？\r\n\r\n补齐伙伴排名、成长、座位和书架。相同轮次不会重复收录。",
                    "Import the last 7 days from {0}?\r\n\r\nUpdate rankings, growth, seats and books. Each turn counts only once.",sources());
            explanation+=Ui.T("\r\n不会打开工作文件，也不保存文件名或对话。",
                "\r\nDeskRoost does not open work files or save file names or conversations.");
            if(MessageBox.Show(explanation,archive?Ui.T("继承历史成长","Import history"):Ui.T("补录近 7 天布景","Import last 7 days"),
                MessageBoxButtons.OKCancel,MessageBoxIcon.Information)!=DialogResult.OK)return;
        }
        var source=new CancellationTokenSource();
        scan=source;
        try{
            DateTime now=DateTime.Now;
            var data=await Task.Run(()=>{
                var result=archive?CodexHistory.ReadArchive(CodexHistory.Sessions,now,source.Token):CodexHistory.Read(CodexHistory.Sessions,now,source.Token);
                if(includeDsh){
                    var other=archive?DshHistory.ReadArchive(DshHistory.Sessions,now,source.Token):DshHistory.Read(DshHistory.Sessions,now,source.Token);
                    result.Rows.AddRange(other.Rows);
                    result.Skipped+=other.Skipped;
                    if(result.Missing!=other.Missing)result.Skipped++;
                    result.Missing&=other.Missing;
                }
                if(includeAg){
                    var more=archive?AntigravityHistory.ReadArchive(agRoots,now,source.Token):AntigravityHistory.Read(agRoots,now,source.Token);
                    result.Rows.AddRange(more.Rows);
                    result.Skipped+=more.Skipped;
                    if(result.Missing!=more.Missing)result.Skipped++;
                    result.Missing&=more.Missing;
                }
                if(enabled.Length>0){
                    var extra=CommunityFeed.Read(PluginData,enabled,now,source.Token);
                    result.Rows.AddRange(extra.Rows);
                    result.Skipped+=extra.Skipped;
                    result.Missing&=extra.Missing;
                }
                return result;
            },source.Token);
            if(closing||source.IsCancellationRequested)return;
            int old=history.Books,prior=history.CompanionDays,before=history.Today(DateTime.Now);
            var n=archive?history.ImportArchive(data.Rows,DateTime.Now):history.Import(data.Rows,DateTime.Now);
            dirty=true;Pulse();
            string note,tools=sources();
            if(data.Missing)note=Ui.T("未找到本机 {0} 的会话目录。","No session folders found for {0}.",tools);
            else if(data.Rows.Count==0)note=archive?Ui.T("本机没有可识别的工作记录。","No local activity found."):
                Ui.T("近 7 天没有可识别的工作记录。","No activity found in the last 7 days.");
            else if(n==0)note=Ui.T("{0} 已同步，没有重复累计。","{0} already up to date.",tools);
            else note=Ui.T("{0} 共同补回今日 {1} 轮、{2} 本书和 {3} 个陪伴日。",
                "Imported from {0}. Turns today +{1}, books +{2}, days +{3}.",
                tools,history.Today(DateTime.Now)-before,history.Books-old,history.CompanionDays-prior);
            if(data.Rows.Count>0){
                var front=history.Front(DateTime.Now);
                var p=history.Progress(front,DateTime.Now);
                note+=Ui.En?" Now at the desk — "+Partners.Name(front)+" ("+Ui.Count(p.Days,"day")+", "+p.Rank+"/5 keepsakes).":
                    " 桌前是"+Partners.Name(front)+"，累计 "+p.Days+" 天，解锁 "+p.Rank+"/5 项长期收藏。";
            }
            if(data.Skipped>0)note+=Ui.T(" 跳过 {0} 条无法读取的记录或目录。"," Skipped {0} unreadable entries.",data.Skipped);
            importSummary=note;
            tray.ShowBalloonTip(5000,Brand+Ui.T(" 补录完成"," Import complete"),note,ToolTipIcon.Info);
        }catch(OperationCanceledException){}
        catch(Exception){
            if(!closing){
                importSummary=Ui.T("补录未完成，请检查本机 {0} 的会话目录。","Import failed. Check the session folders for {0}.",sources());
                tray.ShowBalloonTip(4500,Brand,importSummary,ToolTipIcon.Warning);
            }
        }finally{scan=null;source.Dispose();}
    }
    void Export(){
        using(var d=new SaveFileDialog{Filter=Ui.T("透明 PNG|*.png","Transparent PNG|*.png"),FileName=Brand+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".png"}){
            if(d.ShowDialog()!=DialogResult.OK)return;
            try{art.Save(d.FileName,pref.Mini,4);}
            catch(Exception){MessageBox.Show(Ui.T("无法写入这个位置，请选择其他目录。","Could not save here. Choose another folder."),Text);}
        }
    }
    const string StartupKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
    const string StartupValue="SceneTable.Codex.Lighthouse";
    static bool StartsOnLogin(){
        try{
            using(var key=Registry.CurrentUser.OpenSubKey(StartupKey)){
                return key!=null&&String.Equals(key.GetValue(StartupValue) as string,"\""+Application.ExecutablePath+"\"",StringComparison.OrdinalIgnoreCase);
            }
        }catch(Exception){return false;}
    }
    void ToggleLogin(){
        try{
            bool enabled=StartsOnLogin();
            if(!enabled&&MessageBox.Show(Ui.T("允许 {0} 在你登录 Windows 时启动？\n\n","Start {0} when you sign in to Windows?\n\n",Brand)+Application.ExecutablePath,Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            using(var key=Registry.CurrentUser.CreateSubKey(StartupKey)){
                if(enabled)key.DeleteValue(StartupValue,false);
                else key.SetValue(StartupValue,"\""+Application.ExecutablePath+"\"");
            }
        }catch(Exception){MessageBox.Show(Ui.T("无法更新当前用户的登录启动选项。","Could not change your Windows startup settings."),Text);}
    }
    ToolStripMenuItem Entry(ToolStripItemCollection entries,string title,Action run=null,bool check=false){
        var item=new ToolStripMenuItem(title){Checked=check,BackColor=NightColors.Bg,ForeColor=NightColors.Text,Padding=new Padding(2,4,5,4)};
        if(run!=null)item.Click+=delegate{run();};
        item.DropDown.BackColor=NightColors.Bg;
        entries.Add(item);return item;
    }
    void RefreshStatusLines(){
        if(statusLine==null||statusLine.IsDisposed)return;
        statusLine.Text=latest;
        bool log=history.LastTaskAt>history.LastSeen;
        bool seen=log||history.LastSeen!=DateTime.MinValue;
        signalLine.Available=seen;
        if(log)signalLine.Text=AgentName(history.LastTaskAgent)+"  "+(history.LastTaskSignal=="lost"?Ui.T("进程状态  ","Process  "):history.LastTaskSignal=="detached"||history.LastTaskSignal=="attached"?Ui.T("对话状态  ","Session  "):Ui.T("任务记录  ","Task log  "))+history.LastTaskAt.ToString("MM-dd HH:mm:ss")+"  "+
            (history.LastTaskSignal=="start"?Ui.T("任务开始","Task started"):Caption(history.LastTaskSignal));
        else if(seen)signalLine.Text=(pref.Dsh||pref.Antigravity?"Codex  ":"")+Ui.T("最近信号  ","Last signal  ")+history.LastSeen.ToString("MM-dd HH:mm:ss")+"  "+Caption(history.LastSignal);
    }
    void TaskMenu(ToolStripItemCollection entries){
        var rows=history.TaskRows(DateTime.Now);
        var submenu=Entry(entries,Ui.T("对话状态    {0} 轮","Sessions    {0}",rows.Length)).DropDownItems;
        if(rows.Length==0){Entry(submenu,Ui.T("没有正在跟踪的任务","No tracked tasks"));return;}
        Entry(submenu,Ui.T("只影响桌景显示，不会中断任务","Hiding a turn keeps the task running.")).ForeColor=Color.FromArgb(139,236,219);
        foreach(var row in rows){
            string state=row.Muted?Ui.T("本轮已隐藏","Hidden"):row.Detached?Ui.T("日志已断开，状态待确认","Log disconnected, status unknown"):Ui.T("正在跟踪","Tracking");
            bool sameSecond=rows.Any(r=>r!=row && r.Start.Ticks/TimeSpan.TicksPerSecond==row.Start.Ticks/TimeSpan.TicksPerSecond);
            string time=row.Start.ToString(sameSecond?"HH:mm:ss.fff":"HH:mm:ss");
            var detail=Entry(submenu,AgentName(row.Agent)+"  "+time+Ui.T(" 开始  ","    ")+state).DropDownItems;
            Entry(detail,Ui.T("{0} 开始","Started {0}",row.Start.ToString("MM-dd HH:mm:ss")));
            if(row.Agent=="antigravity"&&FamilyLabel(row.Family).Length>0)
                Entry(detail,Ui.T("最近调用  ","Last model used  ")+FamilyLabel(row.Family));
            if(row.Signal!=DateTime.MinValue&&row.Last!="busy")
                Entry(detail,row.Signal.ToString("HH:mm:ss")+"  "+Caption(row.Last));
            detail.Add(new ToolStripSeparator());
            Entry(detail,row.Muted?Ui.T("恢复显示本轮","Show this turn"):Ui.T("仅隐藏本轮","Hide this turn"),()=>{
                history.MuteTurn(row.Key,!row.Muted);dirty=true;Pulse();
            });
        }
    }
    void LanguageMenu(ToolStripItemCollection entries){
        // Both names stay visible so the menu is easy to find in either language.
        var language=Entry(entries,Ui.T("语言 / Language","Language / 语言"));
        language.Enabled=Enabled && (setup==null||setup.IsDisposed||!setup.Installing);
        var list=language.DropDownItems;
        Entry(list,Ui.T("跟随系统","Use system language"),()=>SetLanguage(Ui.Auto),pref.Language==Ui.Auto);
        Entry(list,"简体中文",()=>SetLanguage(Ui.Chinese),pref.Language==Ui.Chinese);
        Entry(list,"English",()=>SetLanguage(Ui.English),pref.Language==Ui.English);
    }
    void SetLanguage(string value){
        if(closing||!Enabled||(setup!=null&&!setup.IsDisposed&&setup.Installing))return;
        bool wasEnglish=Ui.En;
        pref.Language=Ui.Normalize(value);
        Ui.Use(pref.Language);
        Save();
        if(wasEnglish==Ui.En)return;
        bool showSetup=setup!=null&&!setup.IsDisposed,showAlbum=album!=null&&!album.IsDisposed;
        if(showSetup)setup.Close();
        if(showAlbum)album.Close();
        art.RefreshLanguage();
        importSummary=null;
        dirty=true;Pulse();
        if(showSetup)OpenSetup();
        if(showAlbum)OpenGrowth();
    }
    void RebuildMenu(){
        var entries=menu.Items;
        while(entries.Count>0){var old=entries[0];entries.RemoveAt(0);old.Dispose();}
        statusLine=Entry(entries,latest,OpenCast);statusLine.ForeColor=Color.FromArgb(139,236,219);
        signalLine=Entry(entries,"",OpenSetup);signalLine.ForeColor=Color.FromArgb(193,189,215);
        RefreshStatusLines();
        if(pref.FollowTasks||pref.Dsh||pref.Antigravity||community!=null)TaskMenu(entries);
        Entry(entries,Ui.T("角色与座位    ","Characters and Seats    ")+seated.Length+" / "+pref.Seats,OpenCast).ForeColor=Color.FromArgb(139,236,219);
        Entry(entries,Ui.En?"Growth Journal    "+Ui.Count(history.CompanionDays,"day"):"成长图鉴    陪伴 "+history.CompanionDays+" 天",OpenGrowth).ForeColor=Color.FromArgb(255,217,151);
        int today=history.Today(DateTime.Now);
        var log=Entry(entries,Ui.En?Ui.Count(today,"turn")+" today    "+Ui.Count(history.Books,"book"):
            "今天 "+today+" 轮    累计 "+history.Books+" 本");
        log.ForeColor=Color.FromArgb(255,205,125);
        if(importSummary!=null)Entry(log.DropDownItems,importSummary).ForeColor=Color.FromArgb(139,236,219);
        if(items.Length==0)Entry(log.DropDownItems,Ui.T("近七天还没有新增陈设","No new decorations in the last 7 days"));
        else {
            foreach(string id in items)Entry(log.DropDownItems,art.Names[id]);
        }
        if(failed||history.SaveFailed)Entry(entries,Ui.T("进度保存异常，请检查存档版本和目录权限","Save failed. Check the save version and folder permissions."));
        entries.Add(new ToolStripSeparator());
        Entry(entries,Ui.T("连接 Codex…","Connect Codex…"),OpenSetup);
        Entry(entries,Ui.T("跟随 Codex 本机任务记录","Follow local Codex tasks"),()=>SetTaskFollow(!pref.FollowTasks),pref.FollowTasks);
        if(pref.FollowTasks&&(tasks==null||tasks.Fault))Entry(entries,Ui.T("Codex 目录暂不可用，当前仅显示钩子信号","Codex folder unavailable. Showing hook activity only."));
        Entry(entries,Ui.T("接入 dsh","Connect dsh"),()=>SetDsh(!pref.Dsh),pref.Dsh);
        if(pref.Dsh){
            if(!DshZstd.Available)Entry(entries,Ui.T("dsh 压缩日志需要 64 位系统及随附的解码库","Compressed dsh logs require 64-bit Windows and the bundled decoder."));
            else if(dsh==null||dsh.Fault)Entry(entries,Ui.T("dsh 会话目录暂不可用","dsh sessions unavailable"));
        }
        Entry(entries,Ui.T("接入 Antigravity","Connect Antigravity"),()=>SetAntigravity(!pref.Antigravity),pref.Antigravity);
        if(pref.Antigravity){
            if(ag==null||ag.Missing)Entry(entries,Ui.T("Antigravity 会话目录暂不可用","Antigravity sessions unavailable"));
            else if(ag.Unavailable)Entry(entries,Ui.T("Antigravity 状态索引暂不可用，任务可能待确认","Antigravity index unavailable. Task status may be out of date."));
        }
        if((pref.Dsh||pref.Antigravity)&&inbox.Fault)Entry(entries,Ui.T("Codex 本机接收器启动失败","Codex receiver failed to start"));
        var extensions=Entry(entries,Ui.T("社区接入","Community adapters")+(plugins.Length>0?"     "+plugins.Length+Ui.T(" 个",""):"")).DropDownItems;
        Entry(extensions,Ui.T("启用社区记录","Enable community adapters"),()=>SetCommunity(!pref.Community),pref.Community);
        Entry(extensions,Ui.T("打开接入目录","Open adapters folder"),()=>OpenFolder(PluginData));
        Entry(extensions,Ui.T("查看接入示例","View examples"),()=>OpenFolder(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Community")));
        if(pref.Community){
            Entry(extensions,Ui.T("重新加载","Reload adapters"),()=>SetCommunity(true));
            if(plugins.Length==0)Entry(extensions,Ui.T("尚未发现可用的接入配置","No valid adapters found"));
            else if(community==null||community.Fault)Entry(extensions,Ui.T("有记录暂时无法读取","Some records are unavailable"));
            foreach(var agent in plugins)Entry(extensions,agent.Name+"  "+agent.Id);
        }
        Entry(entries,Ui.T("按写入类型布置","Track file writes"),()=>{pref.Collect=!pref.Collect;Save();},pref.Collect);
        if(scan==null){
            Entry(entries,Ui.T("继承历史成长…","Import history…"),()=>ImportWeek(true,true));
            Entry(entries,Ui.T("补录近 7 天布景…","Import last 7 days…"),()=>ImportWeek(true));
        }
        else Entry(entries,Ui.T("正在读取，点击取消","Importing… Click to cancel"),()=>{if(scan!=null)scan.Cancel();});
        entries.Add(new ToolStripSeparator());
        Entry(entries,Ui.T("迷你书桌","Mini desk"),()=>{pref.Mini=!pref.Mini;Reposition(false);},pref.Mini);
        var display=Entry(entries,Ui.T("大小、光线与透明度","Size, lighting and opacity")).DropDownItems;
        for(int i=1;i<=4;i++){
            int z=i;
            Entry(display,z+Ui.T(" 倍    ","×    ")+Area.Width*z+" × "+Area.Height*z,()=>{pref.Zoom=z;Reposition(false);},pref.Zoom==i);
        }
        display.Add(new ToolStripSeparator());
        string[] skies={Ui.T("自动昼夜","Automatic lighting"),Ui.T("海边日落","Seaside sunset"),Ui.T("灯塔夜色","Lighthouse at night")};
        for(int i=0;i<3;i++){int n=i;Entry(display,skies[i],()=>{pref.Sky=n;dirty=true;Save();},pref.Sky==i);}
        display.Add(new ToolStripSeparator());
        foreach(int n in new[]{100,85,65}){int value=n;Entry(display,Ui.T("不透明度  ","Opacity  ")+n+"%",()=>{pref.Opacity=value;dirty=true;Save();},pref.Opacity==n);}
        Entry(entries,Ui.T("总在最前","Always on top"),()=>{TopMost=pref.Pinned=!pref.Pinned;Save();},pref.Pinned);
        Entry(entries,Ui.T("鼠标穿透","Click-through"),()=>{
            Through(!pref.Through);
            if(pref.Through)tray.ShowBalloonTip(3000,Ui.T("已开启鼠标穿透","Click-through enabled"),Ui.T("单击托盘灯塔图标即可恢复拖动。","Click the lighthouse in the system tray to drag the room again."),ToolTipIcon.Info);
        },pref.Through);
        LanguageMenu(entries);
        var more=Entry(entries,Ui.T("更多","More")).DropDownItems;
        Entry(more,Ui.T("导出透明 PNG…","Export transparent PNG…"),Export);
        Entry(more,Ui.T("登录 Windows 时启动","Start with Windows"),ToggleLogin,StartsOnLogin());
        Entry(more,Ui.T("移回主屏右下角","Move to bottom right of main screen"),()=>{Reveal();Reposition(true);});
        Entry(more,Ui.T("清除工作记录…","Clear activity…"),()=>{
            if(MessageBox.Show(Ui.T("清空桌景的全部成长进度、已解锁动作、伙伴偏好、书架、工作记录及升级时的自动备份？\r\n\r\n此操作无法撤销。各个工具的对话和文件不会改动。","Clear all progress, unlocked actions, companion preferences, books, activity and automatic upgrade backups?\r\n\r\nThis cannot be undone. Your agent conversations and files will stay intact."),Text,MessageBoxButtons.OKCancel,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.OK){
                if(scan!=null)scan.Cancel();
                if(album!=null&&!album.IsDisposed)album.Close();
                moments.Cancel();history.Clear();dirty=true;importSummary=null;Pulse();
            }
        });
        entries.Add(new ToolStripSeparator());
        Entry(entries,Visible?Ui.T("隐藏到托盘","Hide to tray"):Ui.T("显示桌景","Show room"),()=>{if(Visible)Hide();else Reveal();});
        Entry(entries,Ui.T("退出 ","Exit ")+Brand,Close);
    }
    protected override void OnFormClosing(FormClosingEventArgs e){
        if(!closing){
            closing=true;
            if(scan!=null)scan.Cancel();
            ticker.Stop();tray.Visible=false;Save();
            SystemEvents.DisplaySettingsChanged-=DisplayChanged;
            SystemEvents.SessionSwitch-=SessionChanged;
            if(setup!=null&&!setup.IsDisposed)setup.Close();
            if(album!=null&&!album.IsDisposed)album.Close();
            if(tasks!=null)tasks.Dispose();
            if(dsh!=null)dsh.Dispose();
            if(ag!=null)ag.Dispose();
            if(community!=null)community.Dispose();
            inbox.Dispose();history.Flush();
        }
        base.OnFormClosing(e);
    }
    protected override void OnFormClosed(FormClosedEventArgs e) {
        ticker.Dispose();tray.Dispose();menu.Dispose();surface.Dispose();art.Dispose();lamp.Dispose();base.OnFormClosed(e);
    }
}
internal sealed class NightColors : ProfessionalColorTable {
    public static readonly Color Bg=Color.FromArgb(36,32,54),Text=Color.FromArgb(250,239,224);
    static readonly Color Tint=Color.FromArgb(68,58,94),Edge=Color.FromArgb(84,71,107);
    public override Color ToolStripDropDownBackground {get{return Bg;}}
    public override Color MenuBorder{get{return Edge;}}
    public override Color MenuItemBorder{get{return Tint;}}
    public override Color MenuItemSelected{get{return Tint;}}
    public override Color MenuItemSelectedGradientBegin{get{return Tint;}}
    public override Color MenuItemSelectedGradientEnd{get{return Tint;}}
    public override Color ImageMarginGradientBegin{get{return Bg;}}
    public override Color ImageMarginGradientMiddle{get{return Bg;}}
    public override Color ImageMarginGradientEnd{get{return Bg;}}
    public override Color CheckBackground{get{return Color.FromArgb(137,226,210);}}
    public override Color SeparatorDark{get{return Edge;}}
    public override Color SeparatorLight{get{return Bg;}}
}
