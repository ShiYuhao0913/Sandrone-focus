using System.Text.Json;

namespace Atelier;

internal enum Phase { Ready, Working, Paused, Break, Review }
internal enum Feedback { Voice, Text, Calibrate }

internal sealed class Candidate(int at, Decision decision)
{
    public int At { get; } = at;
    public Decision Info { get; } = decision;
    public int Vote { get; set; }
    public string Delivery {get;set;}="";
    public string CueName { get; set; }="";
    public string Summary => Info.FollowThrough ? "尚未回到工作，继续催促" : CueName.Length>0 ? CueName : Info.Reason;
}

internal sealed class Session(double samplePeriod = 0.25)
{
    public Phase Phase { get; private set; }
    public string Goal { get; private set; } = "";
    public int Total { get; private set; }
    public double Elapsed { get; private set; }
    public double Rest { get; private set; }
    public bool InProgress => Phase is Phase.Working or Phase.Paused or Phase.Break;
    public int Remaining => (int)Math.Ceiling(Math.Max(0, Phase == Phase.Break ? Rest : Total - Elapsed));
    public List<Candidate> Items { get; } = [];
    public int Missed { get; set; }
    public ActivitySample? Last { get; private set; }
    public Decision? Current { get; private set; }
    public bool Flagged => Last != null && engine?.IsFlagged(Last,Elapsed) == true;
    public bool HasChatMark(ActivitySample sample) => engine?.HasChatMark(sample,Elapsed)==true;
    public bool HasMarks { get; private set; }
    private FocusEngine? engine;
    public AppRule Describe(ActivitySample sample)=>engine?.Describe(sample)??Applications.Resolve(sample);
    public StudyPasses Passes=>engine?.Passes??planned;
    private readonly StudyPasses planned=new();
    public void PassesChanged()
    {
        engine?.ResetFeedback();
        if(engine!=null)ClearSegment();
    }
    public string RecentReason {get;private set;}="";
    private double tick;
    private double nextRead;
    private double lastRead;
    public Candidate? LastTriggered { get; private set; }
    public bool CanPrompt { get; private set; }

    public bool CountingUp {get;private set;}
    public void Start(string goal, int minutes, Rules rules, double now, bool countUp=false)
    {
        if (InProgress || string.IsNullOrWhiteSpace(goal) || minutes is <1 or >240) return;
        Goal = goal.Trim();
        CountingUp=countUp;
        Total = countUp ? int.MaxValue : minutes * 60;
        Elapsed = Rest = Missed = 0;
        Items.Clear();
        HasMarks = false;
        engine = new(rules,Goal);
        foreach(var pass in planned.Entries)engine.Passes.Add(pass.Domain,pass.Purpose,pass.Minutes,0);
        planned.Clear();
        SetPhase(Phase.Working,now);
    }

    private void SetPhase(Phase to, double now)
    {
        if(Phase==Phase.Working && to!=Phase.Working && now-tick is >0 and <=12)
            Elapsed=Math.Min(Total,Elapsed+now-tick);
        Phase = to;
        tick = nextRead = lastRead = now;
        if (to != Phase.Break) Rest = 0;
        Last = null;
        RecentReason="";
        engine?.ResetFeedback();
        ClearSegment();
    }

    private void ClearSegment()
    {
        Current = null;
        CanPrompt = false;
        LastTriggered = null;
        engine?.Interrupt();
    }

    public void Pause(double now)
    {
        if (InProgress) SetPhase(Phase.Paused,now);
    }
    public void TakeBreak(double now)
    {
        if (Phase is not (Phase.Working or Phase.Paused)) return;
        SetPhase(Phase.Break,now);
        Rest=300;
    }
    public void Resume(double now)
    {
        if (Phase is Phase.Paused or Phase.Break) SetPhase(Phase.Working, now);
    }

    public void End(double now)
    {
        if (!InProgress) return;
        engine=null;
        HasMarks=false;
        SetPhase(Phase.Review,now);
    }
    public void Reset(double now)
    {
        if (InProgress) return;
        Goal="";
        Total=Missed=0;
        Elapsed=0;
        Items.Clear();
        SetPhase(Phase.Ready,now);
    }

    public void Mark(bool allow)
    {
        if (Phase!=Phase.Working || Last == null || engine==null) return;
        if (allow) engine.Allow(Last,Elapsed); else engine.Flag(Last,Elapsed);
        HasMarks=true;
        ClearSegment();
    }

    public void ClearMarks()
    {
        engine?.ClearAllows();
        HasMarks=false;
        ClearSegment();
    }

    // All durations use a monotonic clock. A missed heartbeat never proves continuous attention.
    public Candidate? Advance(double now, Func<ActivitySample?> read)
    {
        var delta=Math.Max(0,now-tick);
        tick=now;
        if (!InProgress || Phase==Phase.Paused) return null;
        if (delta>12) { Pause(now); return null; }
        if (Phase==Phase.Break)
        {
            Rest-=delta;
            if (Rest<=0) Pause(now);
            return null;
        }
        Elapsed=Math.Min(Total,Elapsed+delta);
        if (Elapsed>=Total) { End(now); return null; }
        if (now<nextRead) return null;
        nextRead=now+samplePeriod;
        if(now-lastRead>samplePeriod*2+0.5) ClearSegment();
        lastRead=now;
        var sample=read();
        if (sample==null) { ClearSegment(); return null; }
        var decision=engine!.Observe(sample,Elapsed);
        if (Last?.Process!=sample.Process || Last.Title!=sample.Title || Last.Site!=sample.Site || Current?.Kind!=decision.Kind)
        {
            // A new clip in the same feed no longer has the old correction target,
            // but the original voice reminder still belongs to this continuous segment.
            bool continuous=Last?.Process==sample.Process && Last.Site==sample.Site && Current?.Kind==decision.Kind
                && decision.Kind is "game" or "feed" or "chat" && decision.Strike>0 && decision.Dwell>0;
            LastTriggered=null;
            if(!continuous) CanPrompt=false;
        }
        Last=sample;
        RecentReason=decision.Reason;
        Current=decision;
        if (!decision.Trigger) return null;
        // Re-check immediately before offering the reminder. Do not replay an outdated event.
        var verified=read();
        if (verified==null || verified.Process!=sample.Process || verified.Title!=sample.Title || verified.Chat!=sample.Chat ||
            verified.Site!=sample.Site || verified.Product!=sample.Product ||
            (decision.Kind=="idle" && verified.IdleSeconds < decision.Threshold))
        {
            engine.DiscardTrigger();
            ClearSegment();
            return null;
        }
        var item=new Candidate((int)Elapsed,decision);
        if (!decision.Encouragement) Items.Add(item);
        LastTriggered=item;
        CanPrompt=true;
        return item;
    }
}

internal sealed record Summary(DateTime Date, string Goal, int Seconds, int Seen, int Right, int Wrong, int Missed, bool Done, string Note)
{
    public Guid[]? EntryIds {get;init;}
    public long? SettledGears {get;init;}
    public int? Quality {get;init;}
}
internal enum CloseBehavior { Exit, Tray, Ask }

internal sealed class Preferences
{
    public int Minutes { get; set; }=25;
    public Feedback Mode { get; set; }
    public int Volume { get; set; }=75;
    public bool CountActivity {get;set;}=true;
    public int TaskMode {get;set;}
    public int TaskDifficulty {get;set;}
    public string Device { get; set; }="";
    public bool Remember { get; set; }
    public bool HideOnStart { get; set; }
    public CloseBehavior CloseAction { get; set; }=CloseBehavior.Exit;
    public Rules Rules { get; set; }=new();
    public List<Summary> History { get; set; }=[];
    // Do not store diagnostics (especially exception strings and absolute paths) in JSON.
    private string[]? paths;
    [System.Text.Json.Serialization.JsonIgnore] public bool UsingFallback { get; private set; }
    [System.Text.Json.Serialization.JsonIgnore] public string SaveError { get; private set; }="";
    [System.Text.Json.Serialization.JsonIgnore] public string StorageLabel =>
        UsingFallback ? @"%USERPROFILE%\AppData\LocalLow\SandroneStudy" : @"%LOCALAPPDATA%\SandroneStudy";

    private static string[] Locations()
    {
        var local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if(string.IsNullOrWhiteSpace(local)) local=Environment.GetEnvironmentVariable("LOCALAPPDATA")??"";
        var profile=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return [
            Path.IsPathFullyQualified(local) ? Path.Combine(local,"SandroneStudy","preferences.json") : "",
            Path.IsPathFullyQualified(profile) ? Path.Combine(profile,"AppData","LocalLow","SandroneStudy","preferences.json") : ""
        ];
    }

    private static bool StorageFailure(Exception ex) => ex is IOException or UnauthorizedAccessException or
        System.Security.SecurityException or NotSupportedException or ArgumentException;
    private static string Describe(string stage,Exception ex)
    {
        int code=ex.HResult & 0xffff;
        var reason=ex switch
        {
            UnauthorizedAccessException or System.Security.SecurityException=>"权限不足",
            IOException when code is 32 or 33=>"文件被占用",
            IOException when code is 39 or 112=>"磁盘空间不足",
            IOException when code is 80 or 183=>"同名文件冲突",
            DirectoryNotFoundException or ArgumentException or NotSupportedException=>"路径不可用",
            _=>"存储错误"
        };
        return $"{stage}失败（{reason}，0x{ex.HResult:X8}）";
    }

    public static Preferences Load()
    {
        var files=Locations();
        return LoadFrom(files[0],files[1]);
    }

    internal static Preferences LoadFrom(string primary,string fallback)
    {
        string[] files=[primary,fallback];
        var current=new Preferences { paths=files };
        try
        {
            // A failed overwrite can leave an older primary file next to a valid fallback.
            // Never restore older permissions or history if the newest file cannot be read.
            var path=files.Where(File.Exists).OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
            if(path==null)return current;
            current.UsingFallback=path==fallback;
            var data=JsonSerializer.Deserialize<Preferences>(File.ReadAllText(path));
            if(data is not {Rules:not null,History:not null,Device:not null}
                || data.Minutes is <1 or >240 || data.Volume is <0 or >100 || !Enum.IsDefined(data.Mode))
                throw new JsonException();
            data.paths=files;
            if(!Enum.IsDefined(data.CloseAction))data.CloseAction=CloseBehavior.Exit;
            data.UsingFallback=current.UsingFallback;
            data.History.RemoveAll(h=>h is null);
            if(data.History.Count>30)data.History.RemoveRange(30,data.History.Count-30);
            return data;
        }
        catch(JsonException) { current.SaveError="设置文件格式有误，已载入默认值"; }
        catch(Exception ex) when(StorageFailure(ex)) { current.SaveError=Describe("读取",ex); }
        return current;
    }

    public bool Save()
    {
        if (History.Count>30) History.RemoveRange(30,History.Count-30);
        paths??=Locations();
        var json=JsonSerializer.SerializeToUtf8Bytes(this);
        SaveError="";
        if(TrySave(paths[0],json,out var primary))
        {
            UsingFallback=false;
            return true;
        }
        if(TrySave(paths[1],json,out var backup))
        {
            UsingFallback=true;
            SaveError=primary;
            return true;
        }
        SaveError=primary==backup?primary:$"主目录{primary}，备用{backup}";
        return false;
    }

    private static bool TrySave(string path,byte[] json,out string failure)
    {
        failure="";
        if(!Path.IsPathFullyQualified(path)) { failure="用户目录不可用";return false; }
        string stage="建目录";
        string? owned=null;
        try
        {
            string folder=Path.GetDirectoryName(path)!;
            Directory.CreateDirectory(folder);
            stage="写入";
            string tmp=Path.Combine(folder,$"prefs-{Guid.NewGuid():N}.tmp");
            using(var stream=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                owned=tmp;
                stream.Write(json);
                stream.Flush(true);
            }
            stage="校验";
            if(!File.ReadAllBytes(tmp).AsSpan().SequenceEqual(json)){failure="写入校验未通过";return false;}
            stage="替换";
            File.Move(tmp,path,true);
            owned=null;
            return true;
        }
        catch(Exception ex) when(StorageFailure(ex)) {failure=Describe(stage,ex);return false;}
        finally
        {
            if(owned!=null)
                try{File.Delete(owned);}
                catch(Exception ex) when(StorageFailure(ex)) { }
        }
    }
}
