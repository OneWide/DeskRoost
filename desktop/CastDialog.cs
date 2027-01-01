using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

internal sealed class CastChoice {
    internal string Id,Name,Skin,Mode;
    internal int Count;
    internal long Last;
    internal bool Connected,Active;
    internal CastChoice Copy(){return (CastChoice)MemberwiseClone();}
}

// The controls edit a private snapshot. Only the owner applies it after OK.
// The miniature stage has its own surface and never touches activity or hooks.
internal sealed class CastDialog : Form {
    sealed class Paper : Panel {
        internal Paper(){DoubleBuffered=true;}
    }
    const int Units=688, Header=202, Columns=38, Row=68, Footer=64;
    static readonly Color Ink=Color.FromArgb(52,40,72), Purple=Color.FromArgb(88,61,111),
        Cream=Color.FromArgb(255,248,230), Edge=Color.FromArgb(226,209,184),
        Muted=Color.FromArgb(106,87,103), Gold=Color.FromArgb(255,202,116),
        Teal=Color.FromArgb(30,110,106), Rose=Color.FromArgb(163,66,71),
        Soft=Color.FromArgb(244,231,207), Lilac=Color.FromArgb(225,209,240);
    static readonly string[] Skins=Roster.Skins;
    readonly string[] SkinNames={
        Ui.T("龙娘敲键盘","Typing Dragon"),
        Ui.T("鲸鱼娘吃饭","Rice Bowl Whale"),
        Ui.T("双星猫娘画星轨","Twin-Star Cat")
    };
    static readonly string[] Modes={"auto","pin","hide"};
    readonly string[] ModeNames={Ui.T("自动","Auto"),Ui.T("固定","Pin"),Ui.T("隐藏","Hide")};
    static readonly string[] NoProps=new string[0];
    static readonly Color[] Tints={Color.FromArgb(229,215,241),Color.FromArgb(196,228,250),Color.FromArgb(215,220,254)};
    readonly double scale;
    readonly Font title,body,bold,note;
    readonly Scene preview=new Scene();
    readonly Dictionary<string,Bitmap> pictures=new Dictionary<string,Bitmap>();
    readonly Timer timer=new Timer{Interval=125};
    readonly Paper banner=new Paper(), stage=new Paper(), list=new Paper();
    readonly Panel scroll=new Panel{AutoScroll=true,Name="sources"};
    readonly CheckBox demo;
    readonly Label hint,caption;
    readonly Button save;
    readonly Button[] limits=new Button[3];
    readonly List<Button[]> modes=new List<Button[]>();
    int tick;
    string[] actors,poses;
    internal int Limit {get;private set;}
    internal CastChoice[] Choices {get;private set;}

    internal CastDialog(Scene scene,CastChoice[] choices,int limit) {
        Choices=(choices??new CastChoice[0]).Where(c=>c!=null).Select(c=>c.Copy()).ToArray();
        foreach(var c in Choices){
            c.Mode=Roster.Mode(c.Mode);
            c.Skin=Roster.Skin(c.Skin,Roster.DefaultSkin(c.Id));
        }
        Limit=Math.Min(3,Math.Max(Pinned,Math.Max(1,limit)));
        Text=Desktop.Brand+Ui.T(" 角色与座位"," Characters and Seats");
        AutoScaleMode=AutoScaleMode.None;
        StartPosition=FormStartPosition.Manual;
        FormBorderStyle=FormBorderStyle.FixedSingle;
        MaximizeBox=false;
        BackColor=Cream;ForeColor=Ink;
        var area=Screen.FromPoint(Cursor.Position).WorkingArea;
        using(var g=Graphics.FromHwnd(IntPtr.Zero))
            scale=Math.Min(g.DpiX/96.0,Math.Min((area.Width-32.0)/Units,
                (area.Height-56.0)/(Header+Columns+Row+Footer)));
        title=Face(23,true);body=Face(14,false);bold=Face(14,true);note=Face(13,false);
        Font=body;
        int rows=Math.Max(1,Math.Min(4,Choices.Length));
        int height=Math.Min(S(Header+Columns+Row*rows+Footer),
            area.Height-(Height-ClientSize.Height)-S(16));
        ClientSize=new Size(S(Units),height);
        Location=new Point(area.Left+(area.Width-Width)/2,area.Top+(area.Height-Height)/2);

        banner.Bounds=Box(0,0,Units,Header);
        banner.BackColor=Ink;
        banner.Paint+=Banner;
        Controls.Add(banner);
        stage.Bounds=Box(17,6,256,164);
        stage.Paint+=delegate(object sender,PaintEventArgs e){
            Pixel(e.Graphics,preview.Frame,stage.ClientRectangle);
        };
        banner.Controls.Add(stage);
        caption=new Label{Bounds=Box(10,168,270,25),ForeColor=Gold,Font=note,
            TextAlign=ContentAlignment.MiddleCenter,AutoEllipsis=true,UseMnemonic=false};
        banner.Controls.Add(caption);
        for(int i=0;i<limits.Length;i++){
            int n=i+1;
            limits[i]=MakeButton(banner,"limit"+n,Ui.En?Ui.Count(n,"seat"):n+" 位",402+i*88,56,82,34,delegate{
                if(n<Pinned){
                    Warn(Ui.T("已固定 {0} 位。减少座位前，请先取消固定。",
                        "{0} characters are pinned. Unpin some before reducing seats.",Pinned));
                    return;
                }
                Limit=n;UpdateCast();
            });
            limits[i].AccessibleName=Ui.T("最多显示 {0} 位",n==1?"Show up to {0} character":"Show up to {0} characters",n);
        }
        demo=new CheckBox{Bounds=Box(304,156,326,31),Name="demo",Text=Ui.T("演示工作动作（不计入记录）","Preview work animations (no activity logged)"),
            Checked=true,ForeColor=Gold,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
        demo.CheckedChanged+=delegate{UpdateCast();};
        banner.Controls.Add(demo);
        var head=new Paper{Bounds=Box(0,Header,Units,Columns),BackColor=Soft};
        head.Paint+=delegate(object sender,PaintEventArgs e){
            TextAt(e.Graphics,Ui.T("工作来源","Agent"),bold,Ink,22,0,164,Columns);
            TextAt(e.Graphics,Ui.T("近 7 天","Last 7 days"),bold,Ink,195,0,86,Columns,true);
            TextAt(e.Graphics,Ui.T("展示方式","Seat mode"),bold,Ink,304,0,172,Columns,true);
            TextAt(e.Graphics,Ui.T("角色形象","Character"),bold,Ink,503,0,146,Columns,true);
        };
        Controls.Add(head);
        scroll.SetBounds(0,head.Bottom,ClientSize.Width,height-S(Footer)-head.Bottom);
        Controls.Add(scroll);
        int listHeight=S(Choices.Length*Row);
        list.Size=new Size(scroll.ClientSize.Width-(listHeight>scroll.ClientSize.Height?SystemInformation.VerticalScrollBarWidth:0),listHeight);
        list.Paint+=PaintRows;
        scroll.Controls.Add(list);
        for(int i=0;i<Choices.Length;i++)AddSource(Choices[i],i);
        if(Choices.Length==0)scroll.Controls.Add(new Label{Text=Ui.T("暂无工作来源","No agents available"),Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter});
        var foot=new Paper{BackColor=Soft};
        foot.SetBounds(0,scroll.Bottom,ClientSize.Width,height-scroll.Bottom);
        Controls.Add(foot);
        hint=new Label{Bounds=Box(22,5,426,54),Font=note,TextAlign=ContentAlignment.MiddleLeft};
        foot.Controls.Add(hint);
        var cancel=MakeButton(foot,"cancel",Ui.T("取消","Cancel"),467,14,86,36,null);
        Style(cancel,Cream,Ink);
        cancel.DialogResult=DialogResult.Cancel;
        CancelButton=cancel;
        save=MakeButton(foot,"save",Ui.T("保存布置","Save layout"),563,14,104,36,delegate{
            if(Pinned<=Limit)DialogResult=DialogResult.OK;
        });
        Style(save,Purple,Cream);
        AcceptButton=save;
        // Portrait() hands ownership of the small copy to this dialog.
        foreach(string skin in Skins)pictures.Add(skin,scene.Portrait(skin=="codex"?"dragon":skin,1));
        UpdateCast();
        timer.Tick+=delegate{
            if(!Visible||WindowState==FormWindowState.Minimized)return;
            tick=(tick+1)%96;Render();
        };
        Shown+=delegate{timer.Start();};
        FormClosed+=delegate{timer.Stop();};
    }
    int Pinned {get{return Choices.Count(c=>c.Mode=="pin");}}
    int S(int units){return (int)Math.Round(units*scale);}
    Rectangle Box(int x,int y,int w,int h){return Rectangle.FromLTRB(S(x),S(y),S(x+w),S(y+h));}
    Font Face(int px,bool heavy){return new Font(Ui.En?"Segoe UI":"Microsoft YaHei UI",(float)(px*scale),
        heavy?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);}
    Button MakeButton(Control parent,string name,string text,int x,int y,int width,int height,Action action){
        var b=new Button{Bounds=Box(x,y,width,height),Text=text,Name=name,Font=bold,FlatStyle=FlatStyle.Flat,
            Cursor=Cursors.Hand,UseVisualStyleBackColor=false};
        b.FlatAppearance.BorderSize=0;
        if(action!=null)b.Click+=delegate{action();};
        parent.Controls.Add(b);
        return b;
    }
    static void Style(Button b,Color bg,Color fg){b.BackColor=bg;b.ForeColor=fg;}
    void AddSource(CastChoice item,int index){
        int top=index*Row;
        var buttons=new Button[3];
        modes.Add(buttons);
        for(int j=0;j<Modes.Length;j++){
            string mode=Modes[j];
            buttons[j]=MakeButton(list,mode+"_"+item.Id,ModeNames[j],303+j*59,top+18,56,32,delegate{
                if(mode=="pin" && item.Mode!="pin" && Pinned>=Limit){
                    Warn(Limit==3
                        ?Ui.T("最多固定 3 位，请先取消其他角色的固定。","All 3 seats are pinned. Unpin another character first.")
                        :Ui.T("座位已固定满。请增加座位或取消其他角色的固定。","All seats are pinned. Add a seat or unpin a character."));
                    return;
                }
                item.Mode=mode;
                UpdateCast();
            });
            buttons[j].AccessibleName=item.Name+" "+ModeNames[j];
        }
        var skin=new ComboBox{Name="skin_"+item.Id,AccessibleName=Ui.T("{0} 的角色形象","Character for {0}",item.Name),
            Width=S(153),DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,
            ForeColor=Ink,BackColor=Color.FromArgb(255,253,244),Cursor=Cursors.Hand};
        skin.Items.AddRange(SkinNames);
        skin.SelectedIndex=Array.IndexOf(Skins,item.Skin);
        list.Controls.Add(skin);
        skin.Location=new Point(S(500),S(top+Row/2)-skin.Height/2);
        skin.SelectedIndexChanged+=delegate{
            if(skin.SelectedIndex<0)return;
            item.Skin=Skins[skin.SelectedIndex];UpdateCast();
        };
    }
    void Warn(string text){hint.Text=text;hint.ForeColor=Rose;}
    void UpdateCast(){
        for(int i=0;i<limits.Length;i++){
            bool chosen=i+1==Limit;
            Style(limits[i],chosen?Gold:Purple,chosen?Ink:Cream);
            limits[i].AccessibleDescription=chosen?Ui.T("已选择","Selected"):"";
        }
        for(int i=0;i<Choices.Length;i++)for(int j=0;j<Modes.Length;j++){
            bool chosen=Choices[i].Mode==Modes[j];
            var button=modes[i][j];
            Style(button,chosen?Purple:Soft,chosen?Cream:Ink);
            button.AccessibleDescription=chosen?Ui.T("已选择","Selected"):"";
        }
        var seats=Roster.Seats(Choices,Limit);
        actors=seats.Select(c=>c.Skin).ToArray();
        poses=seats.Select(c=>demo.Checked?"tool":"idle").ToArray();
        caption.Text=Ui.T("预览  ","Preview  ")+(seats.Length==0
            ?Ui.T("空桌，可固定角色入座","Pin a character to fill a seat")
            :String.Join(Ui.En?", ":"、",seats.Select(c=>c.Name)));
        demo.Enabled=seats.Length>0;
        save.Enabled=Pinned<=Limit;
        hint.ForeColor=Muted;
        hint.Text=Ui.T("未接入的来源也能固定角色，此操作不会连接工具。\n隐藏角色不会停止记录，所有来源共享成长进度。",
            "You can pin a character without connecting its agent.\nHidden agents still contribute to shared progress.");
        if(!save.Enabled)Warn(Ui.T("最多固定 3 位，请先取消多余的固定。","Unpin extra characters to stay within the 3-seat limit."));
        list.Invalidate();
        Render();
    }
    void Render(){
        preview.Paint(tick,false,false,actors,poses,NoProps,0,GrowthFrame.Still(0,0));
        stage.Invalidate();
    }
    static void Pixel(Graphics g,Bitmap image,Rectangle target){
        g.PixelOffsetMode=PixelOffsetMode.Half;g.InterpolationMode=InterpolationMode.NearestNeighbor;
        g.DrawImage(image,target,0,0,image.Width,image.Height,GraphicsUnit.Pixel);
    }
    void TextAt(Graphics g,string text,Font font,Color color,int x,int y,int w,int h,bool center=false){
        TextRenderer.DrawText(g,text,font,Box(x,y,w,h),color,TextFormatFlags.NoPadding|
            TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|
            TextFormatFlags.EndEllipsis|(center?TextFormatFlags.HorizontalCenter:TextFormatFlags.Left));
    }
    void Fill(Graphics g,Color color,int x,int y,int w,int h){
        using(var b=new SolidBrush(color))g.FillRectangle(b,Box(x,y,w,h));
    }
    void Banner(object sender,PaintEventArgs e){
        var g=e.Graphics;
        TextAt(g,Ui.T("桌景角色","Characters"),title,Cream,302,10,144,37);
        int star=Ui.En?440:414;
        Fill(g,Gold,star,23,2,10);Fill(g,Gold,star-4,27,10,2);Fill(g,Gold,star+13,34,4,4);
        TextAt(g,Ui.T("同桌上限","Seat limit"),bold,Gold,303,56,96,34);
        TextAt(g,Ui.T("固定角色先入座，自动模式优先选正在工作的来源。","Pinned characters sit first. Auto favors busy agents."),body,Cream,303,95,374,21);
        TextAt(g,Ui.T("三人同桌时，近 7 天提交轮次最多的坐中间。","With 3 seats, the 7-day leader takes the middle seat."),body,Cream,303,116,374,21);
        TextAt(g,Ui.T("轮次相同看最近使用时间。未使用的来源不会自动入座。","Recent use breaks ties. Auto skips unused agents."),note,Lilac,303,138,374,20);
        Fill(g,Gold,0,Header-3,Units,3);
    }
    void PaintRows(object sender,PaintEventArgs e){
        var g=e.Graphics;
        for(int i=0;i<Choices.Length;i++){
            int top=Row*i;
            if(S(top)>e.ClipRectangle.Bottom||S(top+Row)<e.ClipRectangle.Top)continue;
            var c=Choices[i];
            Fill(g,Tints[Array.IndexOf(Skins,c.Skin)],21,top+10,48,48);
            Pixel(g,pictures[c.Skin],Box(21,top+10,48,48));
            TextAt(g,c.Name,bold,Ink,81,top+9,111,26);
            string status=!c.Connected?Ui.T("未接入","Not connected"):c.Active?Ui.T("工作中","Working"):Ui.T("已接入","Connected");
            var tint=c.Connected?Teal:Muted;
            Fill(g,tint,82,top+43,6,6);
            TextAt(g,status,note,tint,94,top+34,102,24);
            TextAt(g,Ui.En?Ui.Count(c.Count,"turn"):c.Count+" 轮",bold,c.Count>0?Purple:Muted,191,top,94,Row,true);
            if(i+1<Choices.Length)Fill(g,Edge,21,top+Row-1,632,1);
        }
    }
    protected override void Dispose(bool disposing){
        if(disposing)timer.Dispose();
        base.Dispose(disposing);
        if(disposing){
            preview.Dispose();
            foreach(var picture in pictures.Values)picture.Dispose();
            title.Dispose();body.Dispose();note.Dispose();bold.Dispose();
        }
    }
}
