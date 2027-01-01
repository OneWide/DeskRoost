using System;
using System.Drawing;
using System.IO;
using System.Linq;

static class AwardTests {
    static void Check(bool ok,string why) { if(!ok)throw new Exception(why); }
    static bool Changed(Bitmap a,Bitmap b,Rectangle area) {
        for(int y=area.Top;y<area.Bottom;y++)for(int x=area.Left;x<area.Right;x++)
            if(a.GetPixel(x,y)!=b.GetPixel(x,y))return true;
        return false;
    }
    static Bitmap Room(Scene scene,string id,int rank,int level,int tick,int seats,bool mini){
        var f=GrowthFrame.Still(id=="python"?level:0,5);
        f.Partner=id; f.Level=level; f.Rank=rank; f.Frequency=5;
        scene.Paint(tick,false,mini,new[]{"dsh","codex","gemini"}.Take(seats).ToArray(),
            new[]{"idle","idle","idle"},new string[0],20,f);
        return (Bitmap)scene.Frame.Clone();
    }
    static void GraphicsTests(Scene scene) {
        var body=new Rectangle(62,92,43,49);
        using(var blank=new Bitmap(48,48))
        foreach(string id in Partners.Ids){
            for(int rank=1;rank<=5;rank++){
                Check(Partners.Reward(id,rank).Length>0,"missing reward "+id);
                using(var icon=scene.AwardPortrait(id,rank))
                    Check(Changed(icon,blank,new Rectangle(0,0,48,48)),"empty "+id+" "+rank);
            }
            foreach(bool mini in new[]{false,true})for(int seats=0;seats<=3;seats++){
                using(var regular=Room(scene,id,0,3,106,seats,mini))
                using(var trick=Room(scene,id,1,3,106,seats,mini))
                using(var sleep=Room(scene,id,5,0,106,seats,mini))
                using(var award=Room(scene,id,5,3,106,seats,mini)){
                    Check(Changed(regular,trick,body),"no special action "+id);
                    Check(Changed(regular,sleep,body),"no sleep "+id);
                    // A single seat is centered. Its left margin is free for a tossed apple.
                    var faces=seats==1?new Rectangle(104,43,48,45):new Rectangle(64,43,128,45);
                    if(seats>0)Check(!Changed(regular,award,faces),"face occluded "+id+" seats "+seats);
                    Check(award.GetPixel(0,0).A==0,"lost transparency");
                }
            }
            foreach(bool mini in new[]{false,true}){
                using(var baseForm=Room(scene,id,0,3,4,3,mini))
                using(var outfit=Room(scene,id,2,3,4,3,mini))
                using(var decor=Room(scene,id,3,3,4,3,mini))
                using(var rare=Room(scene,id,4,3,4,3,mini))
                using(var trophy=Room(scene,id,5,3,4,3,mini)){
                    var shelf=mini?new Rectangle(160,135,33,16):new Rectangle(196,112,45,16);
                    Check(Changed(baseForm,outfit,body),"outfit "+id);
                    Check(Changed(outfit,decor,shelf),"room decor "+id);
                    Check(Changed(decor,rare,body),"rare "+id);
                    Check(Changed(rare,trophy,shelf),"trophy "+id);
                }
            }
        }
    }
    static void Replay(Scene scene,string dir){
        var now=DateTime.Today.AddHours(12);
        var a=new Activity(dir,scene.Names.Keys);
        try{
            var m=new Moments();
            var rows=Enumerable.Range(1,393).Select(i=>new HistoryEntry{Agent="codex",
                Turn="1"+i.ToString("x31"),At=now.AddDays(i-393),Items=new[]{i<=365?"markdown":"rust"}});
            a.ImportArchive(rows,now);
            a.PinnedPartner="markdown";
            var original=m.Sample(a,now,0,true);
            Check(original.Rank==5&&original.Level==0&&!original.Previewing,"dormant on desk");
            Check(!m.Preview(a,"award:python:1",now,10)&&!m.Preview(a,"award:rust:2",now,10)&&
                !m.Preview(a,"stage:markdown:4",now,10),"locked preview");
            for(int rank=1;rank<=5;rank++){
                long start=rank*4000;
                Check(m.Preview(a,"award:markdown:"+rank,now,start),"preview starts");
                var playing=m.Sample(a,now,start+1250,true);
                Check(playing.Previewing&&playing.Level==3&&playing.Rank==rank&&
                    playing.ShowTrick==(rank==1)&&playing.FinishFrame==10,"reward preview "+rank);
                scene.Paint(0,false,false,"idle",new string[0],0,playing);
                var restored=m.Sample(a,now,start+3000,true);
                Check(!restored.Previewing&&restored.Rank==5&&restored.Level==0,"preview expiry");
            }
            Check(m.Preview(a,"stage:markdown:2",now,25000),"can replay past form");
            var early=m.Sample(a,now,25125,true);
            Check(early.Rank==0&&early.Level==2&&a.Progress("markdown",now).Level==0,"preview changed progress");
            m.Cancel();
            Check(m.Preview(a,"partner:rust",now,26000)&&m.Sample(a,now,26125,true).Partner=="rust"&&
                m.Sample(a,now,30000,true).Partner=="markdown","did not restore pin");
        }finally{a.Flush();}
    }
    static int Main(){
        var dir=Path.Combine(Path.GetTempPath(),"DeskRoost-awards-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try{
            using(var scene=new Scene()){GraphicsTests(scene);Replay(scene,dir);}
            Console.WriteLine("Awards: 21 designs, 5 rewards, full/mini, temporary previews and pin restoration passed.");
            return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
        finally{File.Delete(Path.Combine(dir,"activity.json"));Directory.Delete(dir);}
    }
}
