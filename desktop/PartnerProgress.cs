using System;
using System.Collections.Generic;

// A projection of the v3 local date sets. No timer, absence counter or
// editable level needs to be persisted, so an older import can repair a gap.
internal struct PartnerProgress {
    internal static readonly int[] Milestones = {14,30,60,100,365};
    // Indexed by current level. A partially recovered partner cannot go up
    // a level just because the user starts working on other things again.
    static readonly int[] DecayAt = {0,28,21,14};
    internal readonly int Days, Best, Level, Away, Rank, Next, NextAway;
    internal int RecoverDays { get { return Best-Level; } }

    PartnerProgress(int days,int best,int level,int away,bool lamp) {
        Days=days;
        Best=best;
        Level=level;
        Away=away;
        int rank=0;
        while (rank<Milestones.Length && days>=Milestones[rank]) rank++;
        Rank=rank;
        Next=rank==Milestones.Length ? 0 : Milestones[rank];
        NextAway=lamp ? 0 : DecayAt[level];
    }

    internal static int Highest(int days,bool legacyPython=false) {
        return days>=7 ? 3 : days>=3 || legacyPython ? 2 : days>=1 ? 1 : 0;
    }

    static int CountBefore(List<int> dates,int limit) {
        int index=dates.BinarySearch(limit);
        return index<0 ? ~index : index;
    }

    // timeline contains one entry per local date with a partner write, from
    // any agent. Submissions, settings edits and time offline never age it.
    internal static PartnerProgress Replay(List<int> own,int lifetime,int[] timeline,
            int today,int legacyBefore,bool legacyPython,bool lamp) {
        int observed=CountBefore(own,today+1);
        int undated=Math.Max(0,lifetime-own.Count);
        int days=undated+observed;
        int best=Highest(days,legacyPython && days>0);
        if (lamp) {
            best=Math.Max(1,best);
            return new PartnerProgress(days,best,best,0,true);
        }
        if (best==0) return new PartnerProgress(0,0,0,0,false);

        // A v2 profile can have an old aggregate without the corresponding
        // dates. Keep its unlocked stages and do not assume that the user was
        // absent on the missing dates. Full, dated histories replay exactly.
        int start=undated>0 ? legacyBefore : 0;
        int cursor=Math.Min(observed,CountBefore(own,start));
        int level=undated+cursor>0 ? Highest(undated+cursor,legacyPython) : 0;
        int away=0;
        foreach (int date in timeline) {
            if (date<start) continue;
            if (cursor<observed && date==own[cursor]) {
                // One day restores at most one stage, even when multiple
                // tools wrote this type or a different type on the same day.
                cursor++;
                int earned=Highest(undated+cursor,legacyPython);
                level=undated+cursor==1 ? earned : Math.Min(earned,level+1);
                away=0;
            } else if (undated+cursor>0) {
                away++;
                if (level>0 && away==DecayAt[level]) level--;
            }
        }
        return new PartnerProgress(days,best,level,away,false);
    }
}
