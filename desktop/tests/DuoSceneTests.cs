using System;
using System.Drawing;
using System.IO;

// Render the desktop's actual embedded atlases without opening a window
// or touching any assistant's local profile.
static class DuoSceneTests {
    static void Check(bool pass,string reason){
        if(!pass)throw new Exception(reason);
    }
    static int Changes(Bitmap before,Bitmap after,int x,int y,int w,int h){
        int count=0;
        for(int j=y;j<y+h;j++)for(int i=x;i<x+w;i++)
            if(before.GetPixel(i,j)!=after.GetPixel(i,j))count++;
        return count;
    }
    static void Render(Scene scene,string folder){
        var items=new[]{"python","java","rust","typescript","react","cpp","latex","markdown"};
        var state=GrowthFrame.Still(3,5);
        foreach(bool mini in new[]{false,true}){
            scene.Paint(12,false,mini,"idle",items,28,state,"idle");
            using(var rest=new Bitmap(scene.Frame)){
                Check(rest.GetPixel(0,0).A==0,"corners must stay transparent");
                Check(rest.GetPixel(99,76).A==255&&rest.GetPixel(156,76).A==255,"two guests");
                Check(rest.GetPixel(37,91).A==(mini?0:255),"mini backdrop");
                foreach(bool right in new[]{false,true}){
                    int x=right?128:56,other=right?56:128;
                    foreach(string phase in new[]{"start","busy","model","tool","wait","error","end","abort"}){
                        scene.Paint(12,false,mini,right?"idle":phase,items,28,state,right?phase:"idle");
                        Check(Changes(rest,scene.Frame,other,8,72,144)==0,"a signal moved the other guest");
                        int bubble=Changes(rest,scene.Frame,x,10,72,33);
                        Check(phase=="abort"?bubble==0:bubble>250,"bubble for "+phase);
                        if(phase=="tool"){
                            if(right)Check(Changes(rest,scene.Frame,143,76,35,22)>40,"picking up rice");
                            else Check(Changes(rest,scene.Frame,89,96,19,13)>40,"typing");
                        }
                    }
                    var stretch=state;
                    stretch.Stretch=true;stretch.FinishFrame=10;
                    scene.Paint(12,false,mini,right?"idle":"end",items,28,stretch,right?"end":"idle");
                    Check(Changes(rest,scene.Frame,other,8,72,144)==0,"stretch moved the other guest");
                }
            }
        }
        foreach(var id in new[]{"codex","dragon","dsh","gemini"})
        using(var portrait=scene.Portrait(id,1))
        using(var grown=scene.Portrait(id,2)){
            Check(portrait.GetPixel(24,30).A>0&&Changes(portrait,grown,0,0,48,48)>150,id+" portraits");
        }
        // Joining a second guest must never replace the user's book count,
        // aquarium resident, or language shelf. Match the original solo room.
        scene.Paint(12,true,false,"idle",items,28,state);
        using(var solo=new Bitmap(scene.Frame)){
            scene.Paint(12,true,false,"idle",items,28,state,"idle");
            Check(Changes(solo,scene.Frame,14,80,48,49)==0,"aquarium and language shelf");
            Check(Changes(solo,scene.Frame,196,62,46,67)==0,"books and language shelf");
        }
        scene.Paint(12,false,true,"idle",items,28,state,"idle");
        using(var furnished=new Bitmap(scene.Frame)){
            scene.Paint(12,false,true,"idle",new string[0],0,GrowthFrame.Still(0,0),"idle");
            Check(Changes(furnished,scene.Frame,67,98,30,25)>120,"shared snake");
            Check(Changes(furnished,scene.Frame,163,104,24,24)>120,"shared coffee");
            Check(Changes(furnished,scene.Frame,96,56,64,33)==0,"props should never mask either face");
        }
        for(int i=0;i<24;i++){
            var preview=state;
            preview.FinishFrame=i;
            preview.Stretch=preview.Deliver=true;
            preview.Lamp=(i%2)==0;
            scene.Paint(i,true,false,"idle",items,28,preview,"idle");
        }
        CheckSeats(scene,items,state);
        CheckAntigravity(scene);
        CheckThinking(scene,items,state);
        scene.Paint(1,false,false,"tool",items,28,state,"busy");
        scene.Save(Path.Combine(folder,"Duo.png"),false,3);
        scene.Paint(28,false,true,"idle",items,28,state,"idle");
        scene.Save(Path.Combine(folder,"DuoMini.png"),true,3);
        scene.Paint(2,false,false,new[]{"dsh"},new[]{"idle"},items,28,state);
        scene.Save(Path.Combine(folder,"SoloDsh.png"),false,3);
        scene.Paint(13,true,false,new[]{"codex","dsh","gemini"},new[]{"tool","idle","busy"},items,28,state);
        scene.Save(Path.Combine(folder,"Trio.png"),false,3);
        scene.Paint(10,false,false,new string[0],new string[0],items,28,state);
        scene.Save(Path.Combine(folder,"EmptyDesk.png"),false,3);
        scene.Paint(9,true,false,new[]{"gemini"},new[]{"tool"},items,28,state);
        scene.Save(Path.Combine(folder,"Antigravity.png"),false,3);
        scene.Paint(3,false,false,new[]{"dsh","codex","gemini"},new[]{"idle","tool","busy"},items,28,state);
        scene.Save(Path.Combine(folder,"Agents.png"),false,3);
    }
    static void CheckSeats(Scene s,string[] items,GrowthFrame state){
        var available=new[]{"codex","dsh","gemini"};
        var idle=new[]{"idle","idle","idle"};
        var active=new[]{"tool","wait","busy"};
        var stretch=state;stretch.Stretch=true;stretch.FinishFrame=11;
        foreach(bool mini in new[]{true,false}){
            s.Paint(8,false,mini,new string[0],new string[0],items,28,state);
            Check(s.Frame.GetPixel(128,119).A==255,"empty study still has a table");
            if(mini)Check(s.Frame.GetPixel(128,65).A==0,"no ghost guests");
            foreach(var first in available){
                s.Paint(8,false,mini,new[]{first},idle,items,28,state);
                Check(s.Frame.GetPixel(128,85).A==255,"single guest centered");
                foreach(var second in available)if(first!=second){
                    var two=new[]{first,second};
                    s.Paint(8,false,mini,two,idle,items,28,state);
                    using(var before=new Bitmap(s.Frame)){
                        s.Paint(8,false,mini,new[]{second,first},idle,items,28,state);
                        Check(Changes(before,s.Frame,80,58,35,40)>300,"left seat swap");
                        Check(Changes(before,s.Frame,140,58,35,40)>300,"right seat swap");
                    }
                    foreach(var third in available)if(third!=first && third!=second){
                        var guests=new[]{first,second,third};
                        s.Paint(8,false,mini,guests,idle,items,28,stretch);
                        s.Paint(8,false,mini,guests,idle,items,28,state);
                        using(var before=new Bitmap(s.Frame)){
                            s.Paint(8,false,mini,guests,active,items,28,state);
                            foreach(int x in new[]{85,128,171})
                                Check(Changes(before,s.Frame,x-15,12,31,32)>250,"three independent bubbles");
                        }
                    }
                }
            }
        }
        // At the same beat, the busy guest has lifted the chopsticks while
        // the resting guest is still scooping. Her rice bowl stays in place.
        var whale=new[]{"dsh"};
        s.Paint(4,false,true,whale,idle,items,28,state);
        using(var before=new Bitmap(s.Frame)){
            s.Paint(4,false,true,whale,active,items,28,state);
            Check(Changes(before,s.Frame,126,90,20,18)>50,"different eating cadence");
            Check(Changes(before,s.Frame,119,112,18,9)==0,"bowl remains on the desk");
        }
        s.Paint(12,false,true,whale,idle,items,28,state);
        using(var bite=new Bitmap(s.Frame)){
            s.Paint(14,false,true,whale,idle,items,28,state);
            Check(Changes(bite,s.Frame,115,92,26,7)>25,"cheek and mouth movement");
        }
    }
    // The user can have two other conversations open while the third
    // guest thinks. Check the right-hand seat at native pixel resolution.
    static void CheckThinking(Scene s,string[] items,GrowthFrame state){
        var skins=new[]{"dsh","codex","gemini"};
        foreach(bool mini in new[]{false,true}){
            var phases=new[]{"idle","idle","busy"};
            s.Paint(3,false,mini,skins,phases,items,28,state);
            using(var thinking=new Bitmap(s.Frame)){
                foreach(string phase in new[]{"start","model","idle","tool","wait"}){
                    phases[2]=phase;
                    s.Paint(3,false,mini,skins,phases,items,28,state);
                    int bubble=Changes(thinking,s.Frame,151,13,41,29);
                    if(phase=="start"||phase=="model"){
                        Check(bubble==0,"same persistent thought signal for "+phase);
                    }else{
                        Check(bubble>400,"distinct Gemini bubble for "+phase);
                        Check(Changes(thinking,s.Frame,151,89,41,22)>120,"distinct gesture for "+phase);
                    }
                    Check(Changes(thinking,s.Frame,56,8,94,144)==0,"unrelated guests kept their poses");
                }
                phases[2]="busy";
                s.Paint(7,false,mini,skins,phases,items,28,state);
                Check(Changes(thinking,s.Frame,151,13,41,29)>90,"dots animate during thinking");
            }
        }
        // Read the transparent crop directly: the bubble must never blink
        // out, even for a single frame at the end of an animation cycle.
        for(int i=0;i<48;i++){
            s.Paint(i,true,true,skins,new[]{"idle","idle","busy"},items,28,state);
            int filled=0;
            for(int x=151;x<192;x++)for(int y=13;y<42;y++)
                if(s.Frame.GetPixel(x,y).A==255)filled++;
            Check(filled>520,"visible while thinking on frame "+i);
        }
    }
    static void CheckAntigravity(Scene s){
        var skin=new[]{"gemini"};
        var state=GrowthFrame.Still(0,0);
        var empty=new string[0];
        foreach(string phase in new[]{"idle","busy","tool","wait","error","end"}){
            s.Paint(4,false,true,skin,new[]{phase},empty,0,state);
            using(var first=new Bitmap(s.Frame)){
                s.Paint(12,false,true,skin,new[]{phase},empty,0,state);
                // Sample the orb itself. The collar just above it moves
                // when the guest breathes, even with the device on hold.
                int orbit=Changes(first,s.Frame,123,107,11,7);
                if(phase=="wait"||phase=="error")Check(orbit==0,"paused orbit for "+phase);
                else Check(orbit>25,"floating planet for "+phase);
                if(phase=="tool")Check(Changes(first,s.Frame,140,100,9,16)>40,"fingers guide the orbit");
            }
        }
        s.Paint(30,true,true,skin,new[]{"idle"},empty,0,state);
        using(var before=new Bitmap(s.Frame)){
            s.Paint(31,true,true,skin,new[]{"idle"},empty,0,state);
            Check(Changes(before,s.Frame,116,84,25,11)>45,"blinking");
        }
        // All three seat limits are hard clipping boundaries. A gesture
        // must never spill into either neighbor's part of the desk.
        for(int i=0;i<3;i++){
            var guests=new[]{"codex","dsh","gemini"};
            guests[2]=guests[i];
            guests[i]="gemini";
            var phases=new[]{"idle","idle","idle"};
            s.Paint(9,true,false,guests,phases,empty,0,state);
            using(var before=new Bitmap(s.Frame)){
                phases[i]="tool";
                s.Paint(9,true,false,guests,phases,empty,0,state);
                int left=new[]{61,107,150}[i],right=new[]{107,150,195}[i];
                Check(Changes(before,s.Frame,0,0,left,164)==0,"left of Gemini");
                Check(Changes(before,s.Frame,right,0,256-right,164)==0,"right of Gemini");
            }
        }
    }
    [STAThread]
    static int Main(){
        try{
            using(var scene=new Scene())Render(scene,AppDomain.CurrentDomain.BaseDirectory);
            Console.WriteLine("Seating: all 0-3 guest orders, independent actions, bite cycle, orbit, props, mini mode and stretch passed.");
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
