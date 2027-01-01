using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

// Call on the window thread. Only immutable snapshots cross to the disk worker.
public sealed class Activity {
    sealed class Turn {
        public readonly HashSet<string> Seen = new HashSet<string>(StringComparer.Ordinal);
        public string Phase, Family = "unknown", Evidence = "unknown";
        public DateTime At;
        public long Order;
        public bool Submitted, AddedBook, Closed, HookSeen, HostGone, Detached, Muted, Counted;
        public string Agent="codex";
        public string Session;
        public DateTime Started;
        public bool Open { get { return Session!=null && !Closed; } }
        public bool Finished { get { return Phase == "end" || Phase == "abort" || (Phase == "error" && !Open); } }
    }
    sealed class Usage {
        public int count,minute;
    }
    sealed class OldMark {
        public Day Day;
        public int Index;
    }
    sealed class Day {
        public int date = -1, turns;
        public List<string> items;
        public List<string> marks;
        public Dictionary<string,int> minutes = new Dictionary<string,int>();
        public Dictionary<string,Usage> visits = new Dictionary<string,Usage>();
        public Dictionary<string,int> writes = new Dictionary<string,int>();
        // A v2 save has anonymous marks but no per-type counts. Only marks in
        // this prefix are still eligible for a one-time ranking repair.
        public int unranked;
        public List<string> estimates = new List<string>();
        public bool unlinkedBook, companion;
    }
    sealed class Store {
        public int version, books = -1, companionDays = -1;
        public bool legacyPython, pythonByLamp, pinPython;
        public string pinned, leader;
        public Dictionary<string,int> activeDays;
        // Per type, a sorted set of credited local dates. No turn IDs,
        // filenames or agent-specific daily history are kept past one week.
        public Dictionary<string,List<int>> dates;
        public int legacyBefore;
        public List<Day> days;
        public static Store Empty() {
            return new Store {
                version = 3, books = 0, companionDays = 0,
                dates = new Dictionary<string,List<int>>(),
                activeDays = new Dictionary<string,int>(), days = new List<Day>()
            };
        }
    }
    readonly string file, originalBackup, growthBackup;
    string migrate;
    bool blocked;
    const string Companion = "@day";
    int selectedDate = -1;
    // Enough for every supported category on every day since the 2000
    // import floor, in addition to seven full days of anonymous marks.
    const int MaxMarksPerDay = 8192, MaxStoreBytes = 8 * 1024 * 1024;
    static readonly Regex MarkId = new Regex(@"\A[A-Za-z0-9+/]{16}\z");
    readonly HashSet<string> marks = new HashSet<string>(StringComparer.Ordinal);
    readonly Dictionary<string,OldMark> unranked = new Dictionary<string,OldMark>(StringComparer.Ordinal);
    readonly HashSet<string> known;
    readonly Dictionary<string, Turn> turns = new Dictionary<string, Turn>(StringComparer.Ordinal);
    Store stats = Store.Empty();
    long order;
    public int Books { get { return stats.books; } }
    public int CompanionDays { get { return stats.companionDays; } }
    public int ActiveDays(string id) {
        int n;
        return id != null && stats.activeDays.TryGetValue(id, out n) ? n : 0;
    }
    public int RecentDays(string id, DateTime now) {
        int today = DayNumber(now);
        return stats.days.Count(d => d.date <= today && today - d.date < 7 && d.items.Contains(id));
    }
    internal int PartnerStage(string id) {
        if (id == "python") return PythonStage;
        if (!Partners.Is(id)) return 0;
        int days = id=="idle" ? Math.Max(1,CompanionDays) : ActiveDays(id);
        return PartnerProgress.Highest(days);
    }
    // This cache lives on the UI thread. Rebuild once after a batch of new
    // dates (including backfills), not on each animation tick or journal row.
    readonly Dictionary<string,PartnerProgress> progressById =
        new Dictionary<string,PartnerProgress>(StringComparer.Ordinal);
    int progressDate = -1;
    internal PartnerProgress Progress(string id,DateTime now) {
        if (!Partners.Is(id)) return default(PartnerProgress);
        int today=DayNumber(now);
        if (progressDate!=today) {
            var union=new SortedSet<int>();
            foreach (var pair in stats.dates) {
                if (pair.Key=="idle" || !Partners.Is(pair.Key)) continue;
                foreach (int date in pair.Value) {
                    if (date>today) break;
                    union.Add(date);
                }
            }
            var timeline=union.ToArray();
            var empty=new List<int>();
            int boundary=stats.legacyBefore<0 ? LegacyBoundary(today) : stats.legacyBefore;
            foreach (string key in Partners.Ids) {
                bool lamp=key=="idle";
                List<int> dates;
                if (!stats.dates.TryGetValue(lamp ? Companion : key,out dates)) dates=empty;
                progressById[key]=PartnerProgress.Replay(dates,lamp ? CompanionDays : ActiveDays(key),
                    timeline,today,boundary,key=="python" && LegacyPython,lamp);
            }
            progressDate=today;
        }
        return progressById[id];
    }
    internal string PinnedPartner {
        get { return stats.pinned; }
        set {
            if (String.IsNullOrEmpty(value)) value = null;
            if (value == stats.pinned || (value != null && PartnerStage(value) == 0)) return;
            stats.pinned = value;
            Save();
        }
    }
    int Writes(string id, int today, out long last) {
        last = -1;
        int count = 0;
        foreach (var d in stats.days) {
            if (d.date > today || today - d.date >= 7 || !d.items.Contains(id)) continue;
            int n, minute;
            // An active day in a legacy save proves at least one write.
            count += d.writes.TryGetValue(id,out n) ? n : 1;
            d.minutes.TryGetValue(id,out minute);
            last = Math.Max(last, (long)d.date*1440+minute);
        }
        return count;
    }
    internal int WriteTurns(string id, DateTime now) {
        long last;
        return Writes(id,DayNumber(now),out last);
    }
    void SelectFront(int today) {
        string best = null;
        int highest = 0;
        long recent = -1;
        foreach (string id in Partners.Ids) {
            if (id == "idle") continue;
            long last;
            int n = Writes(id,today,out last);
            if (n==0 || n<highest) continue;
            if (n==highest && (best==stats.leader || (id!=stats.leader && last<=recent))) continue;
            best = id;
            highest = n;
            recent = last;
        }
        stats.leader = best;
        selectedDate = today;
    }
    internal string Front(DateTime now) {
        int today = DayNumber(now);
        if (today != selectedDate) SelectFront(today);
        return stats.pinned ?? stats.leader ?? (PinPython && PythonStage>0 ? "python" : "idle");
    }
    public bool LegacyPython { get { return stats.legacyPython; } }
    public int PythonStage {
        get { return PartnerProgress.Highest(ActiveDays("python"),LegacyPython); }
    }
    public bool PythonByLamp {
        get { return stats.pythonByLamp; }
        set {
            if (value == stats.pythonByLamp || (value && ActiveDays("python") < 3)) return;
            stats.pythonByLamp = value;
            Save();
        }
    }
    public bool PinPython {
        get { return stats.pinPython; }
        set {
            if (value == stats.pinPython || (value && PythonStage == 0)) return;
            stats.pinPython = value;
            Save();
        }
    }
    public bool CanBookmark(DateTime now,string agent=null) {
        Turn t = Current(now,agent);
        return t != null && t.Phase == "end" && t.AddedBook && Progress("python",now).Level >= 3;
    }
    public long EndOrder(DateTime now,string agent=null) {
        Turn t = Current(now,agent);
        return t != null && t.Phase == "end" ? t.Order : 0;
    }
    internal string LastFinish(DateTime now){
        Turn last=null;
        foreach(var t in turns.Values)if(t.Phase=="end" && Priority(t,now)>0 &&
            (last==null||last.Order<t.Order) && Current(now,t.Agent)==t)last=t;
        return last==null?null:last.Agent;
    }
    // In-memory diagnostics only. A hook is a point in time, not proof that
    // any tokens are currently being generated or displayed.
    public DateTime LastSeen { get; private set; }
    public string LastSignal { get; private set; }
    public DateTime LastTaskAt { get; private set; }
    public string LastTaskSignal { get; private set; }
    public string LastTaskAgent { get; private set; }

    public Activity(string directory, IEnumerable<string> knownItems) {
        file = Path.Combine(directory, "activity.json");
        originalBackup = Path.Combine(directory, "activity.before-v0.5.json");
        growthBackup = Path.Combine(directory, "activity.before-v0.9.json");
        known = new HashSet<string>(knownItems, StringComparer.Ordinal);
        try {
            if (!File.Exists(file)) return;
            // A rejected or newer save must survive subsequent hook events.
            blocked = saveFailed = true;
            if (new FileInfo(file).Length > MaxStoreBytes) return;
            var saved = Json().Deserialize<Store>(File.ReadAllText(file));
            if (saved == null || saved.version < 1 || saved.version > 3 ||
                saved.books < 0 || saved.days == null || saved.days.Count > 7) return;
            var dates = new HashSet<int>();
            foreach (Day d in saved.days) {
                if (d == null || d.turns < 0 || d.items == null || d.date < 0 ||
                    d.date > DayNumber(DateTime.MaxValue) || !dates.Add(d.date)) return;
                d.items = d.items.Where(known.Contains).Distinct().ToList();
                // The original aggregate knew which days collected books, but
                // had no way to associate those books with individual turns.
                if (d.marks == null) {
                    d.unlinkedBook = saved.books > 0 && d.items.Contains("docs");
                    d.marks = new List<string>();
                }
                if (d.marks.Count > MaxMarksPerDay || d.marks.Any(s => s == null || !MarkId.IsMatch(s))) return;
                if (saved.version<3) {
                    if (d.items.Count>0) d.companion=true;
                    d.unranked = d.marks.Count;
                    d.writes = d.items.ToDictionary(id=>id,id=>1);
                    d.estimates = new List<string>(d.items);
                } else {
                    if (d.unranked<0 || d.unranked>d.marks.Count || d.writes==null || d.estimates==null ||
                        d.writes.Any(kv=>kv.Value<1 || kv.Value>MaxMarksPerDay)) return;
                    d.writes=d.writes.Where(kv=>d.items.Contains(kv.Key)).ToDictionary(kv=>kv.Key,kv=>kv.Value);
                    d.estimates=d.estimates.Where(id=>d.items.Contains(id)).Distinct().ToList();
                }
                if(d.visits==null)d.visits=new Dictionary<string,Usage>();
                if(d.visits.Count>64 || d.visits.Any(kv=>!AgentId.IsMatch(kv.Key) || kv.Value==null ||
                    kv.Value.count<0 || kv.Value.count>MaxMarksPerDay || kv.Value.minute<0 || kv.Value.minute>=1440))return;
                d.minutes = (d.minutes ?? new Dictionary<string,int>())
                    .Where(kv => d.items.Contains(kv.Key) && kv.Value >= 0 && kv.Value < 1440)
                    .ToDictionary(kv => kv.Key, kv => kv.Value);
            }
            if (saved.version == 1) {
                // Migrate before expiring even a single day. In 0.4 a day
                // imported from completed file changes could have zero turns.
                saved.version = 2;
                saved.companionDays = 0;
                saved.activeDays = new Dictionary<string,int>();
                foreach (Day d in saved.days) {
                    d.companion = d.turns > 0 || d.items.Count > 0;
                    if (d.companion) saved.companionDays++;
                    foreach (string id in d.items) AddTypeDay(saved, id);
                }
                saved.legacyPython = saved.activeDays.ContainsKey("python");
                saved.pythonByLamp = saved.pinPython = false;
                migrate = originalBackup;
            } else {
                if (saved.companionDays < saved.days.Count(d => d.companion) ||
                    saved.activeDays == null || saved.activeDays.Any(kv => kv.Value < 0 || kv.Value > saved.companionDays)) return;
                saved.activeDays = saved.activeDays.Where(kv => known.Contains(kv.Key) && kv.Value > 0)
                    .ToDictionary(kv => kv.Key, kv => kv.Value);
                foreach (var group in saved.days.SelectMany(d => d.items).GroupBy(id => id)) {
                    int total;
                    if (!saved.activeDays.TryGetValue(group.Key, out total) || total < group.Count()) return;
                }
            }
            if (saved.version==2) {
                if (migrate==null) migrate = growthBackup;
                saved.version = 3;
                saved.dates = new Dictionary<string,List<int>>();
                saved.pinned = saved.leader = null;
                // Negative until the first actual event/scan supplies the local date.
                saved.legacyBefore = -1;
                foreach (Day d in saved.days.OrderBy(x=>x.date)) {
                    if (d.companion) AddDate(saved,Companion,d.date);
                    foreach (string id in d.items) AddDate(saved,id,d.date);
                }
            } else if (!ValidDates(saved)) return;
            stats = saved;
            if (stats.pinned!=null && PartnerStage(stats.pinned)==0) stats.pinned=null;
            if (stats.leader!=null && !Partners.Is(stats.leader)) stats.leader=null;
            Reindex();
            blocked = saveFailed = false;
            if (migrate!=null) Save();
        } catch (Exception) { blocked = saveFailed = true; }
    }

    static JavaScriptSerializer Json() {
        return new JavaScriptSerializer { MaxJsonLength = MaxStoreBytes, RecursionLimit = 8 };
    }

    // The pipe protocol has five ASCII fields, no escapes or nested objects.
    // Count the keys before deserializing so duplicate names cannot be hidden.
    const string Atom = @"""[a-z0-9_-]{1,64}""";
    const string ArrayValue = @"\[ *(?:" + Atom + "(?: *, *" + Atom + @")* *)?\]";
    const string Field = @"""(?:turn|phase|family|evidence|items)"" *: *(?:" + Atom + "|" + ArrayValue + ")";
    static readonly Regex Wire = new Regex(@"\A *\{ *" + Field + "(?: *, *" + Field + @"){4} *\} *\z");
    static readonly Regex TurnId = new Regex(@"\A[0-9a-f]{32}\z");
    static readonly Regex AgentId = new Regex(@"\A[a-z][a-z0-9_-]{0,31}\z");
    static readonly HashSet<string> Phases = new HashSet<string> { "start", "model", "tool", "wait", "end", "error" };

    void Reindex() {
        marks.Clear();
        unranked.Clear();
        foreach (Day d in stats.days) {
            marks.UnionWith(d.marks);
            for (int i=0; i<d.unranked; i++)
                unranked.Add(d.marks[i],new OldMark{Day=d,Index=i});
        }
    }
    int LegacyBoundary(int today) {
        int first=stats.days.Count==0 ? today : stats.days.Min(d=>d.date);
        return Math.Max(0,Math.Min(first,today-6));
    }
    bool Trim(int today) {
        bool migration=stats.legacyBefore<0;
        if (stats.legacyBefore<0) {
            stats.legacyBefore = LegacyBoundary(today);
            progressDate=-1;
        }
        if (stats.days.RemoveAll(d => today - d.date > 6 || d.date > today) == 0) return migration;
        Reindex();
        return true;
    }
    Day GetDay(int date) {
        Day d = stats.days.Find(x => x.date == date);
        if (d == null) {
            d = new Day { date = date, marks = new List<string>(), items = new List<string>() };
            stats.days.Add(d);
        }
        return d;
    }
    bool ValidDates(Store saved) {
        int max = DayNumber(DateTime.MaxValue);
        if (saved.dates==null || saved.legacyBefore < -1 || saved.legacyBefore > max) return false;
        saved.dates = saved.dates.Where(kv=>kv.Key==Companion || known.Contains(kv.Key))
            .ToDictionary(kv=>kv.Key,kv=>kv.Value);
        List<int> companion;
        if (!saved.dates.TryGetValue(Companion,out companion)) companion=new List<int>();
        if (companion==null) return false;
        foreach (var kv in saved.dates) {
            int total=saved.companionDays;
            if (kv.Key!=Companion && !saved.activeDays.TryGetValue(kv.Key,out total)) return false;
            if (kv.Value==null || kv.Value.Count>total) return false;
            int last=-1;
            foreach (int d in kv.Value) {
                if (d<=last || d>max || (kv.Key!=Companion && companion.BinarySearch(d)<0)) return false;
                last=d;
            }
        }
        foreach (var d in saved.days) {
            if (d.companion && companion.BinarySearch(d.date)<0) return false;
            foreach (var id in d.items) {
                List<int> list;
                if (!saved.dates.TryGetValue(id,out list) || list.BinarySearch(d.date)<0) return false;
            }
        }
        return true;
    }
    static bool AddDate(Store store,string id,int date) {
        List<int> days;
        if (!store.dates.TryGetValue(id,out days)) store.dates.Add(id,days=new List<int>());
        int i=days.BinarySearch(date);
        if (i>=0) return false;
        days.Insert(~i,date);
        return true;
    }
    // v2 lost the dates behind its totals when the recent window moved on.
    // Newly identified older dates first account for that gap. Writes since
    // the migration boundary always increase the total, once per local day.
    bool CreditDate(string id,int date) {
        if (!AddDate(stats,id,date)) return false;
        progressDate=-1;
        int total = id==Companion ? CompanionDays : ActiveDays(id);
        if (date >= stats.legacyBefore || stats.dates[id].Count>total) {
            if (id==Companion) {
                if (stats.companionDays<Int32.MaxValue) stats.companionDays++;
            } else AddTypeDay(stats,id);
        }
        return true;
    }
    void AddCompanionDay(Day d) {
        if (d.companion) return;
        d.companion = true;
        CreditDate(Companion,d.date);
    }
    static void AddTypeDay(Store store, string id) {
        int total;
        store.activeDays.TryGetValue(id, out total);
        if (total < Int32.MaxValue) store.activeDays[id] = total + 1;
    }
    // Do not save the original turn token. A category has its own fingerprint,
    // so an additional language in the same turn is still eligible.
    static string Fingerprint(SHA256 hash,string turn,string item) {
        return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(turn + "|" + item)), 0, 12);
    }
    Day Mark(SHA256 hash, string turn, string item, DateTime at, bool fromHistory) {
        // A fallback live ID represents a whole legacy session, so only use
        // its in-memory Turn.Seen set. A later prompt is a new contribution.
        string key = !fromHistory && turn[0] == '0' ? null : Fingerprint(hash,turn,item);
        if (key != null && marks.Contains(key)) return null;
        Day d = GetDay(DayNumber(at));
        // Never evict an in-window mark and accidentally double count a replay.
        if (key != null) {
            if (d.marks.Count >= MaxMarksPerDay) return null;
            marks.Add(key);
            d.marks.Add(key);
        }
        return d;
    }
    static void AddWrite(Day d,string id) {
        int count;
        d.writes.TryGetValue(id,out count);
        if (count<MaxMarksPerDay) d.writes[id]=count+1;
    }
    // Consume only the legacy marks of this pair. The marked region shrinks
    // in place, so the existing replay filter and per-day cap stay unchanged.
    bool RepairWrite(SHA256 hash,string turn,string item,DateTime at) {
        if (unranked.Count==0) return false;
        var key=Fingerprint(hash,turn,item);
        OldMark mark;
        if (!unranked.TryGetValue(key,out mark)) return false;
        Day d=mark.Day;
        if (!d.items.Contains(item)) return false;
        var swapped=d.marks[--d.unranked];
        d.marks[mark.Index]=swapped;
        d.marks[d.unranked]=key;
        unranked[swapped].Index=mark.Index;
        unranked.Remove(key);
        if (!d.estimates.Remove(item)) AddWrite(d,item);
        int previous;
        d.minutes.TryGetValue(item,out previous);
        if (d.date==DayNumber(at)) d.minutes[item]=Math.Max(previous,at.Hour*60+at.Minute);
        return true;
    }
    bool Record(SHA256 hash, string turn, string item, DateTime at, bool fromHistory,ref bool changed) {
        Day d = Mark(hash, turn, item, at, fromHistory);
        if (d == null) {
            changed |= RepairWrite(hash,turn,item,at);
            return false;
        }
        AddCompanionDay(d);
        if (!d.items.Contains(item)) CreditDate(item,d.date);
        if (!(fromHistory && d.unranked==0 && d.estimates.Remove(item))) AddWrite(d,item);
        if (item == "docs") {
            if (fromHistory && (turn[0]=='0'||turn[0]=='1') && d.unlinkedBook) d.unlinkedBook = false;
            else if (stats.books < Int32.MaxValue) stats.books++;
        }
        int minute = at.Hour * 60 + at.Minute;
        int previous;
        // Keep the order of live observations at equal minute precision.
        if (fromHistory && d.minutes.TryGetValue(item,out previous) && previous >= minute) return true;
        d.items.Remove(item);
        int index = 0;
        if (fromHistory) {
            while (index < d.items.Count &&
                (!d.minutes.TryGetValue(d.items[index],out previous) || previous >= minute)) index++;
        }
        d.items.Insert(index,item);
        d.minutes[item] = minute;
        return true;
    }

    // This independent fingerprint lets a v0.6 save recover a seat from
    // previously imported work without crediting an extra book or day.
    bool Visit(SHA256 hash,string id,string agent,DateTime at,bool history){
        var day=GetDay(DayNumber(at));
        Usage usage;
        if(!day.visits.TryGetValue(agent,out usage) && day.visits.Count>=64)return false;
        if(usage!=null && usage.count>=MaxMarksPerDay)return false;
        if(Mark(hash,id,"@seat",at,history)==null)return false;
        if(usage==null)day.visits.Add(agent,usage=new Usage());
        usage.count++;
        usage.minute=Math.Max(usage.minute,at.Hour*60+at.Minute);
        return true;
    }
    internal int RecentTurns(string agent,DateTime now,out long last){
        int today=DayNumber(now),count=0;
        last=0;
        foreach(var d in stats.days){
            Usage usage;
            if(d.date>today||today-d.date>=7||!d.visits.TryGetValue(agent,out usage))continue;
            count+=usage.count;
            last=Math.Max(last,(long)d.date*1440+usage.minute);
        }
        return count;
    }
    public int Import(IEnumerable<HistoryEntry> rows, DateTime now) {
        return ImportRows(rows, now, false);
    }
    internal int ImportArchive(IEnumerable<HistoryEntry> rows, DateTime now) {
        return ImportRows(rows, now, true);
    }
    int ImportRows(IEnumerable<HistoryEntry> rows, DateTime now, bool archive) {
        if (rows == null) return 0;
        int today = DayNumber(now), added = 0;
        bool changed = Trim(today);
        var since = archive ? new DateTime(2000,1,1) : now.Date.AddDays(-Math.Min(6,today));
        var older = archive ? new HashSet<string>() : null;
        using (var hash = SHA256.Create()) {
            foreach (var row in rows.Where(r => r != null && r.At <= now && r.At>=since &&
                r.Turn != null && TurnId.IsMatch(r.Turn) &&
                r.Items != null && r.Agent!=null && AgentId.IsMatch(r.Agent)).OrderByDescending(r => r.At)) {
                int date=DayNumber(row.At);
                // Historical readers may compact older files to one entry per
                // local date. Only the calendar survives. No old turns, votes,
                // books or animations enter the current seven-day window.
                if (today-date>=7) {
                    bool day=row.Submitted && older.Add(row.Turn+"|@submit") &&
                        !marks.Contains(Fingerprint(hash,row.Turn,"@submit"));
                    foreach (string id in row.Items) {
                        if (!known.Contains(id) || !older.Add(row.Turn+"|"+id) ||
                            marks.Contains(Fingerprint(hash,row.Turn,id))) continue;
                        day=true;
                        if (CreditDate(id,date)) added++;
                    }
                    if (day && CreditDate(Companion,date)) added++;
                    continue;
                }
                if(row.Submitted){
                    var d=Mark(hash,row.Turn,"@submit",row.At,true);
                    if(d!=null){
                        Turn t;
                        if((!turns.TryGetValue(row.Turn,out t)||!t.HookSeen) && d.turns<Int32.MaxValue)d.turns++;
                        AddCompanionDay(d);
                        added++;
                    }
                }
                for (int i = row.Items.Length - 1; i >= 0; i--) {
                    string item = row.Items[i];
                    if (known.Contains(item) && Record(hash,row.Turn,item,row.At,true,ref changed)) added++;
                }
                // Only a user's own submission votes for a seat.
                if(row.Submitted)changed|=Visit(hash,row.Turn,row.Agent,row.At,true);
            }
        }
        if (changed || added != 0) {
            SelectFront(today);
            Save();
        }
        return added;
    }

    Turn NewTurn(string id, DateTime now) {
        if (turns.Count >= 256 && !turns.ContainsKey(id)) {
            var victim = turns.OrderBy(k => k.Value.Open).ThenBy(k => Priority(k.Value, now))
                .ThenBy(k => k.Value.Order).First();
            turns.Remove(victim.Key);
        }
        return turns[id] = new Turn();
    }
    // Lifecycle signals never award progress. Only a confirmed submission or
    // write can do so. Codex uses 0/1, dsh uses 3/2 and Antigravity uses 7/6 for session/turn keys.
    internal bool Observe(TurnEdge edge, DateTime now, DateTime since) {
        if (edge == null || edge.Agent==null || !AgentId.IsMatch(edge.Agent) || edge.Session == null || !TurnId.IsMatch(edge.Session) ||
            edge.Turn == null || !TurnId.IsMatch(edge.Turn) || edge.At > now.AddMinutes(1) ||
            (edge.Kind!="start" && edge.Kind!="end" && edge.Kind!="abort" && edge.Kind!="lost" &&
             edge.Kind!="detached" && edge.Kind!="attached" && edge.Kind!="error" &&
             edge.Kind!="tool" && edge.Kind!="model" && edge.Kind!="wait" && edge.Kind!="busy")) return false;
        var at = edge.At > now ? now : edge.At;
        bool replay = at < since;
        Turn t;
        if(edge.Kind=="abort" && edge.Turn==edge.Session) {
            // Older interrupt records may omit the turn ID. Limit the fallback
            // to an already open turn in this exact session, never another tab.
            t=turns.Values.FirstOrDefault(x=>x.Open && x.Session==edge.Session && x.Started<=at);
            if(t==null)return false;
        } else turns.TryGetValue(edge.Turn, out t);
        if (t != null && (t.Agent!=edge.Agent || (t.Session!=null && t.Session!=edge.Session))) return false;
        if(edge.Kind=="tool" || edge.Kind=="model" || edge.Kind=="wait" || edge.Kind=="busy"){
            if(t==null||!t.Open||t.Session!=edge.Session||at<t.Started)return false;
            t.Phase=edge.Kind;t.At=at;t.Order=++order;
            if(t.Agent=="antigravity" && (edge.Family=="gemini"||edge.Family=="claude"||edge.Family=="gpt"||edge.Family=="other")){
                t.Family=edge.Family;t.Evidence="observed";
            }
        }else if(edge.Kind=="detached" || edge.Kind=="attached") {
            bool detached=edge.Kind=="detached";
            if(t==null || !t.Open || t.Session!=edge.Session || at<t.Started || t.Detached==detached)return false;
            t.Detached=detached;
            if(detached){
                // Don't leave an old confirmation or typing pose on screen.
                // A subsequent real pulse may still display for its own duration.
                t.Phase="busy";
                t.At=DateTime.MinValue;
            }
        } else if (edge.Kind=="lost") {
            // This is neither a successful finish nor an explicit interruption.
            // Never replace an actual terminal event or another session's work.
            if(t==null || !t.Open || t.Session!=edge.Session || at<t.Started)return false;
            t.Closed=t.HostGone=true;
            t.Phase="abort";
            t.At=DateTime.MinValue;
        } else if (edge.Kind=="start") {
            if ((t!=null && (t.Open||t.Closed)) || now-at>=OrphanLimit) return false;
            // One foreground turn per thread. A later start supersedes a
            // missing terminal event without disturbing other conversations.
            foreach (var other in turns.Values) {
                if (other.Session==edge.Session && other.Started>at) return false;
            }
            foreach (var other in turns.Values) {
                if (other.Session==edge.Session && other.Open) {
                    other.Closed=true;
                    other.Phase="end";
                    other.At=DateTime.MinValue;
                }
            }
            if (t==null) t=NewTurn(edge.Turn,now);
            t.Agent=edge.Agent;
            t.Session=edge.Session;
            t.Started=at;
            if (t.Phase==null) {
                t.Phase=t.Agent!="codex"&&!replay?"start":"busy";
                t.At=at;
                t.Order=++order;
            }
        } else {
            if (t==null && replay) return false;
            if (t!=null && (t.Closed || (t.Open && at<t.Started))) {
                // Interrupt and Stop share the same old hook payload. Let a
                // real abort suppress the success animation if it comes later.
                if (edge.Kind!="abort" || !t.Closed || t.Phase!="end" || now-t.At>=SignalDuration) return false;
            }
            if (t==null) t=NewTurn(edge.Turn,now);
            t.Agent=edge.Agent;
            t.Session=edge.Session;
            t.Closed=true;
            t.At=replay?DateTime.MinValue:at;
            t.Phase=edge.Kind=="abort"?"abort":edge.Kind=="error"||t.Phase=="error"?"error":"end";
            t.Order=++order;
        }
        if (at>=LastTaskAt) {
            LastTaskAt=at;
            LastTaskSignal=edge.Kind;
            LastTaskAgent=t.Agent;
        }
        return true;
    }
    internal bool Credit(HistoryEntry row,DateTime now,bool collect){
        if(row==null || (!row.Submitted&&!collect))return false;
        int old=Books;
        int added=Import(new[]{row},now);
        Turn t;
        if(Books>old && turns.TryGetValue(row.Turn,out t))t.AddedBook=true;
        return added>0;
    }
    internal void ForgetTasks(string agent=null) {
        foreach (var t in turns.Values) {
            if(agent!=null && t.Agent!=agent)continue;
            if(t.Agent!="codex"){t.Phase="busy";t.At=DateTime.MinValue;}
            if(t.Open && t.Phase=="busy") t.At=DateTime.MinValue;
            t.Detached=t.Muted=false;
            t.Session=null;
        }
        if(agent==null || LastTaskAgent==agent){LastTaskAt=DateTime.MinValue;LastTaskSignal=null;LastTaskAgent=null;}
    }
    internal sealed class TaskRow {
        internal string Key,Last,Agent,Family;
        internal DateTime Start,Signal;
        internal bool Muted,Detached;
    }
    internal TaskRow[] TaskRows(DateTime now) {
        return turns.Where(pair=>pair.Value.Open && now-pair.Value.Started<OrphanLimit)
            .Select(pair=>new TaskRow{
                Key=pair.Key,Start=pair.Value.Started,Signal=pair.Value.At,Last=pair.Value.Phase,
                Muted=pair.Value.Muted,Detached=pair.Value.Detached,Agent=pair.Value.Agent,Family=pair.Value.Family
            }).OrderByDescending(r=>r.Start).ToArray();
    }
    internal void MuteTurn(string key,bool mute) {
        Turn t;
        if(turns.TryGetValue(key,out t)&&t.Open)t.Muted=mute;
    }
    public bool Receive(string line, bool enableItems, DateTime now) {
        if (String.IsNullOrEmpty(line) || line.Length > 2048 || !Wire.IsMatch(line.Replace('\t', ' '))) return false;
        var msg = Json().DeserializeObject(line) as Dictionary<string, object>;
        if (msg == null || msg.Count != 5) return false;
        string id = msg["turn"] as string, phase = msg["phase"] as string;
        string family = msg["family"] as string, evidence = msg["evidence"] as string;
        var items = msg["items"] as object[];
        if (id == null || !TurnId.IsMatch(id) || !Phases.Contains(phase) ||
            (family != "unknown" && family != "gpt" && family != "other") ||
            (evidence != "unknown" && evidence != "selected" && evidence != "observed") ||
            ((family == "unknown") != (evidence == "unknown")) ||
            items == null || items.Length > 16 || (items.Length > 0 && phase != "tool") ||
            items.Any(item => !(item is string) || !known.Contains((string)item))) return false;

        Turn turn;
        turns.TryGetValue(id, out turn);
        if(turn!=null&&turn.Agent!="codex")return false;
        if(turn!=null && turn.HostGone)return true;
        LastSeen = now;
        LastSignal = phase;
        // Prefix 0 denotes old hooks with only a session ID. A later prompt
        // starts another turn, whereas a delayed start for a real ID does not.
        bool fresh = turn == null || (id[0] == '0' && phase == "start" &&
            (turn.Finished || now - turn.At > TimeSpan.FromMinutes(10)));
        if (fresh) turn=NewTurn(id,now);
        bool firstHook=!turn.HookSeen;
        turn.HookSeen=true;

        // Asynchronous hooks can overtake one another. Late metadata may
        // complete the shelves but cannot re-open a stopped turn.
        // A failed model attempt can be followed by a successful automatic retry.
        // Preserve the error pose on error -> Stop, but make the Stop final.
        // A delayed model result in that case is no longer a retry.
        if (phase == "end") turn.Closed = true;
        bool retry = !turn.Closed && turn.Phase == "error" && phase == "model" && evidence == "observed";
        if (retry || (!turn.Finished && (firstHook || phase != "start") && !(turn.Phase == "wait" && phase == "model"))) {
            turn.Phase = phase;
            turn.At = now;
            turn.Order = ++order;
        }
        if (evidence == "observed" || (evidence == "selected" && turn.Evidence != "observed") ||
            (phase == "model" && evidence == "unknown")) {
            turn.Family = family;
            turn.Evidence = evidence;
        }

        int today = DayNumber(now);
        bool changed = Trim(today);
        bool duplicateStart = false;
        if (phase == "start" && !turn.Submitted) {
            turn.Submitted = true;
            Day submission;
            using (var hash = SHA256.Create())
                submission = Mark(hash, id, "@submit", now, false);
            duplicateStart = submission == null;
            if (!duplicateStart) {
                AddCompanionDay(submission);
                changed = true;
            }
        }
        // A restart in the middle of a known turn need not count another turn.
        if(firstHook && phase!="start" && id[0]!='0') using(var hash=SHA256.Create())
            duplicateStart=marks.Contains(Fingerprint(hash,id,"@submit"));
        if (firstHook && !duplicateStart) {
            Day day = GetDay(today);
            if (day.turns < Int32.MaxValue) day.turns++;
            changed = true;
        }
        if (enableItems && items.Length > 0) using (var hash = SHA256.Create()) {
            foreach (string item in items) {
                if (!turn.Seen.Add(item)) continue;
                if (!Record(hash,id,item,now,false,ref changed)) continue;
                if (item == "docs") turn.AddedBook = true;
                changed = true;
            }
        }
        if(!turn.Counted && phase=="start"){
            using(var hash=SHA256.Create())changed|=Visit(hash,id,"codex",now,false);
            turn.Counted=true;
        }
        if (changed) {
            SelectFront(today);
            Save();
        }
        return true;
    }

    static readonly TimeSpan SignalDuration = TimeSpan.FromSeconds(3);
    static readonly TimeSpan ConfirmationDuration = TimeSpan.FromMinutes(10);
    // Safety net only for an orphaned record after a crash, not a typing timer.
    internal static readonly TimeSpan OrphanLimit = TimeSpan.FromHours(24);
    static bool Running(Turn turn,DateTime now) {
        return turn.Open && !turn.Detached && now-turn.Started<OrphanLimit && now>=turn.Started;
    }
    static int Priority(Turn turn, DateTime now) {
        TimeSpan age = now - turn.At;
        if (turn.Muted || age < TimeSpan.Zero) return 0;
        if (turn.Phase == "wait" && age < ConfirmationDuration) return 4;
        if (turn.Phase!="busy" && age<SignalDuration) return turn.Finished ? 1 : 3;
        return Running(turn,now) ? 2 : 0;
    }
    Turn Current(DateTime now,string agent=null) {
        Turn best = null;
        int rank = 0;
        foreach (Turn t in turns.Values) {
            if(agent!=null && agent!=t.Agent)continue;
            int p = Priority(t, now);
            if (p > rank || (p > 0 && p == rank && t.Order > best.Order)) {
                best = t;
                rank = p;
            }
        }
        return best;
    }
    public string Phase(DateTime now,string agent=null) {
        Turn t = Current(now,agent);
        if(t==null)return "idle";
        return Priority(t,now)==2?"busy":t.Phase;
    }
    public string Family(DateTime now,string agent=null) { Turn t = Current(now,agent); return t == null ? "unknown" : t.Family; }
    public string Evidence(DateTime now,string agent=null) { Turn t = Current(now,agent); return t == null ? "unknown" : t.Evidence; }
    static int DayNumber(DateTime now) { return (int)(now.Ticks / TimeSpan.TicksPerDay); }
    public int Today(DateTime now) {
        var day = stats.days.Find(d => d.date == DayNumber(now));
        return day == null ? 0 : day.turns;
    }
    public string[] Items(DateTime now) {
        int today = DayNumber(now);
        return stats.days.Where(d => d.date <= today && today - d.date < 7)
            .OrderByDescending(d => d.date).SelectMany(d => d.items).Distinct().ToArray();
    }
    public void Clear() {
        turns.Clear();
        marks.Clear();
        unranked.Clear();
        LastSeen = DateTime.MinValue;
        LastSignal = null;
        LastTaskAt=DateTime.MinValue;
        LastTaskSignal=null;
        stats = Store.Empty();
        selectedDate = -1;
        progressById.Clear();
        progressDate = -1;
        blocked = false;
        Save(true);
    }

    // At most one pending snapshot and one active write, even in a busy loop.
    readonly object gate = new object();
    Store pending;
    bool writing, pendingReset;
    volatile bool saveFailed;
    public bool SaveFailed { get { return saveFailed; } }
    void Save(bool reset = false) {
        if (blocked) return;
        var snapshot = new Store {
            version = 3, books = stats.books, companionDays = stats.companionDays,
            pinned = stats.pinned, leader = stats.leader, legacyBefore = stats.legacyBefore,
            dates = stats.dates.ToDictionary(kv=>kv.Key,kv=>new List<int>(kv.Value)),
            activeDays = new Dictionary<string,int>(stats.activeDays), days = new List<Day>(),
            legacyPython = stats.legacyPython, pinPython = stats.pinPython, pythonByLamp = stats.pythonByLamp
        };
        foreach (Day d in stats.days)
            snapshot.days.Add(new Day {
                date = d.date, turns = d.turns, items = new List<string>(d.items),
                marks = new List<string>(d.marks), minutes = new Dictionary<string,int>(d.minutes),
                writes = new Dictionary<string,int>(d.writes), unranked = d.unranked,
                estimates = new List<string>(d.estimates),
                visits = d.visits.ToDictionary(v=>v.Key,v=>new Usage{count=v.Value.count,minute=v.Value.minute}),
                unlinkedBook = d.unlinkedBook, companion = d.companion
            });
        lock (gate) {
            pending = snapshot;
            pendingReset |= reset;
            if (writing) return;
            writing = true;
            ThreadPool.QueueUserWorkItem(WriteLoop);
        }
    }
    void WriteLoop(object unused) {
        for (;;) {
            Store snapshot;
            bool reset;
            lock (gate) {
                snapshot = pending;
                pending = null;
                reset = pendingReset;
                pendingReset = false;
                if (snapshot == null) {
                    writing = false;
                    Monitor.PulseAll(gate);
                    return;
                }
            }
            string tmp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try {
                if (reset) {
                    migrate = null;
                    File.Delete(originalBackup);
                    File.Delete(growthBackup);
                }
                if (reset && snapshot.days.Count == 0 && snapshot.companionDays==0 && snapshot.pinned==null) {
                    if (File.Exists(file)) File.Delete(file);
                } else {
                    Directory.CreateDirectory(Path.GetDirectoryName(file));
                    File.WriteAllText(tmp, Json().Serialize(snapshot), new UTF8Encoding(false));
                    if (File.Exists(file)) File.Replace(tmp, file, migrate!=null && !File.Exists(migrate) ? migrate : null);
                    else File.Move(tmp, file);
                    migrate = null;
                }
                saveFailed = false;
            } catch (Exception) {
                saveFailed = true;
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch (Exception) { }
            }
        }
    }
    public void Flush() {
        lock (gate) while (writing) Monitor.Wait(gate);
    }
}
