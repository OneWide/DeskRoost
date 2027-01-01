using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;

// All art is compiled into the EXE. Only the current set of props is composited.
internal sealed class Scene : IDisposable {
    readonly Dictionary<string,Bitmap> textures = new Dictionary<string,Bitmap>();
    internal readonly Dictionary<string,string> Names = new Dictionary<string,string>();
    readonly Dictionary<string,int> index = new Dictionary<string,int>();
    readonly string[] colors = {"#e95756","#4595bb","#70c56e","#956ace","#f6994d","#e44d63"};
    static Stream Resource(string file) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(file); }
    public readonly Bitmap Frame = new Bitmap(256,164,PixelFormat.Format32bppPArgb);
    public static readonly Rectangle Full = new Rectangle(0,0,256,164), Mini = new Rectangle(56,8,144,144);
    static readonly Dictionary<string,string> englishNames=new Dictionary<string,string>{
        {"docs","Documents"},{"chat","Chat"},{"art","Art"},{"assembly","Assembly"},
        {"notebook","Notebooks"},{"slides","Presentations"},{"sheets","Spreadsheets"},
        {"audio","Audio"},{"midi","Music"},{"video","Video"},{"model","3D modeling"},
        {"vector","Vector art"},{"research","Research"},{"translation","Translation"},{"meeting","Meetings"}
    };
    public Scene() { RefreshLanguage(); }
    internal void RefreshLanguage() {
        // Reload only labels on a language change. The icon indices stay fixed.
        bool first=index.Count==0;
        using(var reader=new StreamReader(Resource("Items.txt"))) {
            string s;
            while((s=reader.ReadLine())!=null) {
                int p=s.IndexOf(' '); if(p<0) continue;
                string id=s.Substring(0,p),english;
                if(first)index.Add(id,index.Count);
                Names[id]=Ui.En&&englishNames.TryGetValue(id,out english)?english:s.Substring(p+1);
            }
        }
    }
    Bitmap Load(string name) {
        Bitmap img;
        if(!textures.TryGetValue(name,out img)) {
            using(var stream=Resource(name+".png"))
            using(var src=new Bitmap(stream)) {
                img=new Bitmap(src.Width,src.Height,PixelFormat.Format32bppPArgb);
                using(var g=Graphics.FromImage(img)) {
                    g.CompositingMode=CompositingMode.SourceCopy;
                    g.DrawImageUnscaled(src,0,0);
                }
                textures.Add(name,img);
            }
        }
        return img;
    }
    void Draw(Graphics g,string sheet,int i,int x,int y,int w,int h,int cols=8) {
        g.DrawImage(Load(sheet),new Rectangle(x,y,w,h),i%cols*w,i/cols*h,w,h,GraphicsUnit.Pixel);
    }
    void Book(Graphics g,int i,bool bound) {
        // Keep the three background books. Five narrower spines on the
        // top shelf leave a double-width slot for a face-out gold volume.
        int x=i<5?(bound?221+i*4:211+i*5):196+(i-5)*5;
        int y=i<5?81:105;
        int w=i<5&&bound?4:5;
        int h=11+(i*7)%6;
        using(var spine=new SolidBrush(ColorTranslator.FromHtml(colors[i%colors.Length]))) {
            g.FillRectangle(Brushes.MidnightBlue,x,y-h,w,h);
            g.FillRectangle(spine,x+1,y-h+1,w-1,h-1);
            g.FillRectangle(Brushes.Wheat,x+2,y-h+2,1,h-4);
            g.FillRectangle(Brushes.Bisque,x+1,y-3,w-2,1);
        }
    }
    static void Glint(Graphics g,int x,int y,int radius) {
        g.FillRectangle(Brushes.Gold,x-radius,y,2*radius+1,1);
        g.FillRectangle(Brushes.Gold,x,y-radius,1,2*radius+1);
        g.FillRectangle(Brushes.LemonChiffon,x,y,1,1);
    }
    static void Volume(Graphics g,int x,int y) {
        g.FillRectangle(Brushes.MidnightBlue,x,y,10,18);
        g.FillRectangle(Brushes.Maroon,x+1,y+1,9,17);
        g.FillRectangle(Brushes.DarkSalmon,x+1,y+1,1,16);
        g.FillRectangle(Brushes.SaddleBrown,x+2,y+1,1,16);
        g.FillRectangle(Brushes.SandyBrown,x+3,y+1,7,16);
        g.FillRectangle(Brushes.Brown,x+4,y+2,5,14);
        foreach(int dy in new[]{2,14}){
            g.FillRectangle(Brushes.Gold,x+1,y+dy,2,1);
            g.FillRectangle(Brushes.Wheat,x+5,y+dy,3,1);
        }
        Glint(g,x+6,y+8,2);
        g.FillRectangle(Brushes.LemonChiffon,x+6,y+5,1,7);
    }
    void Shelf(Graphics g,int books,int tick,int binding) {
        if(books>=15){
            Volume(g,211,63);
            if(binding>=0){
                Glint(g,210,72-binding/2,1+binding%3);
                Glint(g,222,68-binding/3,2-binding%2);
            }else if(tick%96<7)Glint(g,219,65,1+(tick%96)/3);
        }
        for(int i=0;i<books%15;i++)Book(g,i,books>=15);
    }
    static readonly Point[] slots = {
        new Point(14,113),new Point(30,113),new Point(46,113),
        new Point(196,112),new Point(225,112)
    };
    public void Paint(int tick,bool night,bool mini,string phase,string[] items,int books) {
        Paint(tick,night,mini,phase,items,books,GrowthFrame.Still(items.Contains("python")?2:0,3));
    }
    public void Paint(int tick,bool night,bool mini,string phase,string[] items,int books,GrowthFrame state) {
        Paint(tick,night,mini,phase,items,books,state,null);
    }
    static readonly string[] Solo={"codex"},Duo={"codex","dsh"};
    static readonly Point[][] Seats={
        new Point[0],
        new[]{new Point(128,87)},
        new[]{new Point(98,76),new Point(158,76)},
        new[]{new Point(85,78),new Point(128,73),new Point(171,78)}
    };
    // Retain the previous two interfaces for existing callers.
    public void Paint(int tick,bool night,bool mini,string phase,string[] items,int books,GrowthFrame state,string dshPhase) {
        Paint(tick,night,mini,dshPhase==null?Solo:Duo,new[]{phase,dshPhase},items,books,state);
    }
    public void Paint(int tick,bool night,bool mini,string[] skins,string[] phases,string[] items,int books,GrowthFrame state) {
        int a=tick%48;
        string front=state.Partner;
        if(front==null && state.Stage>0)front="python";
        bool relic=Partners.Is(front)&&state.Rank>=3, year=relic&&state.Rank>=5;
        int count=skins==null?0:Math.Min(skins.Length,3);
        using(var g=Graphics.FromImage(Frame)) {
            g.Clear(Color.Transparent);
            g.PixelOffsetMode=PixelOffsetMode.Half;
            g.InterpolationMode=InterpolationMode.NearestNeighbor;
            if(!mini) {
                string sky=night?"Night":"Day";
                Draw(g,count==2?"pair"+sky:sky,tick/2%48,0,0,256,164);
                Shelf(g,books,tick,state.BindingFrame);
                if(front!="rust" && items.Contains("rust"))Draw(g,"rust",a,18,86,40,20);
                int total=0;
                foreach(string id in items)if(IsShelf(id,front))total++;
                int capacity=slots.Length-(year?2:relic?1:0);
                int fixedCount=Math.Min(3,capacity-1), rotating=total-fixedCount;
                int n=0,offset=total>capacity?(tick/64*(capacity-fixedCount))%rotating:0;
                foreach(string id in items) {
                    if(!IsShelf(id,front))continue;
                    int slot=n++;
                    // Leave room for the front companion's permanent collectibles.
                    if(total>capacity&&slot>=fixedCount)slot=fixedCount+(slot-fixedCount+rotating-offset)%rotating;
                    if(slot<capacity)Draw(g,"Icons",index[id],slots[slot].X,slots[slot].Y,16,16,10);
                }
            }
            if(count==1 && (skins[0]=="codex"||skins[0]=="dragon")){
                string phase=Pose(phases,0);
                if(state.Stretch)Draw(g,"stretch",state.FinishFrame,56,8,144,144);
                else Draw(g,phase,a,56,8,144,144);
            }else{
                Draw(g,"worktable",count,56,8,144,144,4);
                bool preview=state.Stretch;
                for(int i=0;i<count;i++)if(Pose(phases,i)!="idle")preview=false;
                for(int i=0;i<count;i++){
                    string phase=Pose(phases,i);
                    bool stretch=state.Stretch && (preview||phase=="end");
                    string id=IsGuestSkin(skins[i])?skins[i]:"codex";
                    Seat(g,id,Seats[count],i,stretch?"stretch":phase,stretch?state.FinishFrame:a);
                }
            }
            if(Partners.Is(front))Companion(g,tick,front,state,count);
            if(front!="java" && items.Contains("java"))Draw(g,"java",a,count==3?164:count==2?161:154,count==3?106:count==2?101:96,28,28);
            if(relic){
                int x=mini?177:year?196:225, y=mini?135:112;
                Token(g,front,false,x,y);
                if(year)Token(g,front,true,mini?160:225,y);
                if(state.Previewing&&(state.Rank==3||state.Rank==5))
                    Glint(g,state.Rank==3?x+13:mini?173:238,y+2,1+(tick/3)%2);
            }
        }
    }
    void Token(Graphics g,string id,bool year,int x,int y){
        Draw(g,year?"AwardYear":"AwardRelic",Partners.Row(id),x,y,16,16,Partners.Ids.Length);
    }
    static string AwardSheet(int level,int rank,bool trick){
        if(level==0)return "AwardSleep";
        if(level<3 || rank==0)return null;
        if(rank>=4)return trick?"AwardRareParty":"AwardRare";
        if(rank>=2)return trick?"AwardParty":"AwardWear";
        return trick?"AwardTrick":null;
    }
    void Companion(Graphics g,int tick,string id,GrowthFrame state,int seats){
        bool python=id=="python";
        int level=state.Partner==null?state.Stage:state.Level;
        // A three-second flourish once per 15 seconds. Preview time is independent.
        bool trick=state.Previewing?state.ShowTrick:tick%120>=96;
        string atlas=AwardSheet(level,state.Rank,trick);
        if(python&&level>0&&(atlas==null||state.Deliver||state.Arriving||state.Sleep)){
            state.Stage=level;
            Snake(g,tick,state,seats);
            return;
        }
        int x=seats<2?68:62,y=seats==3?100:seats==2?94:89;
        int rate=state.Frequency>=4||id=="idle"?1:state.Frequency>=2?2:3;
        int frame=state.Previewing?state.FinishFrame:trick&&level==3&&state.Rank>0?tick%24:tick/rate%24;
        if(python&&level>0){
            // Align dressed or performing snakes with the original book pile.
            int dx=seats>=2?(state.Lamp?-3:-6):0,dy=seats==3?11:seats==2?5:0;
            x=68+dx; y=86+dy;
            if(state.Lamp)Draw(g,"AwardLamp",0,64+dx,79+dy,20,44,1);
        }else Draw(g,"Ledge",0,x,y+24,37,18,1);
        if(atlas==null)Draw(g,"Partners",Partners.Tile(id,level,frame),x,y,36,34,24);
        else Draw(g,atlas,Partners.Row(id)*24+frame,x,y,36,34,24);
    }
    static bool IsGuestSkin(string id){
        return id=="dsh" || id=="gemini";
    }
    static string Pose(string[] phases,int i){
        string phase=phases!=null && i<phases.Length?phases[i]:null;
        switch(phase){
            case "busy":case "model":return "start";
            case "start":case "tool":case "wait":case "end":case "error":return phase;
            default:return "idle";
        }
    }
    // Each atlas shares an eye-line anchor, regardless of the tool and seat.
    // Crop at the midpoint so a gesture never draws on the next guest.
    void Seat(Graphics g,string id,Point[] row,int i,string phase,int frame) {
        Point at=row[i];
        int left=i==0?61:(row[i-1].X+at.X+1)/2;
        int right=i==row.Length-1?195:(row[i+1].X+at.X+1)/2;
        int start=Math.Max(left,at.X-36),stop=Math.Min(right,at.X+36);
        int y=Math.Max(Mini.Top,at.Y-68),height=at.Y+40-y;
        if(row.Length==3 && phase=="stretch")phase="compact";
        g.DrawImage(Load(id+"_"+phase),new Rectangle(start,y,stop-start,height),
            frame%8*72+start-at.X+36,frame/8*108+y-at.Y+68,stop-start,height,GraphicsUnit.Pixel);
    }
    static string SnakeSheet(int stage,bool sleeping,bool lamp) {
        if(stage==1)return sleeping?"snakeEggSleep":"snakeEgg";
        return (sleeping?"snakeSleep":stage>=3?"snakeRibbon":"snakeStack")+(lamp?"Lamp":"");
    }
    void Snake(Graphics g,int tick,GrowthFrame state,int count) {
        if(state.Stage==0 || (state.Sleep && !state.Pinned))return;
        int dx=count>=2?(state.Lamp?-3:-6):0,dy=count==3?11:count==2?5:0;
        int speed=state.Recent>=4?1:state.Recent>=2?2:3;
        int i=tick/speed%48;
        string sheet=SnakeSheet(state.Stage,state.Sleep,state.Lamp);
        if(state.Deliver){
            sheet=state.Lamp?"snakeGiveLamp":"snakeGive";
            i=state.FinishFrame;
        }else if(!state.Sleep){
            if(state.Stage==1)i=state.Hatching?state.ArrivalFrame:8+(tick/speed)%30;
            if(state.Arriving&&!state.Hatching){
                if(state.ArrivalFrame<4)sheet=SnakeSheet(state.Stage,true,state.Lamp);
                else Glint(g,89+dx,94+dy-state.ArrivalFrame/2,1+state.ArrivalFrame%2);
            }
        }
        Draw(g,sheet,i,63+dx,78+dy,48,52);
    }
    // The album uses the same atlas and the same binding as the native room.
    // The caller owns the thumbnail. Never paint into the live layered surface.
    internal Bitmap CurrentPortrait(string id,PartnerProgress p){
        if(!Partners.Is(id)||p.Best==0)return Portrait(id,1);
        return PartnerTile(id,p.Level,p.Rank,false);
    }
    internal Bitmap AwardPortrait(string id,int rank){
        if(!Partners.Is(id)||rank<1||rank>5)return Portrait(id,1);
        if(rank!=3&&rank!=5)return PartnerTile(id,3,rank,rank==1);
        var tile=new Bitmap(48,48,PixelFormat.Format32bppPArgb);
        using(var g=Graphics.FromImage(tile)){
            g.PixelOffsetMode=PixelOffsetMode.Half;
            g.InterpolationMode=InterpolationMode.NearestNeighbor;
            g.ScaleTransform(2,2);
            Token(g,id,rank==5,4,4);
        }
        return tile;
    }
    Bitmap PartnerTile(string id,int level,int rank,bool trick){
        var atlas=AwardSheet(level,rank,trick);
        if(atlas==null)return Portrait(id,level);
        var tile=new Bitmap(48,48,PixelFormat.Format32bppPArgb);
        using(var g=Graphics.FromImage(tile)){
            g.PixelOffsetMode=PixelOffsetMode.Half;
            g.InterpolationMode=InterpolationMode.NearestNeighbor;
            Draw(g,atlas,Partners.Row(id)*24+(trick?10:4),6,7,36,34,24);
        }
        return tile;
    }
    internal Bitmap Portrait(string id,int stage) {
        var tile=new Bitmap(48,48,PixelFormat.Format32bppPArgb);
        using(var g=Graphics.FromImage(tile)){
            g.PixelOffsetMode=PixelOffsetMode.Half;
            g.InterpolationMode=InterpolationMode.NearestNeighbor;
            if(id=="dragon" || id=="codex"){
                Draw(g,stage>=2?"stretch":"idle",stage>=2?11:3,-48,-46,144,144);
            }else if(IsGuestSkin(id)){
                Draw(g,id+(stage>=2?"_stretch":"_idle"),stage>=2?11:3,-12,-34,72,108);
            }else if(id=="books"){
                g.ScaleTransform(2,2);
                g.FillRectangle(Brushes.SaddleBrown,0,20,24,2);
                g.FillRectangle(Brushes.SandyBrown,1,20,22,1);
                if(stage>=2)Volume(g,1,2);
                int count=stage==0?0:stage==1?4:2;
                for(int j=0;j<count;j++){
                    int x=(stage>=2?12:2)+j*5;
                    int h=10+j%3*2;
                    g.FillRectangle(Brushes.MidnightBlue,x,20-h,5,h);
                    using(var b=new SolidBrush(ColorTranslator.FromHtml(colors[j])))
                        g.FillRectangle(b,x+1,21-h,4,h-1);
                    g.FillRectangle(Brushes.Wheat,x+2,23-h,2,1);
                    g.FillRectangle(Brushes.Wheat,x+2,17,2,1);
                }
                if(stage==0)Glint(g,12,11,3);
            }else if(Partners.Is(id)){
                Draw(g,"Partners",Partners.Tile(id,stage,4),6,7,36,34,24);
            }else if(index.ContainsKey(id)){
                g.ScaleTransform(2,2);
                Draw(g,"Icons",index[id],4,4,16,16,10);
            }
        }
        return tile;
    }
    bool IsShelf(string id,string front){return id!=front&&id!="rust"&&id!="java"&&id!="docs"&&index.ContainsKey(id);}
    // Used by the export action, and by the offline rendering test.
    public void Save(string path,bool mini,int zoom) {
        var src=mini?Mini:Full;
        using(var output=new Bitmap(src.Width*zoom,src.Height*zoom,PixelFormat.Format32bppPArgb)) {
            using(var g=Graphics.FromImage(output)){
                g.CompositingMode=CompositingMode.SourceCopy;
                g.PixelOffsetMode=PixelOffsetMode.Half;
                g.InterpolationMode=InterpolationMode.NearestNeighbor;
                g.DrawImage(Frame,new Rectangle(0,0,output.Width,output.Height),src,GraphicsUnit.Pixel);
            }
            output.Save(path,ImageFormat.Png);
        }
    }
    public void Dispose(){foreach(Bitmap b in textures.Values)b.Dispose();Frame.Dispose();}
}

// A persistent top-down 32-bit DIB. No window capture, color key, browser or per-frame GDI handles.
internal sealed class Surface : IDisposable {
    [StructLayout(LayoutKind.Sequential, Pack=1)]
    struct Blend { public byte op,flags,alpha,format; }
    [StructLayout(LayoutKind.Sequential)]
    struct Header {
        public uint size;
        public int width,height;
        public ushort planes,depth;
        public uint format,imageSize;
        public int xPels,yPels;
        public uint used,important;
    }
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc,ref Header info,uint usage,out IntPtr ptr,IntPtr file,uint offset);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("user32.dll",SetLastError=true)] static extern bool UpdateLayeredWindow(IntPtr window,IntPtr dc,ref Point pos,ref Size size,IntPtr source,ref Point from,uint key,ref Blend blend,uint flags);
    IntPtr dc,bitmap,old,pixels;
    Size size;
    void Create(Size target) {
        Dispose();
        var h=new Header{size=40,width=target.Width,height=-target.Height,planes=1,depth=32};
        dc=CreateCompatibleDC(IntPtr.Zero);
        bitmap=CreateDIBSection(dc,ref h,0,out pixels,IntPtr.Zero,0);
        if(dc==IntPtr.Zero||bitmap==IntPtr.Zero||pixels==IntPtr.Zero){Dispose();throw new InvalidOperationException(Ui.T("无法创建设备位图","Cannot create the display bitmap."));}
        old=SelectObject(dc,bitmap);
        size=target;
    }
    public unsafe bool Present(IntPtr window,Bitmap image,Rectangle source,int zoom,Point point,byte alpha){
        Size target=new Size(source.Width*zoom,source.Height*zoom);
        if(target!=size)Create(target);
        var data=image.LockBits(Scene.Full,ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
        try{
            for(int y=0;y<source.Height;y++){
                uint* src=(uint*)((byte*)data.Scan0.ToPointer()+(y+source.Top)*data.Stride)+source.Left;
                uint* dst=(uint*)pixels.ToPointer()+y*zoom*size.Width;
                for(int x=0;x<source.Width;x++) {
                    uint pixel=src[x];
                    for(int n=0;n<zoom;n++)dst[x*zoom+n]=pixel;
                }
                for(int n=1;n<zoom;n++)Buffer.MemoryCopy(dst,dst+size.Width*n,size.Width*4,size.Width*4);
            }
        }finally{image.UnlockBits(data);}
        var from=Point.Empty;
        var blend=new Blend{alpha=alpha,format=1};
        return UpdateLayeredWindow(window,IntPtr.Zero,ref point,ref size,dc,ref from,0,ref blend,2);
    }
    public void Dispose(){
        if(old!=IntPtr.Zero)SelectObject(dc,old);
        if(bitmap!=IntPtr.Zero)DeleteObject(bitmap);
        if(dc!=IntPtr.Zero)DeleteDC(dc);
        pixels=dc=bitmap=old=IntPtr.Zero;
        size=Size.Empty;
    }
}
