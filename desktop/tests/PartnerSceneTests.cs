using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

static class PartnerSceneTests {
    static void Check(bool success,string why){if(!success)throw new Exception(why);}
    static GrowthFrame Guest(string id,int level){
        var f=GrowthFrame.Still(id=="python"?level:0,5);
        f.Partner=id; f.Level=level; f.Frequency=5;
        return f;
    }
    static bool Different(Bitmap a,Bitmap b,Rectangle r){
        for(int x=r.Left;x<r.Right;x++)for(int y=r.Top;y<r.Bottom;y++)
            if(a.GetPixel(x,y)!=b.GetPixel(x,y))return true;
        return false;
    }
    static readonly string[] seats={"dsh","codex","gemini"};
    static readonly string[] rest={"idle","idle","idle"};
    static void Test(Scene s){
        string[] empty=new string[0];
        Check(Partners.Ids.Length==21,"catalogue count");
        foreach(string id in Partners.Ids){
            Check(id=="idle"||s.Names.ContainsKey(id),"unidentified file type "+id);
            using(var first=s.Portrait(id,1))using(var third=s.Portrait(id,2))using(var seventh=s.Portrait(id,3)){
                var area=new Rectangle(0,0,48,48);
                Check(Different(first,third,area)&&Different(third,seventh,area),"identical growth stages "+id);
            }
            foreach(bool mini in new[]{false,true})for(int n=0;n<=3;n++){
                var row=seats.Take(n).ToArray();
                s.Paint(6,true,mini,row,rest,empty,25,GrowthFrame.Still(0,0));
                using(var room=(Bitmap)s.Frame.Clone()){
                    var guest=Guest(id,3);
                    s.Paint(6,true,mini,row,rest,new[]{id},25,guest);
                    Check(Different(room,s.Frame,new Rectangle(62,92,40,48)),"desk companion missing "+id);
                    Check(!Different(room,s.Frame,new Rectangle(64,43,128,45)),"face occluded "+id);
                    Check(s.Frame.GetPixel(0,0).A==0,"opaque corner");
                    using(var withItem=(Bitmap)s.Frame.Clone()){
                        s.Paint(6,true,mini,row,rest,empty,25,guest);
                        Check(!Different(withItem,s.Frame,Scene.Full),"double placement "+id);
                    }
                }
            }
        }
    }
    static void Samples(Scene s){
        var folder=AppDomain.CurrentDomain.BaseDirectory;
        var items=new[]{"typescript","rust","java","latex","python","react","cpp","markdown"};
        s.Paint(3,false,false,seats,new[]{"idle","tool","busy"},items,28,Guest("typescript",3));
        s.Save(Path.Combine(folder,"Agents.png"),false,3);
        s.Paint(5,true,true,seats,rest,items,28,Guest("rust",3));
        s.Save(Path.Combine(folder,"PartnerMini.png"),true,3);
        s.Paint(5,true,false,new[]{"codex"},rest,new string[0],0,Guest("idle",3));
        s.Save(Path.Combine(folder,"Conversation.png"),false,3);
        // A contact sheet for the optional documentation build. Never load a user profile.
        using(var sheet=new Bitmap(8*256,12*164,PixelFormat.Format32bppPArgb))
        using(var g=Graphics.FromImage(sheet)){
            for(int i=0;i<96;i++){
                var phases=new[]{i<53||i>=87?"idle":i<63?"start":i<77?"tool":"end",
                    i<10?"tool":i<20?"wait":i<28?"tool":i<37?"end":i<84?"idle":"start",
                    i<32||i>=62?"idle":i<44?"start":i<51?"tool":"end"};
                var lead=Guest(items[i/24],i/24==1?0:3);
                lead.Rank=new[]{2,1,3,5}[i/24];
                // Show the performance in the last vignette, at the native frame rate.
                s.Paint(i+24,true,false,seats,phases,items,43,lead);
                g.DrawImageUnscaled(s.Frame,i%8*256,i/8*164);
            }
            sheet.Save(Path.Combine(folder,"Showcase.png"),ImageFormat.Png);
        }
    }
    static int Main(){
        try{
            using(var scene=new Scene()){Test(scene);Samples(scene);}
            Console.WriteLine("Partners: 21 designs, three milestones, all seat counts, full/mini and no duplicates passed.");
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
