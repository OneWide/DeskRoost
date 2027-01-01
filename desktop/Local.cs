using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

internal sealed class Signals : IDisposable {
    readonly ConcurrentQueue<string> queue=new ConcurrentQueue<string>();
    readonly CancellationTokenSource stop=new CancellationTokenSource();
    readonly Thread[] listeners = new Thread[3];
    public volatile bool Fault;
    public Signals(){
        for(int i=0;i<listeners.Length;i++){
            listeners[i]=new Thread(Listen){IsBackground=true,Name="Codex activity"};
            listeners[i].Start();
        }
    }
    public bool Take(out string line){return queue.TryDequeue(out line);}
    static PipeSecurity LocalOnly() {
        var acl=new PipeSecurity();
        acl.SetAccessRuleProtection(true,false);
        acl.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid,null),
            PipeAccessRights.FullControl,AccessControlType.Deny));
        using(var user=WindowsIdentity.GetCurrent())
            acl.AddAccessRule(new PipeAccessRule(user.User,PipeAccessRights.FullControl,AccessControlType.Allow));
        return acl;
    }
    void Listen(){
        var bytes=new byte[2050];
        var utf8=new UTF8Encoding(false,true);
        while(!stop.IsCancellationRequested){
            try{
                using(var pipe=new NamedPipeServerStream(DesktopIdentity.PipeName,PipeDirection.In,3,
                    PipeTransmissionMode.Byte, PipeOptions.Asynchronous,4096,4096,LocalOnly())){
                    Fault=false;
                    // Wait for cancellation to complete before releasing the pipe.
                    // Closing the wait handle of a pending overlapped operation races IO completion.
                    pipe.WaitForConnectionAsync(stop.Token).GetAwaiter().GetResult();
                    using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(stop.Token)){
                        timeout.CancelAfter(750);
                        int total=0;
                        while(total<bytes.Length){
                            int n=pipe.ReadAsync(bytes,total,bytes.Length-total,timeout.Token).GetAwaiter().GetResult();
                            if(n==0)break;
                            total+=n;
                            int end=Array.IndexOf(bytes,(byte)10,0,total);
                            if(end<0)continue;
                            if(end>0&&end==total-1&&queue.Count<256)queue.Enqueue(utf8.GetString(bytes,0,end).TrimEnd('\r'));
                            break;
                        }
                    }
                }
            }catch(OperationCanceledException){}catch(DecoderFallbackException){}
            catch(IOException){Fault=true;if(stop.Token.WaitHandle.WaitOne(80))return;}
            catch(Exception){Fault=true;if(stop.Token.WaitHandle.WaitOne(1600))return;}
        }
    }
    public void Dispose() {
        stop.Cancel();
        bool exited=true;
        foreach(var t in listeners)exited &= t.Join(800);
        if(exited)stop.Dispose();
    }
}

internal sealed class Preferences {
    public int X {get;set;}
    public int Y {get;set;}
    public int Zoom {get;set;}
    public int Sky {get;set;}
    public int Opacity {get;set;}
    public bool Located {get;set;}
    public bool Mini {get;set;}
    public bool Pinned {get;set;}
    public bool Through {get;set;}
    public bool Collect {get;set;}
    public bool FollowTasks {get;set;}
    public bool Dsh {get;set;}
    public bool Antigravity {get;set;}
    public bool Community {get;set;}
    public string Language {get;set;}
    public int Seats {get;set;}
    public Dictionary<string,SeatPreference> Cast {get;set;}
    public Preferences(){Zoom=2;Pinned=true;Opacity=100;Seats=3;Language=Ui.Auto;Cast=new Dictionary<string,SeatPreference>();}
    public static Preferences Load(string directory){
        try{
            var file=Path.Combine(directory,"settings.json");
            if(File.Exists(file)&&new FileInfo(file).Length<32768){
                var p=new JavaScriptSerializer().Deserialize<Preferences>(File.ReadAllText(file));
                p.Language=Ui.Normalize(p.Language);
                if(p.Cast==null||p.Cast.Count>64)p.Cast=new Dictionary<string,SeatPreference>();
                // Let the source's own default replace an unavailable appearance.
                foreach(var seat in p.Cast.Values)if(seat!=null)seat.Skin=Roster.Skin(seat.Skin,null);
                if(p.Seats<1||p.Seats>3)p.Seats=3;
                if(p.Zoom>=1&&p.Zoom<=4&&p.Sky>=0&&p.Sky<=2&&p.Opacity>=40&&p.Opacity<=100)return p;
            }
        }catch(Exception){}
        return new Preferences();
    }
    public bool Save(string directory){
        try{
            Directory.CreateDirectory(directory);
            string path=Path.Combine(directory,"settings.json");
            File.WriteAllText(path+".tmp",new JavaScriptSerializer().Serialize(this),new UTF8Encoding(false));
            if(File.Exists(path))File.Replace(path+".tmp",path,null);
            else File.Move(path+".tmp",path);
            return true;
        }catch(Exception){return false;}
    }
}
