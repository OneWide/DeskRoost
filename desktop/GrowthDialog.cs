using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

// The album reads the shared in-memory snapshot. Browsing the catalogue never
// imports history or changes the current desk. Only explicit buttons do that.
internal sealed class GrowthDialog : Form {
    sealed class Paper : Panel {
        public Paper() { DoubleBuffered = true; }
    }
    sealed class Entry {
        public string Id;
        public int Days, Recent, Writes, Stage;
        public PartnerProgress Growth;
    }
    // A native button supplies keyboard navigation and accessibility even
    // when the pixel artwork replaces the standard Windows button chrome.
    sealed class Collectible : Button {
        readonly Action<Graphics,bool> draw;
        bool hover;
        public Collectible(Action<Graphics,bool> paint) {
            draw=paint;
            DoubleBuffered=true;
            FlatStyle=FlatStyle.Flat;
            FlatAppearance.BorderSize=0;
            Cursor=Cursors.Hand;
        }
        protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
        protected override void OnPaint(PaintEventArgs e){
            draw(e.Graphics,Enabled&&(hover||Focused));
            if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(e.Graphics,Rectangle.Inflate(ClientRectangle,-3,-3));
        }
    }
    enum Tab { Partners, Diary, Journal }
    const int Units=828, Header=68, Body=552, Split=245, Row=49, VisibleRows=10;
    const int Detail=272, DetailWidth=530, StageWidth=170, AwardWidth=98;
    static readonly int[] Milestones={1,3,7};
    static readonly string[] Levels={"休眠","一阶","二阶","三阶"};
    static readonly Color Ink=Color.FromArgb(52,40,72), Purple=Color.FromArgb(88,61,111),
        Cream=Color.FromArgb(255,248,230), Edge=Color.FromArgb(226,209,184),
        Muted=Color.FromArgb(106,87,103), Gold=Color.FromArgb(255,202,116),
        Teal=Color.FromArgb(30,110,106), Rose=Color.FromArgb(163,66,71),
        Soft=Color.FromArgb(245,234,212), Lavender=Color.FromArgb(228,219,246),
        Mint=Color.FromArgb(207,235,222), Peach=Color.FromArgb(253,224,186);
    static readonly Color[] Tints={Mint,Lavender,Peach};
    readonly Activity activity;
    readonly Func<string[]> guests;
    readonly Scene scene;
    readonly double scale;
    readonly Font title,heading,body,note,bold;
    readonly Timer refresh=new Timer{Interval=1000};
    readonly Paper banner=new Paper(),page=new Paper();
    readonly Panel scroll=new Panel{AutoScroll=true};
    readonly Button partners,home,journal,stretch,deliver,automatic,stick,show;
    readonly Button[] forms=new Button[3],awards=new Button[5];
    readonly RadioButton books,lamp;
    readonly CheckBox pin;
    readonly ListBox roster;
    readonly Dictionary<string,Bitmap> images=new Dictionary<string,Bitmap>();
    List<Entry> entries=new List<Entry>(),ranked=new List<Entry>();
    Entry selection;
    string previous,front,selected;
    Tab tab;
    bool updating,browsing;
    internal event Action Changed;

    internal GrowthDialog(Activity activity,Scene scene,Action<string> preview,Func<string[]> guests) {
        this.guests=guests;
        this.activity=activity;
        this.scene=scene;
        Text=Desktop.Brand+" 成长图鉴";
        AutoScaleMode=AutoScaleMode.None;
        StartPosition=FormStartPosition.Manual;
        FormBorderStyle=FormBorderStyle.FixedSingle;
        MaximizeBox=false;
        BackColor=Cream;
        ForeColor=Ink;
        var work=Screen.FromPoint(Cursor.Position).WorkingArea;
        using(var g=Graphics.FromHwnd(IntPtr.Zero))
            scale=Math.Min(g.DpiX/96.0,Math.Min((work.Width-32.0)/Units,
                Math.Max(0.94,(work.Height-60.0)/(Header+Body))));
        title=Face(23,true);heading=Face(18,true);
        body=Face(14,false);note=Face(13,false);bold=Face(14,true);
        Font=body;
        ClientSize=new Size(S(Units),Math.Min(S(Header+Body),work.Height-(Height-ClientSize.Height)-S(18)));
        Location=new Point(work.Left+(work.Width-Width)/2,work.Top+(work.Height-Height)/2);
        banner.Bounds=Box(0,0,Units,Header);
        banner.BackColor=Ink;
        banner.Paint+=PaintHeader;
        scroll.SetBounds(0,S(Header),ClientSize.Width,ClientSize.Height-S(Header));
        page.BackColor=Cream;
        page.Paint+=delegate(object sender,PaintEventArgs e) {
            if(tab==Tab.Journal) {
                e.Graphics.TranslateTransform(S(36),0);
                PaintJournal(e.Graphics,e.ClipRectangle);
            } else if(tab==Tab.Diary) {
                e.Graphics.TranslateTransform(S(36),S(51));
                PaintDiary(e.Graphics);
            }
            else PaintPartners(e.Graphics);
        };
        Controls.Add(banner);Controls.Add(scroll);scroll.Controls.Add(page);
        partners=Link(banner,"桌前伙伴",439,16,108,delegate{Switch(Tab.Partners);});
        home=Link(banner,"小屋日记",555,16,108,delegate{Switch(Tab.Diary);});
        journal=Link(banner,"全部足迹",671,16,131,delegate{Switch(Tab.Journal);});
        roster=new ListBox{
            Name="partnerList",AccessibleName="桌前伙伴，按近七天写入轮次排序",
            Bounds=Box(10,43,Split-19,Row*VisibleRows),IntegralHeight=false,
            DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=S(Row),
            BackColor=Soft,ForeColor=Ink,BorderStyle=BorderStyle.None,Cursor=Cursors.Hand
        };
        roster.DrawItem+=PaintRow;
        roster.SelectedIndexChanged+=delegate {
            if(updating||roster.SelectedIndex<0)return;
            selected=ranked[roster.SelectedIndex].Id;
            browsing=true;
            SyncControls();
        };
        page.Controls.Add(roster);
        for(int i=0;i<forms.Length;i++)forms[i]=Card(false,i+1,preview);
        for(int i=0;i<awards.Length;i++)awards[i]=Card(true,i+1,preview);
        show=Link(page,"桌上预览",272,399,170,delegate {
            if(activity.PartnerStage(selected)>0)preview("partner:"+selected);
        });
        stick=Link(page,"常驻桌前",452,399,170,delegate {
            if(activity.PartnerStage(selected)==0)return;
            activity.PinnedPartner=selected;
            Notify();
        });
        automatic=Link(page,"自动轮换",632,399,170,delegate {
            activity.PinnedPartner=null;
            browsing=false;
            Notify();
        });
        books=Place("书堆边",272,false);
        lamp=Place("台灯边",365,true);
        pin=new CheckBox{
            Bounds=Box(272,476,520,31),Text="没有其他伙伴时，让小蛇留在桌前睡觉",
            FlatStyle=FlatStyle.Flat,ForeColor=Ink,Cursor=Cursors.Hand
        };
        page.Controls.Add(pin);
        pin.Click+=delegate {
            if(activity.PythonStage>0)activity.PinPython=pin.Checked;
            Notify();
        };
        deliver=Link(page,"预览送书签",632,446,170,delegate {
            if(activity.PythonStage>=3)preview("deliver");
        });
        stretch=Link(page,"预览伸懒腰",614,81,134,delegate {
            if(activity.CompanionDays>=3)preview("stretch");
        });
        UpdateAlbum();
        refresh.Tick+=delegate{if(Visible&&WindowState!=FormWindowState.Minimized)UpdateAlbum();};
        refresh.Start();
    }
    int S(int units){return (int)Math.Round(units*scale);}
    Rectangle Box(int x,int y,int w,int h){return Rectangle.FromLTRB(S(x),S(y),S(x+w),S(y+h));}
    Font Face(int pixels,bool heavy) {
        return new Font("Microsoft YaHei UI",(float)(pixels*scale),heavy?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
    }
    Button Link(Control parent,string label,int x,int y,int w,Action action) {
        var b=new Button{
            Bounds=Box(x,y,w,35),Text=label,Font=bold,FlatStyle=FlatStyle.Flat,
            BackColor=Purple,ForeColor=Cream,Cursor=Cursors.Hand,UseVisualStyleBackColor=false
        };
        b.FlatAppearance.BorderSize=0;
        b.Click+=delegate{action();};
        parent.Controls.Add(b);
        return b;
    }
    RadioButton Place(string label,int x,bool byLamp) {
        var b=new RadioButton{Bounds=Box(x,443,89,34),Text=label,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
        b.Click+=delegate {
            if(activity.ActiveDays("python")>=3)activity.PythonByLamp=byLamp;
            Notify();
        };
        page.Controls.Add(b);
        return b;
    }
    Button Card(bool award,int number,Action<string> preview) {
        var b=new Collectible((g,on)=>PaintCard(g,award,number,on)) {
            Name=(award?"reward":"stage")+number,
            Bounds=award?Box(Detail+(number-1)*108,271,AwardWidth,115):
                Box(Detail+(number-1)*180,125,StageWidth,103)
        };
        b.Click+=delegate {
            if(selection==null||!b.Enabled)return;
            preview((award?"award:":"stage:")+selection.Id+":"+number);
        };
        page.Controls.Add(b);
        return b;
    }
    void Notify() {
        previous=null;
        UpdateAlbum();
        if(Changed!=null)Changed();
    }
    void Switch(Tab target) {
        if(tab==target)return;
        tab=target;
        scroll.AutoScrollPosition=Point.Empty;
        SyncControls();
    }
    void UpdateAlbum() {
        var now=DateTime.Now;
        front=activity.Front(now);
        var rows=scene.Names.Keys.Union(Partners.Ids).Select(id=>new Entry{
            Id=id,Days=id=="idle"?activity.CompanionDays:activity.ActiveDays(id),
            Recent=activity.RecentDays(id,now),Writes=activity.WriteTurns(id,now),
            Stage=Partners.Is(id)?activity.PartnerStage(id):0,
            Growth=Partners.Is(id)?activity.Progress(id,now):default(PartnerProgress)
        }).ToList();
        string state=String.Join("|",activity.CompanionDays,activity.Books,activity.PythonByLamp,
            activity.PinPython,activity.SaveFailed,activity.PinnedPartner,front,String.Join(",",guests()),
            String.Join(",",rows.Select(r=>r.Id+"/"+r.Days+"/"+r.Recent+"/"+r.Writes+"/"+r.Stage+
                "/"+r.Growth.Level+"/"+r.Growth.Away+"/"+r.Growth.Rank)));
        if(state==previous)return;
        previous=state;
        entries=rows.Where(r=>r.Id!="idle"&&(r.Days>0||r.Stage>0))
            .OrderByDescending(r=>r.Writes).ThenByDescending(r=>r.Recent)
            .ThenByDescending(r=>r.Days).ThenBy(r=>r.Id).ToList();
        ranked=rows.Where(r=>Partners.Is(r.Id)).OrderByDescending(r=>r.Writes)
            .ThenByDescending(r=>r.Id==front).ThenByDescending(r=>r.Days)
            .ThenBy(r=>Partners.Label(r.Id)).ToList();
        if(!browsing||selected==null)selected=front;
        int at=ranked.FindIndex(r=>r.Id==selected);
        if(at<0){at=0;selected=ranked[0].Id;}
        updating=true;
        int top=roster.TopIndex;
        roster.BeginUpdate();
        try{
            roster.Items.Clear();
            foreach(var r in ranked)roster.Items.Add(Partners.Label(r.Id));
            roster.SelectedIndex=at;
            if(browsing&&top>=0&&top<=at&&at<top+VisibleRows)roster.TopIndex=top;
        }finally{roster.EndUpdate();updating=false;}
        journal.Text="全部足迹  "+entries.Count;
        SyncControls();
    }
    static void Highlight(Button b,bool on){
        b.BackColor=on?Gold:Purple;
        b.ForeColor=on?Ink:Cream;
    }
    void SyncControls() {
        selection=ranked.First(r=>r.Id==selected);
        bool main=tab==Tab.Partners;
        bool python=main&&selected=="python";
        bool fixedSeat=!String.IsNullOrEmpty(activity.PinnedPartner);
        bool fixedHere=activity.PinnedPartner==selected;
        Highlight(partners,main);Highlight(home,tab==Tab.Diary);Highlight(journal,tab==Tab.Journal);
        int height=S(tab==Tab.Journal&&entries.Count>0?Math.Max(Body,98+entries.Count*55):Body);
        page.Size=new Size(scroll.Width-(height>scroll.Height?SystemInformation.VerticalScrollBarWidth:0),height);
        roster.Visible=show.Visible=stick.Visible=automatic.Visible=main;
        for(int i=0;i<forms.Length;i++)SyncCard(forms[i],false,i+1,main);
        for(int i=0;i<awards.Length;i++)SyncCard(awards[i],true,i+1,main);
        stick.Text=fixedHere?"已常驻":"常驻桌前";
        Highlight(stick,fixedHere);
        Highlight(automatic,!fixedSeat);
        show.Enabled=stick.Enabled=activity.PartnerStage(selected)>0;
        if(!show.Enabled)show.BackColor=stick.BackColor=Edge;else show.BackColor=Teal;
        automatic.Text=fixedSeat?"恢复自动":"自动轮换";
        stretch.Visible=tab==Tab.Diary&&activity.CompanionDays>=3;
        deliver.Visible=python&&activity.PythonStage>=3;
        books.Visible=lamp.Visible=python;
        pin.Visible=python&&!fixedSeat;
        books.Enabled=lamp.Enabled=activity.ActiveDays("python")>=3;
        pin.Enabled=activity.PythonStage>0;
        books.Checked=!activity.PythonByLamp;
        lamp.Checked=activity.PythonByLamp;
        pin.Checked=activity.PinPython;
        page.Invalidate(true);
    }
    void SyncCard(Button b,bool reward,int index,bool visible) {
        b.Visible=visible;
        b.Enabled=reward?selection.Growth.Rank>=index:selection.Growth.Best>=index;
        string what=reward?Partners.Award(index)+" "+Partners.Reward(selected,index):Partners.Step(selected,index);
        int days=(reward?PartnerProgress.Milestones:Milestones)[index-1];
        b.AccessibleName=Partners.Label(selected)+" "+days+" 天 "+what+(b.Enabled?"，桌上预览":"，尚未解锁");
    }
    void LabelAt(Graphics g,string text,Font font,Color color,int x,int y,int w,int h,bool right=false) {
        TextRenderer.DrawText(g,text,font,Box(x,y,w,h),color,TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|
            TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.PreserveGraphicsTranslateTransform|
            (right?TextFormatFlags.Right:TextFormatFlags.Left));
    }
    void Center(Graphics g,string text,Font font,Color color,int x,int y,int w,int h) {
        TextRenderer.DrawText(g,text,font,Box(x,y,w,h),color,TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|
            TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.HorizontalCenter|
            TextFormatFlags.PreserveGraphicsTranslateTransform);
    }
    void Fill(Graphics g,Color color,int x,int y,int w,int h) {
        using(var brush=new SolidBrush(color))g.FillRectangle(brush,Box(x,y,w,h));
    }
    void Star(Graphics g,int x,int y,Color color) {
        Fill(g,color,x-1,y-5,2,10);Fill(g,color,x-5,y-1,10,2);
    }
    void PaintHeader(object sender,PaintEventArgs e) {
        var g=e.Graphics;
        if(Icon!=null)g.DrawIcon(Icon,Box(22,13,40,40));
        LabelAt(g,"成长图鉴",title,Cream,74,12,116,42);
        Star(g,196,29,Gold);Fill(g,Gold,206,38,4,4);
        Fill(g,Gold,0,Header-3,Units,3);
    }
    void Picture(Graphics g,string id,int stage,int x,int y,int size) {
        Bitmap image;
        string key=id+"/"+stage;
        if(!images.TryGetValue(key,out image))images.Add(key,image=scene.Portrait(id,stage));
        Blit(g,image,x,y,size,Partners.Is(id)?5:0);
    }
    void Current(Graphics g,Entry r,int x,int y,int size) {
        if(r.Stage==0){Picture(g,r.Id,1,x,y,size);return;}
        Bitmap image;
        string key=r.Id+"/current/"+r.Growth.Level+"/"+r.Growth.Rank;
        if(!images.TryGetValue(key,out image))images.Add(key,image=scene.CurrentPortrait(r.Id,r.Growth));
        Blit(g,image,x,y,size,4);
    }
    void Award(Graphics g,string id,int rank,int x,int y,int size) {
        Bitmap image;
        string key=id+"/reward/"+rank;
        if(!images.TryGetValue(key,out image))images.Add(key,image=scene.AwardPortrait(id,rank));
        Blit(g,image,x,y,size,2);
    }
    void Blit(Graphics g,Bitmap image,int x,int y,int size,int margin) {
        g.PixelOffsetMode=PixelOffsetMode.Half;
        g.InterpolationMode=InterpolationMode.NearestNeighbor;
        g.DrawImage(image,Box(x,y,size,size),margin,margin,image.Width-2*margin,image.Height-2*margin,GraphicsUnit.Pixel);
    }
    void Meter(Graphics g,int x,int y,int total,int filled,int step,Color color) {
        for(int i=0;i<total;i++)Fill(g,i<filled?color:Edge,x+step*i,y,step-4,9);
    }
    void PaintRow(object sender,DrawItemEventArgs e) {
        if(e.Index<0||e.Index>=ranked.Count)return;
        var r=ranked[e.Index];
        bool on=(e.State&DrawItemState.Selected)!=0;
        var g=e.Graphics;
        var rect=e.Bounds;
        int rowTop=(int)Math.Round(rect.Top/scale);
        using(var bg=new SolidBrush(on?Purple:Soft))g.FillRectangle(bg,rect);
        if(on)Fill(g,Gold,0,rowTop,4,Row);
        Current(g,r,6,rowTop+2,44);
        Color fg=on?Cream:r.Stage>0?Ink:Muted;
        LabelAt(g,Partners.Label(r.Id),bold,fg,53,rowTop,94,Row);
        int edge=(int)Math.Round(rect.Width/scale)-8;
        string count=r.Id=="idle"?"陪伴":r.Stage==0?"未解锁":r.Growth.Level==0?"休眠":r.Writes+" 轮";
        LabelAt(g,count,note,on?Gold:r.Writes>0?Teal:Muted,146,rowTop,edge-146,Row,true);
        if((e.State&DrawItemState.Focus)!=0)e.DrawFocusRectangle();
    }
    void PaintCard(Graphics g,bool reward,int n,bool hover) {
        var r=selection;
        if(r==null)return;
        var p=r.Growth;
        int w=reward?AwardWidth:StageWidth,h=reward?115:103;
        int days=(reward?PartnerProgress.Milestones:Milestones)[n-1];
        bool open=reward?p.Rank>=n:p.Best>=n;
        bool current=!reward&&p.Level==n;
        Color tone=!open?Soft:hover?Gold:reward?Peach:Tints[n-1];
        Fill(g,tone,0,0,w,h);
        if(reward)Award(g,r.Id,n,(w-48)/2,23,48);
        else Picture(g,r.Id,n,(w-56)/2,21,56);
        if(!open) {
            Fill(g,Color.FromArgb(108,Soft),0,0,w,h);
            Fill(g,Muted,w-15,8,7,6);
            Fill(g,Soft,w-13,10,3,4);
            Fill(g,Muted,w-17,13,11,7);
        }else if(current||hover) {
            Star(g,15,14,Cream);
            Star(g,w-15,14,Cream);
        }
        Center(g,days+" 天",note,open?Ink:Muted,0,2,w,22);
        Center(g,reward?Partners.Reward(r.Id,n):Partners.Step(r.Id,n),bold,open?Ink:Muted,0,reward?69:75,w,23);
        if(reward)Center(g,Partners.Award(n),note,open?Rose:Muted,0,90,w,20);
        Fill(g,!open?Edge:hover?Purple:current?Teal:reward?Gold:Edge,0,h-3,w,3);
    }
    string Status(Entry r) {
        var p=r.Growth;
        if(p.Best==0)return "首次写入 "+Partners.Label(r.Id)+" 文件后解锁。";
        if(p.RecoverDays>0)
            return (p.Away>0?"已离开 "+p.Away+" 个活跃日":"正在复苏")+"，再活跃 "+p.RecoverDays+" 天就能恢复到"+Levels[p.Best]+"。";
        if(p.Away>0)return "已离开 "+p.Away+" 个活跃日，再离开 "+(p.NextAway-p.Away)+" 个活跃日将"+(p.Level==1?"休眠":"回退一阶")+"。";
        if(p.Best<3)return "再"+(r.Id=="idle"?"陪伴":"活跃")+" "+(Milestones[p.Best]-p.Days)+" 天，解锁「"+Partners.Step(r.Id,p.Best+1)+"」。";
        return r.Id=="idle"?"桌灯的三种形态已集齐。":"三种形态已集齐。回退或休眠时，仍能预览所有收藏。";
    }
    void PaintPartners(Graphics g) {
        var r=selection;
        if(r==null)return;
        var p=r.Growth;
        Fill(g,Soft,0,0,Split,Body);
        Fill(g,Edge,Split,0,1,Body);
        LabelAt(g,"近 7 天",bold,Ink,22,5,110,34);
        LabelAt(g,"写入轮次",note,Muted,118,5,98,34,true);
        Fill(g,p.Best==0?Soft:p.RecoverDays>0?Peach:Mint,Detail,13,78,78);
        Current(g,r,Detail+2,15,74);
        LabelAt(g,Partners.Label(r.Id)+"  "+Partners.Name(r.Id),title,Ink,365,6,343,36);
        bool current=front==r.Id;
        Fill(g,current?Teal:Soft,714,12,88,27);
        Center(g,current?(activity.PinnedPartner==r.Id?"常驻桌前":"正在桌前"):p.Best==0?"未解锁":"已收藏",
            bold,current?Cream:Muted,714,12,88,27);
        string summary=r.Id=="idle"?"累计陪伴 "+p.Days+" 天    没有文件写入时也会成长":
            "累计活跃 "+p.Days+" 天    近 7 天活跃 "+r.Recent+" 天    写入 "+r.Writes+" 轮";
        LabelAt(g,p.Best==0?"未解锁":Levels[p.Level],bold,p.RecoverDays>0?Rose:Teal,366,40,50,26);
        LabelAt(g,summary,body,Muted,421,40,381,26);
        LabelAt(g,Status(r),note,p.RecoverDays>0?Rose:Muted,366,66,436,26);
        LabelAt(g,"形态收藏   "+p.Best+" / 3",bold,Purple,Detail,94,147,30);
        LabelAt(g,"小屋空闲时，点击已解锁的卡片可在桌前预览。",note,Muted,420,94,382,30,true);
        LabelAt(g,"长期收藏   "+p.Rank+" / 5",bold,Purple,Detail,236,124,30);
        int progress=p.Next==0?130:p.Days*130/p.Next;
        Fill(g,Edge,400,248,130,7);
        Fill(g,Teal,400,248,progress,7);
        string next=p.Next==0?"已集齐全部长期收藏":("再"+(r.Id=="idle"?"陪伴":"活跃")+" "+(p.Next-p.Days)+" 天，获得「"+Partners.Reward(r.Id,p.Rank+1)+"」");
        LabelAt(g,next,bold,Teal,540,236,262,30,true);
        if(r.Id=="python") {
            if(p.Days<3)LabelAt(g,"累计活跃 3 天可选择位置",note,Muted,462,445,271,29);
        }else if(r.Id=="idle") {
            LabelAt(g,"桌灯只累计陪伴天数，不会回退。所有工具共享进度，每个自然日记一次。",note,Muted,Detail,446,DetailWidth,25);
            LabelAt(g,"自动轮换按近 7 天的写入轮次选伙伴，平局时保留原来的伙伴。",note,Muted,Detail,473,DetailWidth,25);
        }else {
            LabelAt(g,"连续 14、21、28 个活跃日只使用其他伙伴时，分别降至二阶、一阶、休眠。",note,Muted,Detail,446,DetailWidth,25);
            LabelAt(g,"重新写入这类文件，每天恢复一阶。休息和纯聊天都不计入离开天数。",note,Muted,Detail,473,DetailWidth,25);
        }
        Fill(g,Edge,Detail,511,DetailWidth,1);
        string status=activity.SaveFailed?"进度保存异常，请检查存档版本和目录权限。":
            "当前桌前    "+Partners.Label(front)+" "+Partners.Name(front)+"    "+
            (String.IsNullOrEmpty(activity.PinnedPartner)?"自动轮换":"已常驻");
        LabelAt(g,status,bold,activity.SaveFailed?Rose:Purple,Detail,514,DetailWidth,34);
    }
    void PaintDiary(Graphics g) {
        int days=activity.CompanionDays,count=activity.Books,bound=count/15,loose=count%15;
        var ids=guests();
        int rank=days>=3?2:days>0?1:0;
        Fill(g,Lavender,28,30,132,132);
        if(ids.Length>=2) {
            if(ids.Length==2) {
                Picture(g,ids[0],rank,30,41,78);
                Picture(g,ids[1],rank,79,80,78);
            }else{
                Picture(g,ids[1],rank,63,34,62);
                Picture(g,ids[0],rank,30,93,64);
                Picture(g,ids[2],rank,93,93,64);
            }
        }else if(ids.Length>0)Picture(g,ids[0],rank,38,40,112);
        else Picture(g,"idle",Math.Max(1,activity.PartnerStage("idle")),38,40,112);
        LabelAt(g,ids.Length>1?"同桌伙伴":"陪伴日记",heading,Ink,187,30,118,34);
        LabelAt(g,"已陪伴 "+days+" 天",bold,Purple,314,30,234,34);
        LabelAt(g,ids.Length==0?"接入工具后开始工作，或从桌景菜单补录历史记录。":
            "所有工具共享陪伴进度，同一天只记一次。",body,Ink,187,75,526,30);
        Meter(g,187,130,3,days,58,Purple);
        LabelAt(g,days>=3?"第 3 天学会了伸懒腰":"再陪伴 "+(3-days)+" 天就会伸懒腰",note,Muted,374,119,329,30);
        Fill(g,Edge,28,191,684,1);
        Fill(g,Peach,28,219,132,132);
        Picture(g,"books",bound>0?2:count>0?1:0,46,237,96);
        LabelAt(g,"书架",heading,Ink,187,219,64,32);
        LabelAt(g,"共 "+count+" 本",bold,Rose,260,219,157,32);
        LabelAt(g,"合订本 "+bound+" 册    散书 "+loose+" 本",bold,Rose,434,219,278,32,true);
        LabelAt(g,"写文档每轮添 1 本，还差 "+(15-loose)+" 本就能装订第 "+(bound+1)+" 册。",
            body,Ink,187,263,530,30);
        Meter(g,187,318,15,loose,22,Rose);
        LabelAt(g,"本册进度   "+loose+" / 15 本",note,Muted,528,307,184,31,true);
        Fill(g,Edge,28,385,684,1);
        LabelAt(g,activity.SaveFailed?"进度保存异常，请检查存档版本和目录权限。":
            "陪伴日与活跃日按本地日期累计。预览动作不增加进度。",note,activity.SaveFailed?Rose:Muted,28,398,684,35);
    }
    void PaintJournal(Graphics g,Rectangle clip) {
        if(entries.Count==0) {
            Fill(g,Peach,28,34,112,112);
            Picture(g,"books",0,36,42,96);
            LabelAt(g,"等一份新作品",heading,Ink,164,42,520,35);
            LabelAt(g,"打开「按写入类型布置」后修改文件，或从桌景菜单补录历史记录。",body,Ink,164,82,560,36);
            return;
        }
        LabelAt(g,"工作类别",bold,Ink,24,10,188,32);
        LabelAt(g,"累计活跃",bold,Ink,198,10,121,32,true);
        LabelAt(g,"近 7 天写入",bold,Ink,331,10,116,32,true);
        LabelAt(g,"近 7 天活跃",bold,Ink,487,10,206,32);
        for(int i=0;i<entries.Count;i++) {
            int y=49+i*55;
            if(S(y)>clip.Bottom||S(y+55)<clip.Top)continue;
            var r=entries[i];
            if(i%2==0)Fill(g,Soft,15,y,704,55);
            Current(g,r,24,y+5,44);
            LabelAt(g,scene.Names[r.Id],body,Ink,81,y,148,55);
            LabelAt(g,r.Days+" 天",body,Ink,227,y,92,55,true);
            LabelAt(g,r.Writes+" 轮",body,Ink,333,y,114,55,true);
            Meter(g,487,y+23,7,r.Recent,20,Teal);
            LabelAt(g,r.Recent==0?"休息中":r.Recent+" 天",bold,r.Recent==0?Muted:Teal,634,y,64,55,true);
        }
        LabelAt(g,"同类文件每天只记一次。近 7 天没有写入时，已积累的天数仍会保留。",note,Muted,24,55+55*entries.Count,686,32);
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys keyData) {
        if(keyData==Keys.Escape){Close();return true;}
        if(keyData==(Keys.Control|Keys.Tab)||keyData==(Keys.Control|Keys.Shift|Keys.Tab)) {
            Switch((Tab)(((int)tab+((keyData&Keys.Shift)!=0?2:1))%3));
            (tab==Tab.Journal?journal:tab==Tab.Partners?partners:home).Focus();
            return true;
        }
        if(!roster.Focused&&(keyData==Keys.PageUp||keyData==Keys.PageDown)) {
            int step=Math.Max(S(55),scroll.ClientSize.Height-S(55));
            int target=-scroll.AutoScrollPosition.Y+(keyData==Keys.PageDown?step:-step);
            scroll.AutoScrollPosition=new Point(0,Math.Max(0,target));
            return true;
        }
        return base.ProcessCmdKey(ref msg,keyData);
    }
    protected override void Dispose(bool disposing) {
        if(disposing)refresh.Dispose();
        base.Dispose(disposing);
        if(disposing) {
            foreach(var image in images.Values)image.Dispose();
            title.Dispose();heading.Dispose();body.Dispose();note.Dispose();bold.Dispose();
        }
    }
}
