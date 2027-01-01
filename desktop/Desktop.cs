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
    readonly Scene art=new Scene();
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
    string latest="等待第一轮工作";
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
        if(!pref.Located)tray.ShowBalloonTip(5000,Brand+" 已启动","右键接入工具，再补录近 7 天布景。可在「角色与座位」里自定义出场。",ToolTipIcon.Info);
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
        }catch(Exception){MessageBox.Show("无法打开目录，请检查安装位置和访问权限。",Text);}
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
            case "start":return "收到任务";case "model":return "模型请求返回";
            case "tool":return "工具活动";case "wait":return "等待确认";
            case "busy":return "任务进行中";case "abort":return "任务中断";
            case "lost":return "任务进程已退出";
            case "detached":return "对话状态待确认";
            case "attached":return "对话日志已重新连接";
            case "end":return "本轮结束";case "error":return "调用异常";default:return "休息中";
        }
    }
    static string FamilyLabel(string family){
        return family=="gemini"?"Gemini":family=="claude"?"Claude":family=="gpt"?"GPT":family=="other"?"其他模型":"";
    }
    string SeatState(CastChoice seat,string action,DateTime now){
        var model=seat.Id=="antigravity"?FamilyLabel(history.Family(now,seat.Id)):"";
        return seat.Name+(model.Length>0?" ("+model+")":"")+" "+Caption(action);
    }
    string State(DateTime now){
        if(seated.Length==0)return "空桌，点击安排座位";
        if(seated.Length>1||seated[0].Id!="codex")
            return String.Join("    ",seated.Select((s,i)=>SeatState(s,actions[i],now)));
        if(phase=="idle"&&inbox.Fault)return "本机接收器启动失败";
        if(phase!=actions[0])return "Codex "+Caption(actions[0]);
        string model=FamilyLabel(history.Family(now,"codex"));
        if(model.Length>0)model+=(history.Evidence(now,"codex")=="observed"?" 已调用":" 已选");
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
            string tip=Brand+"  "+latest+"\n陪伴 "+history.CompanionDays+" 天    书架 "+history.Books+" 本";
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
            string note="还有角色在工作，等大家休息时再试试。";
            tray.ShowBalloonTip(3000,Brand+" 成长图鉴",note,ToolTipIcon.Info);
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
        string tools="Codex"+(includeDsh?"、dsh":"")+(includeAg?"、Antigravity":"")+(enabled.Length==0?"":" 及 "+enabled.Length+" 个社区来源");
        string explanation=archive
            ?"读取本机 "+tools+" 的历史记录？\r\n\r\n按实际工作日重算伙伴的退化、复苏和长期收藏。近 7 天还会补齐排名、座位与书架。社区来源只读取近 7 天。\r\n\r\n记录较多时可能需要几分钟，可从右键菜单取消。"
            :"读取本机 "+tools+" 最近 7 天的工作记录？\r\n\r\n补齐伙伴排名、成长、座位和书架。相同轮次不会重复收录。";
        if(confirm&&MessageBox.Show(explanation+"\r\n不会打开工作文件，也不保存文件名或对话。",archive?"继承历史成长":"补录近 7 天布景",MessageBoxButtons.OKCancel,MessageBoxIcon.Information)!=DialogResult.OK)return;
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
            string note;
            if(data.Missing)note="未找到本机 "+tools+" 的会话目录。";
            else if(data.Rows.Count==0)note=(archive?"本机":"近 7 天")+"没有可识别的工作记录。";
            else if(n==0)note=tools+" 已同步，没有重复累计。";
            else note=tools+" 共同补回今日 "+(history.Today(DateTime.Now)-before)+" 轮、"+(history.Books-old)+" 本书和 "+(history.CompanionDays-prior)+" 个陪伴日。";
            if(data.Rows.Count>0){
                var front=history.Front(DateTime.Now);
                var p=history.Progress(front,DateTime.Now);
                note+=" 桌前是"+Partners.Name(front)+"，累计 "+p.Days+" 天，解锁 "+p.Rank+"/5 项长期收藏。";
            }
            if(data.Skipped>0)note+=" 跳过 "+data.Skipped+" 条无法读取的记录或目录。";
            importSummary=note;
            tray.ShowBalloonTip(5000,Brand+" 补录完成",note,ToolTipIcon.Info);
        }catch(OperationCanceledException){}
        catch(Exception){
            if(!closing){
                importSummary="补录未完成，请检查本机 "+tools+" 的会话目录。";
                tray.ShowBalloonTip(4500,Brand,importSummary,ToolTipIcon.Warning);
            }
        }finally{scan=null;source.Dispose();}
    }
    void Export(){
        using(var d=new SaveFileDialog{Filter="透明 PNG|*.png",FileName=Brand+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".png"}){
            if(d.ShowDialog()!=DialogResult.OK)return;
            try{art.Save(d.FileName,pref.Mini,4);}
            catch(Exception){MessageBox.Show("无法写入这个位置，请选择其他目录。",Text);}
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
            if(!enabled&&MessageBox.Show("允许 "+Brand+" 在你登录 Windows 时启动？\n\n"+Application.ExecutablePath,Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            using(var key=Registry.CurrentUser.CreateSubKey(StartupKey)){
                if(enabled)key.DeleteValue(StartupValue,false);
                else key.SetValue(StartupValue,"\""+Application.ExecutablePath+"\"");
            }
        }catch(Exception){MessageBox.Show("无法更新当前用户的登录启动选项。",Text);}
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
        if(log)signalLine.Text=AgentName(history.LastTaskAgent)+"  "+(history.LastTaskSignal=="lost"?"进程状态  ":history.LastTaskSignal=="detached"||history.LastTaskSignal=="attached"?"对话状态  ":"任务记录  ")+history.LastTaskAt.ToString("MM-dd HH:mm:ss")+"  "+
            (history.LastTaskSignal=="start"?"任务开始":Caption(history.LastTaskSignal));
        else if(seen)signalLine.Text=(pref.Dsh||pref.Antigravity?"Codex  ":"")+"最近信号  "+history.LastSeen.ToString("MM-dd HH:mm:ss")+"  "+Caption(history.LastSignal);
    }
    void TaskMenu(ToolStripItemCollection entries){
        var rows=history.TaskRows(DateTime.Now);
        var submenu=Entry(entries,"对话状态    "+rows.Length+" 轮").DropDownItems;
        if(rows.Length==0){Entry(submenu,"没有正在跟踪的任务");return;}
        Entry(submenu,"只影响桌景显示，不会中断任务").ForeColor=Color.FromArgb(139,236,219);
        foreach(var row in rows){
            string state=row.Muted?"本轮已隐藏":row.Detached?"日志已断开，状态待确认":"正在跟踪";
            bool sameSecond=rows.Any(r=>r!=row && r.Start.Ticks/TimeSpan.TicksPerSecond==row.Start.Ticks/TimeSpan.TicksPerSecond);
            string time=row.Start.ToString(sameSecond?"HH:mm:ss.fff":"HH:mm:ss");
            var detail=Entry(submenu,AgentName(row.Agent)+"  "+time+" 开始  "+state).DropDownItems;
            Entry(detail,row.Start.ToString("MM-dd HH:mm:ss")+" 开始");
            if(row.Agent=="antigravity"&&FamilyLabel(row.Family).Length>0)
                Entry(detail,"最近调用  "+FamilyLabel(row.Family));
            if(row.Signal!=DateTime.MinValue&&row.Last!="busy")
                Entry(detail,row.Signal.ToString("HH:mm:ss")+"  "+Caption(row.Last));
            detail.Add(new ToolStripSeparator());
            Entry(detail,row.Muted?"恢复显示本轮":"仅隐藏本轮",()=>{
                history.MuteTurn(row.Key,!row.Muted);dirty=true;Pulse();
            });
        }
    }
    void RebuildMenu(){
        var entries=menu.Items;
        while(entries.Count>0){var old=entries[0];entries.RemoveAt(0);old.Dispose();}
        statusLine=Entry(entries,latest,OpenCast);statusLine.ForeColor=Color.FromArgb(139,236,219);
        signalLine=Entry(entries,"",OpenSetup);signalLine.ForeColor=Color.FromArgb(193,189,215);
        RefreshStatusLines();
        if(pref.FollowTasks||pref.Dsh||pref.Antigravity||community!=null)TaskMenu(entries);
        Entry(entries,"角色与座位    "+seated.Length+" / "+pref.Seats,OpenCast).ForeColor=Color.FromArgb(139,236,219);
        Entry(entries,"成长图鉴    陪伴 "+history.CompanionDays+" 天",OpenGrowth).ForeColor=Color.FromArgb(255,217,151);
        var log=Entry(entries,"今天 "+history.Today(DateTime.Now)+" 轮    累计 "+history.Books+" 本");
        log.ForeColor=Color.FromArgb(255,205,125);
        if(importSummary!=null)Entry(log.DropDownItems,importSummary).ForeColor=Color.FromArgb(139,236,219);
        if(items.Length==0)Entry(log.DropDownItems,"近七天还没有新增陈设");
        else {
            foreach(string id in items)Entry(log.DropDownItems,art.Names[id]);
        }
        if(failed||history.SaveFailed)Entry(entries,"进度保存异常，请检查存档版本和目录权限");
        entries.Add(new ToolStripSeparator());
        Entry(entries,"连接 Codex…",OpenSetup);
        Entry(entries,"跟随 Codex 本机任务记录",()=>SetTaskFollow(!pref.FollowTasks),pref.FollowTasks);
        if(pref.FollowTasks&&(tasks==null||tasks.Fault))Entry(entries,"Codex 目录暂不可用，当前仅显示钩子信号");
        Entry(entries,"接入 dsh",()=>SetDsh(!pref.Dsh),pref.Dsh);
        if(pref.Dsh){
            if(!DshZstd.Available)Entry(entries,"dsh 压缩日志需要 64 位系统及随附的解码库");
            else if(dsh==null||dsh.Fault)Entry(entries,"dsh 会话目录暂不可用");
        }
        Entry(entries,"接入 Antigravity",()=>SetAntigravity(!pref.Antigravity),pref.Antigravity);
        if(pref.Antigravity){
            if(ag==null||ag.Missing)Entry(entries,"Antigravity 会话目录暂不可用");
            else if(ag.Unavailable)Entry(entries,"Antigravity 状态索引暂不可用，任务可能待确认");
        }
        if((pref.Dsh||pref.Antigravity)&&inbox.Fault)Entry(entries,"Codex 本机接收器启动失败");
        var extensions=Entry(entries,"社区接入"+(plugins.Length>0?"     "+plugins.Length+" 个":"")).DropDownItems;
        Entry(extensions,"启用社区记录",()=>SetCommunity(!pref.Community),pref.Community);
        Entry(extensions,"打开接入目录",()=>OpenFolder(PluginData));
        Entry(extensions,"查看接入示例",()=>OpenFolder(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Community")));
        if(pref.Community){
            Entry(extensions,"重新加载",()=>SetCommunity(true));
            if(plugins.Length==0)Entry(extensions,"尚未发现可用的接入配置");
            else if(community==null||community.Fault)Entry(extensions,"有记录暂时无法读取");
            foreach(var agent in plugins)Entry(extensions,agent.Name+"  "+agent.Id);
        }
        Entry(entries,"按写入类型布置",()=>{pref.Collect=!pref.Collect;Save();},pref.Collect);
        if(scan==null){
            Entry(entries,"继承历史成长…",()=>ImportWeek(true,true));
            Entry(entries,"补录近 7 天布景…",()=>ImportWeek(true));
        }
        else Entry(entries,"正在读取，点击取消",()=>{if(scan!=null)scan.Cancel();});
        entries.Add(new ToolStripSeparator());
        Entry(entries,"迷你书桌",()=>{pref.Mini=!pref.Mini;Reposition(false);},pref.Mini);
        var display=Entry(entries,"大小、光线与透明度").DropDownItems;
        for(int i=1;i<=4;i++){
            int z=i;
            Entry(display,z+" 倍    "+Area.Width*z+" × "+Area.Height*z,()=>{pref.Zoom=z;Reposition(false);},pref.Zoom==i);
        }
        display.Add(new ToolStripSeparator());
        string[] skies={"自动昼夜","海边日落","灯塔夜色"};
        for(int i=0;i<3;i++){int n=i;Entry(display,skies[i],()=>{pref.Sky=n;dirty=true;Save();},pref.Sky==i);}
        display.Add(new ToolStripSeparator());
        foreach(int n in new[]{100,85,65}){int value=n;Entry(display,"不透明度  "+n+"%",()=>{pref.Opacity=value;dirty=true;Save();},pref.Opacity==n);}
        Entry(entries,"总在最前",()=>{TopMost=pref.Pinned=!pref.Pinned;Save();},pref.Pinned);
        Entry(entries,"鼠标穿透",()=>{
            Through(!pref.Through);
            if(pref.Through)tray.ShowBalloonTip(3000,"已开启鼠标穿透","单击托盘灯塔图标即可恢复拖动。",ToolTipIcon.Info);
        },pref.Through);
        var more=Entry(entries,"更多").DropDownItems;
        Entry(more,"导出透明 PNG…",Export);
        Entry(more,"登录 Windows 时启动",ToggleLogin,StartsOnLogin());
        Entry(more,"移回主屏右下角",()=>{Reveal();Reposition(true);});
        Entry(more,"清除工作记录…",()=>{
            if(MessageBox.Show("清空桌景的全部成长进度、已解锁动作、伙伴偏好、书架、工作记录及升级时的自动备份？\r\n\r\n此操作无法撤销。各个工具的对话和文件不会改动。",Text,MessageBoxButtons.OKCancel,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.OK){
                if(scan!=null)scan.Cancel();
                if(album!=null&&!album.IsDisposed)album.Close();
                moments.Cancel();history.Clear();dirty=true;importSummary=null;Pulse();
            }
        });
        entries.Add(new ToolStripSeparator());
        Entry(entries,Visible?"隐藏到托盘":"显示桌景",()=>{if(Visible)Hide();else Reveal();});
        Entry(entries,"退出 "+Brand,Close);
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
