using System;

// Visual state is deliberately transient. Opening the album, importing a week
// or starting the app never replays a backlog of past milestones.
internal struct GrowthFrame {
    // The existing snake timeline runs independently of the chosen desk guest.
    public string Partner;
    public int Level, Frequency, Rank;
    public bool Previewing, ShowTrick;
    public int Stage, Recent, FinishFrame, ArrivalFrame, BindingFrame;
    public bool Pinned, Lamp, Stretch, Deliver, Arriving, Hatching;
    public bool Sleep { get { return Recent == 0 && !Deliver; } }
    public static GrowthFrame Still(int stage, int recent) {
        return new GrowthFrame { Stage=stage, Recent=recent, FinishFrame=-1, ArrivalFrame=-1, BindingFrame=-1 };
    }
}

internal sealed class Moments {
    const int FrameMs=125;
    long lastEnd, finish=-1, arrival=-1, binding=-1;
    string preview, previewId;
    int previewStage, previewAward;
    bool stretch, deliver, hatch;
    static int Index(long now,long since,int count) {
        if(since<0 || now<since || now-since>=count*FrameMs)return -1;
        return (int)((now-since)/FrameMs);
    }
    public void Cancel() {
        finish=arrival=binding=-1;
        preview=previewId=null;
        previewStage=previewAward=0;
        stretch=deliver=false;
    }
    public void LiveChange(Activity a,int priorRecent,int priorBooks,DateTime now,long ms) {
        if(priorRecent==0 && a.RecentDays("python",now)>0){
            arrival=ms;
            hatch=a.ActiveDays("python")==1;
        }
        if(a.Books/15>priorBooks/15)binding=ms;
    }
    public bool Preview(Activity a,string name,DateTime now,long ms) {
        if(a.Phase(now)!="idle" || name==null)return false;
        var parts=name.Split(':');
        string id=parts.Length>1?parts[1]:null;
        int stage=0,award=0,value;
        bool unlocked=(name=="stretch" && a.CompanionDays>=3) || (name=="deliver" && a.PythonStage>=3);
        if(Partners.Is(id)){
            var p=a.Progress(id,now);
            if(parts.Length==2 && parts[0]=="partner")unlocked=p.Best>0;
            if(parts.Length==3 && Int32.TryParse(parts[2],out value) && value>0){
                if(parts[0]=="stage" && value<=p.Best){stage=value;unlocked=true;}
                if(parts[0]=="award" && value<=p.Rank){award=value;unlocked=true;}
            }
        }
        if(!unlocked)return false;
        Cancel();
        preview=name;
        previewId=name=="deliver"?"python":id;
        previewStage=stage;previewAward=award;
        stretch=name=="stretch";
        deliver=name=="deliver";
        finish=ms;
        return true;
    }
    public GrowthFrame Sample(Activity a,DateTime now,long ms,bool animate) {
        var frame=GrowthFrame.Still(a.Progress("python",now).Level,a.RecentDays("python",now));
        frame.Lamp=a.PythonByLamp;
        frame.Pinned=a.PinPython || a.PinnedPartner=="python";
        frame.Partner=a.Front(now);
        if(a.PinnedPartner=="python"&&frame.Recent==0)frame.Recent=1;
        var current=a.Progress(frame.Partner,now);
        frame.Level=current.Level;
        frame.Rank=current.Rank;
        frame.Frequency=frame.Partner=="idle"?0:a.RecentDays(frame.Partner,now);
        string phase=a.Phase(now);
        // A working seat must not suppress its neighbour's finish animation.
        string who=a.LastFinish(now);
        long end=who==null?0:a.EndOrder(now,who);
        bool fresh=end>lastEnd;
        if(fresh)lastEnd=end;
        if(!animate || (end==0 && (phase=="wait" || phase=="error"))){
            Cancel();
            return frame;
        }
        if(phase!="idle" && preview!=null)Cancel();
        if(fresh){
            finish=ms;
            stretch=a.CompanionDays>=3;
            deliver=a.CanBookmark(now,who);
        }else if(end>0 && end==lastEnd && finish>=0){
            // PostToolUse can arrive a little after Stop.
            deliver|=a.CanBookmark(now,who);
        }else if(preview==null){
            finish=-1;
        }
        frame.FinishFrame=Index(ms,finish,24);
        if(frame.FinishFrame>=0){
            frame.Stretch=stretch;
            frame.Deliver=deliver;
            if(preview!=null && previewId!=null){
                // The collection can replay earned forms even while their owner sleeps.
                var p=a.Progress(previewId,now);
                frame.Previewing=true;
                frame.Partner=previewId;
                frame.Level=previewStage>0?previewStage:previewAward>0||deliver?3:p.Level;
                frame.Rank=previewStage>0||deliver?0:previewAward>0?previewAward:p.Rank;
                frame.ShowTrick=previewAward==1 || (previewAward==0&&frame.Rank>0);
                frame.Frequency=4;
                if(previewId=="python"){frame.Recent=4;frame.Stage=frame.Level;}
            }
        }else if(preview!=null)Cancel();
        frame.ArrivalFrame=Index(ms,arrival,12);
        frame.Arriving=frame.ArrivalFrame>=0;
        frame.Hatching=frame.Arriving&&hatch;
        frame.BindingFrame=Index(ms,binding,16);
        return frame;
    }
}
