using System;
using System.Collections.Generic;
using System.Linq;

// Each input source keeps its own history when its appearance changes.
internal sealed class SeatPreference {
    public string Skin {get;set;}
    public string Mode {get;set;}
}
internal static class Roster {
    internal static readonly string[] Skins={"codex","dsh","gemini"};
    internal static int Limit(int limit){return Math.Max(1,Math.Min(3,limit));}
    internal static string Skin(string skin,string fallback){
        return Array.IndexOf(Skins,skin)>=0?skin:fallback;
    }
    internal static string DefaultSkin(string source){
        return source=="antigravity"?"gemini":Skin(source,"codex");
    }
    internal static string Mode(string mode){return mode=="hide"||mode=="pin"?mode:"auto";}
    internal static CastChoice[] Seats(CastChoice[] choices,int limit){
        // Pins and live tasks affect admission. Only actual recent usage
        // decides which of three seated guests gets the middle chair.
        var chosen=new HashSet<string>(choices
            .Where(c=>c.Mode=="pin" || (c.Mode!="hide" && c.Connected && (c.Active||c.Count>0)))
            .OrderByDescending(c=>c.Mode=="pin")
            .ThenByDescending(c=>c.Active)
            .ThenByDescending(c=>c.Count)
            .ThenByDescending(c=>c.Last)
            .Take(Limit(limit)).Select(c=>c.Id),StringComparer.Ordinal);
        var row=choices.Where(c=>chosen.Remove(c.Id)).ToList();
        if(row.Count==3){
            var mostUsed=row.OrderByDescending(c=>c.Count).ThenByDescending(c=>c.Last).First();
            if(mostUsed.Count>0){
                // Preserve catalogue order for the other two guests. A change
                // in second place alone should never exchange their seats.
                row.Remove(mostUsed);
                row.Insert(1,mostUsed);
            }
        }
        return row.ToArray();
    }
    static CastChoice Choice(string id,string name,string skin,bool connected,Activity activity,Preferences pref,DateTime now){
        long last;
        int count=activity.RecentTurns(id,now,out last);
        string phase=activity.Phase(now,id);
        SeatPreference config;
        if(pref.Cast.TryGetValue(id,out config)&&config!=null)skin=Skin(config.Skin,skin);
        return new CastChoice{Id=id,Name=name,Skin=skin,Mode=Mode(config==null?null:config.Mode),
            Count=count,Last=last,Connected=connected,
            Active=phase=="busy"||phase=="wait"||phase=="start"||phase=="model"||phase=="tool"};
    }
    internal static CastChoice[] Choices(Activity activity,Preferences pref,CommunityAgent[] community,DateTime now){
        var choices=new List<CastChoice>();
        // Codex hooks work independently of the optional task log watcher.
        choices.Add(Choice("codex","Codex","codex",true,activity,pref,now));
        choices.Add(Choice("dsh","dsh","dsh",pref.Dsh,activity,pref,now));
        choices.Add(Choice("antigravity","Antigravity","gemini",pref.Antigravity,activity,pref,now));
        foreach(var agent in community.OrderBy(a=>a.Id,StringComparer.Ordinal))
            choices.Add(Choice(agent.Id,agent.Name,Skin(agent.Skin,DefaultSkin(agent.Id)),pref.Community,activity,pref,now));
        return choices.ToArray();
    }
    internal static void Apply(Preferences pref,CastChoice[] choices,int limit){
        pref.Seats=Limit(limit);
        foreach(var choice in choices){
            if(pref.Cast.Count>=64 && !pref.Cast.ContainsKey(choice.Id))continue;
            pref.Cast[choice.Id]=new SeatPreference{Mode=Mode(choice.Mode),Skin=Skin(choice.Skin,DefaultSkin(choice.Id))};
        }
    }
}
