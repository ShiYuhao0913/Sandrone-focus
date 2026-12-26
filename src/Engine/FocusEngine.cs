using System.Text.RegularExpressions;

namespace Atelier;

public sealed record ActivitySample(string Process, string Title, int IdleSeconds)
{
    public ChatHint Chat { get; init; }
    public string Product { get; init; }="";
    public bool IsWutheringClient { get; init; }
    public string Domain { get; init; }="";
    public string Site => Applications.Browser(Process)
        ? (Domain.Length>0 ? SitePolicy.NormalizeHost(Domain) : SitePolicy.InferHost(Title))
        : Applications.Key(Process) is "bilibili" or "哔哩哔哩" or "bilibili-desktop" ? "bilibili.com" : "";
    public string SiteSource => !Applications.Browser(Process) ? "客户端" : Domain.Length>0 ? "地址栏" : "标题推断";
}

public sealed class Rules
{
    public bool ReadBrowserDomain { get; set; }=true;
    public string AllowedSites { get; set; }=SitePolicy.DefaultAllowed;
    public string BlockedSites { get; set; }=SitePolicy.DefaultBlocked;
    public string PersonalApps { get; set; }="";
    public bool WatchChats { get; set; } = true;
    public bool ReadChatText { get; set; }
    public string WorkTerms { get; set; } = ChatRules.DefaultWorkTerms;
    public int ChatSeconds { get; set; } = 2;
    public string Games { get; set; } = "YuanShen, GenshinImpact, StarRail, ZenlessZoneZero, WutheringWaves, WutheringWaves-Win64-Shipping, League of Legends, VALORANT-Win64-Shipping, cs2, dota2, Overwatch, TslGame, NarakaBladepoint, b1-Win64-Shipping, Minecraft.Windows, GTA5, eldenring, Cyberpunk2077";
    public string Feeds { get; set; } = "抖音推荐, 推荐 - 抖音, 抖音 - 记录美好生活, 快手推荐, 快手短视频, 小红书 - 你的生活兴趣社区, YouTube Shorts, Shorts - YouTube, TikTok - Make Your Day";
    public string Study { get; set; } = "网课, 课程, 公开课, 课件, 慕课, MOOC, 教程, 习题, 讲义, 题解, 学习通, 中国大学MOOC, .pdf, .docx, .pptx, Visual Studio, PyCharm, IntelliJ IDEA, Android Studio";
    public string Videos { get; set; } = "哔哩哔哩, bilibili, B站, YouTube, 直播, 抖音, 快手, 小红书, TikTok, 腾讯视频, 爱奇艺, 优酷, 芒果TV, Netflix, 虎牙, 斗鱼";
    public int GameSeconds { get; set; } = 2;
    public int FeedSeconds { get; set; } = 2;
    public int VideoSeconds { get; set; } = 2;
    public int IdleSeconds { get; set; } = 180;
    public int CooldownSeconds { get; set; } = 300;
    public int RepeatSeconds { get; set; } = 20;
}

public sealed record Decision(string Kind, string Reason, int Dwell, int Threshold,
                              bool Trigger, bool Audible, int Strike)
{
    public int EpisodeCount {get;init;}
    public int NextSeconds {get;init;}
    public bool Encouragement {get;init;}
    public bool FollowThrough {get;init;}
}

/// <summary>每轮一个实例。时间由宿主提供，不读系统窗口，不保留浏览历史。</summary>
public sealed class FocusEngine
{
    private readonly HashSet<string> games;
    private readonly string[] feeds, study, videos, goalTerms;
    private readonly int gameSeconds, feedSeconds, videoSeconds, idleSeconds, cooldown;
    private readonly int chatSeconds;
    private readonly string allowedSites,blockedSites;
    private readonly Dictionary<string,AppRule> personal;
    public StudyPasses Passes {get;}=new();
    public AppRule Describe(ActivitySample sample)=>Applications.Resolve(sample,personal);
    private readonly bool watchChats, readChatText;
    private readonly ChatVisits chatVisits = new();
    private double lastObservation;

    private enum Mark { None, Allow, Flag }
    private readonly record struct Page(string Process, string Title,string Host="");
    private readonly Dictionary<Page, (Mark Mark, double Until)> marks = new();
    private (string Kind, Page Page) segment;
    private int strikes;
    private double entered, nextQuiet;
    private readonly int repeatSeconds;
    private readonly record struct Pursuit(int Count,double Due,double? WorkingSince);
    private Pursuit pursuit;
    private (int Strikes,double Quiet,Pursuit Previous) rollback;
    public void ResetFeedback()=>pursuit=default;
    public static int Interval(int seconds,int count)=>count==1?seconds:count==2?Math.Max(8,seconds*3/4):Math.Max(8,seconds/2);
    private bool justTriggered;

    public FocusEngine(Rules rules, string goal)
    {
        allowedSites=rules.AllowedSites??SitePolicy.DefaultAllowed;
        blockedSites=rules.BlockedSites??SitePolicy.DefaultBlocked;
        if(!Applications.TryPersonal(rules.PersonalApps,out personal,out _))personal.Clear();
        games = Split(rules.Games).Select(ProcessName).ToHashSet(StringComparer.Ordinal);
        study = Split(rules.Study);
        feeds = Split(rules.Feeds);
        videos = Split(rules.Videos);
        gameSeconds = Math.Max(1, rules.GameSeconds);
        feedSeconds = Math.Max(1, rules.FeedSeconds);
        videoSeconds = Math.Max(1, rules.VideoSeconds);
        idleSeconds = Math.Max(1, rules.IdleSeconds);
        cooldown = Math.Max(1, rules.CooldownSeconds);
        repeatSeconds = Math.Clamp(rules.RepeatSeconds,10,300);
        chatSeconds = Math.Max(1, rules.ChatSeconds);
        watchChats = rules.WatchChats;
        readChatText = rules.ReadChatText;
        goalTerms = GoalTerms(goal ?? "").Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    internal static string[] Split(string? s) =>
        (s ?? "").Split([',', '，', '、', ';', '；', '\r', '\n'],
            StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    private static string ProcessName(string? raw)
    {
        var value = (raw ?? "").Trim().ToLowerInvariant();
        return value.EndsWith(".exe", StringComparison.Ordinal) ? value[..^4] : value;
    }

    private static Page Identity(ActivitySample sample)
    {
        var host=sample.Site;
        return new(ProcessName(sample.Process), (sample.Title ?? "").Trim(),
            host.StartsWith("www.",StringComparison.Ordinal)?host[4..]:host);
    }

    private static bool ContainsAny(string title, string[] terms) =>
        terms.Any(term => title.Contains(term, StringComparison.OrdinalIgnoreCase));

    // 只将目标用作弱相关线索。中文比对连续三个字，英文比对完整目标词。
    private static IEnumerable<string> GoalTerms(string goal)
    {
        foreach (Match m in Regex.Matches(goal, @"[\u3400-\u9fff]{3,}|[a-zA-Z][a-zA-Z0-9+#]{2,}"))
        {
            var term = m.Value;
            if (term[0] < 128) yield return term;
            else for (int i = 0; i + 3 <= term.Length; i++) yield return term.Substring(i, 3);
        }
    }

    public void Allow(ActivitySample sample, double elapsedSeconds) => SetMark(sample, elapsedSeconds, Mark.Allow);
    public void Flag(ActivitySample sample, double elapsedSeconds) => SetMark(sample, elapsedSeconds, Mark.Flag);
    public bool IsFlagged(ActivitySample sample, double elapsedSeconds) =>
        GetMark(Identity(sample), elapsedSeconds) == Mark.Flag;
    public bool HasChatMark(ActivitySample sample, double elapsedSeconds) =>
        GetMark(Identity(sample), elapsedSeconds) != Mark.None;

    private void SetMark(ActivitySample sample, double now, Mark mark)
    {
        var page = Identity(sample);
        if (page.Process.Length == 0) return;
        var generic = page.Title.Length == 0 || page.Title.Equals(page.Process, StringComparison.OrdinalIgnoreCase)
            || page.Title is "Google Chrome" or "Microsoft Edge" or "Mozilla Firefox" or "新标签页" or "新建标签页";
        bool chat = Applications.Conversation(page.Process, page.Title);
        marks[page] = (mark, generic || chat ? now + 300 : double.PositiveInfinity);
        if(mark==Mark.Allow)ResetFeedback();
        Interrupt();
    }

    private Mark GetMark(Page page, double now)
    {
        if (!marks.TryGetValue(page, out var entry)) return Mark.None;
        if (now < entry.Until) return entry.Mark;
        marks.Remove(page);
        return Mark.None;
    }

    public void ClearAllows()
    {
        marks.Clear();
        Interrupt();
    }

    public void Interrupt()
    {
        chatVisits.Clear();
        pursuit=pursuit with {WorkingSince=null};
        segment = default;
        strikes = 0;
        justTriggered = false;
    }

    // 复核不通过时连同追催计时一起撤销，避免未发出的提醒被算成已发出。
    public void DiscardTrigger()
    {
        if (!justTriggered) return;
        (strikes,nextQuiet,pursuit)=rollback;
        justTriggered = false;
    }

    private (string Kind, string Reason, int Threshold) Classify(Page page, ActivitySample sample, Mark mark, bool chat, double elapsed)
    {
        var idle=sample.IdleSeconds;
        var hint=sample.Chat;
        if (chat && watchChats)
        {
            if (mark == Mark.Allow) return ("study", "本轮已暂时放行这次沟通", 0);
            if (mark == Mark.Flag) hint = ChatHint.Social;
            else if (!readChatText || !ChatRules.IsClient(page.Process)) hint = ChatHint.Unknown;
            if (hint == ChatHint.Work) return ("study", "发现工作或学习线索", 0);
            if (hint == ChatHint.Social)
                return ("chat", mark == Mark.Flag ? "本轮已标为闲聊" : "聊天中有闲聊线索", chatSeconds);
            if (idle >= idleSeconds) return ("idle", "键鼠暂时没有输入，学习状态待确认", idleSeconds);
            return ("chatcheck", "聊天用途待确认", chatSeconds);
        }
        if (mark == Mark.Allow) return ("study", "本轮已报备为学习资料", 0);
        if (chat && mark == Mark.None) return ("other", "聊天监督已关闭", 0);
        var app=Describe(sample);
        if(mark==Mark.None && app.Policy=="chat" && !chat)
            return page.Title.Contains("朋友圈") || page.Title.Contains("视频号") || page.Title.Contains("看一看")
              ? ("feed","娱乐推荐内容",feedSeconds) : ChatRules.WorkTool(page.Title)
              ? ("study","办公工具 · 不计聊天时间",0) : ("other","独立工具窗口 · 不计聊天时间",0);
        string host=sample.Site;
        string match=host.Length>0?SitePolicy.Match(host,allowedSites,blockedSites):"unknown";
        bool game = app.Policy=="game" || (!app.Custom && games.Contains(page.Process));
        bool leisure = app.Policy=="leisure";
        bool feed = ContainsAny(page.Title, feeds);
        if (mark != Mark.Flag)
        {
            if (Passes.Applies(host,elapsed)) return ("study","已报备的网站 · 本轮学习资料",0);
            if (match=="allow") return ("study","网站白名单 · 查阅资料",0);
            if (match!="block" && !game && !leisure)
            {
                if (app.Policy=="work") return ("study","工作 · "+app.Purpose,0);
                if (app.Policy=="system") return ("other","系统工具 · 不判为分心",0);
                if (app.Policy=="neutral") return idle>=idleSeconds
                    ? ("idle","键鼠暂时没有输入，学习状态待确认",idleSeconds)
                    : ("other","中性 · "+app.Purpose,0);
                if (ContainsAny(page.Title, study)) return ("study", "标题匹配学习关键词", 0);
                if (!feed && ContainsAny(page.Title, goalTerms))
                    return ("study", "标题与本轮目标相关", 0);
            }
        }

        // 全屏游戏、手柄和看视频时可能没有键鼠输入。明确的分心判断优先。
        if (mark == Mark.Flag) return ("feed", "本轮已标为分心内容", feedSeconds);
        if (match=="block") return ("feed", "网站黑名单 · "+sample.SiteSource, feedSeconds);
        if (game) return ("game", "娱乐清单中的游戏在前台", gameSeconds);
        if (leisure) return ("feed","娱乐应用 · "+app.Reason,feedSeconds);
        if (feed) return ("feed", "标题匹配娱乐推荐流", feedSeconds);
        if (idle >= idleSeconds) return ("idle", "键鼠暂时没有输入，学习状态待确认", idleSeconds);
        if (app.Policy is "media" or "chat" || ContainsAny(page.Title, videos)) return ("video", "用途待确认", videoSeconds);
        if (page.Title.Length == 0) return ("unknown", "无法判断当前窗口内容", 0);
        return ("other", app.Policy=="browser" ? "普通网页 · 未命中分心规则" : app.Reason, 0);
    }

    public Decision Observe(ActivitySample sample, double elapsedSeconds)
    {
        var page = Identity(sample);
        if (page.Process.Length == 0)
        {
            Interrupt();
            return new("unknown", "暂未识别到前台应用", 0, 0, false, false, 0);
        }

        if (elapsedSeconds - lastObservation > 4.5)
        {
            if (segment.Kind is "chat" or "chatcheck") Interrupt();
            else chatVisits.Clear();
        }
        lastObservation = elapsedSeconds;
        var mark = GetMark(page, elapsedSeconds);
        bool chat = Applications.Conversation(page.Process, page.Title);
        var (kind, reason, threshold) = Classify(page, sample, mark, chat, elapsedSeconds);
        // 同一游戏或推荐流内频繁换标题仍继续计时。单页标记、模糊视频逐个标题判断。
        var scope = kind is "game" or "chat" or "chatcheck" || (kind == "feed" && mark != Mark.Flag)
            ? new Page(page.Process, "",page.Host) : page;
        if (segment != (kind, scope))
        {
            // 首次本地分析异步完成。仍在同一聊天段且还没到提醒时间时，沿用最初进入时间。
            bool firstChatResult = segment == ("chatcheck", scope) && kind == "chat" &&
                elapsedSeconds-entered < Math.Min(2, chatSeconds) && strikes==0;
            segment = (kind, scope);
            if (!firstChatResult) entered = elapsedSeconds;
            strikes = 0;
        }
        int dwell = kind == "idle" ? sample.IdleSeconds
            : (int)Math.Clamp(elapsedSeconds - entered, 0, int.MaxValue);
        if (watchChats)
        {
            if ((chat && kind != "chatcheck") || kind == "idle") chatVisits.Clear();
            else
            {
                var total = chatVisits.Observe(kind == "chatcheck" ? page.Process : null, entered, elapsedSeconds);
                if (total >= 30 && dwell < chatSeconds)
                    (dwell, threshold, reason) = (total, 30, "近 3 分钟多次切回聊天，按累计时长确认");
            }
        }
        bool strong = kind is "game" or "feed" or "chat";
        rollback=(strikes,nextQuiet,pursuit);
        justTriggered=false;
        bool praise=false,follow=false;
        int seconds=0;
        if(kind=="study" && pursuit.Count>0)
        {
            // 必须连续回到资料或工作工具，短暂掠过不发鼓励。
            double start=pursuit.WorkingSince??elapsedSeconds;
            pursuit=pursuit with {WorkingSince=start};
            seconds=(int)Math.Ceiling(Math.Max(0,3-(elapsedSeconds-start)));
            if(seconds==0)
            {
                praise=justTriggered=true;
                ResetFeedback();
            }
        }
        else
        {
            pursuit=pursuit with {WorkingSince=null};
            bool due=pursuit.Count>0 && elapsedSeconds>=pursuit.Due;
            // 每次进入明确的新场景都有自己的首句，文字询问的冷却完全独立。
            bool direct=strong && dwell>=threshold && (strikes==0 || due);
            follow=due && !direct && kind!="study" &&
                ((!strong && dwell>=2) || elapsedSeconds-pursuit.Due>=2);
            if(direct || follow)
            {
                if(direct)strikes++;
                int count=pursuit.Count+1;
                int interval=Interval(repeatSeconds,count);
                pursuit=new(count,elapsedSeconds+interval,null);
                justTriggered=true;
            }
            else if(!strong && strikes==0 && threshold>0 && dwell>=threshold && elapsedSeconds>=nextQuiet)
            {
                justTriggered=true;
                strikes++;
                nextQuiet=elapsedSeconds+cooldown;
            }
            if(pursuit.Count>0)
                seconds=(int)Math.Ceiling(Math.Max(0,pursuit.Due-elapsedSeconds));
        }
        return new(kind, reason, dwell, threshold, justTriggered, justTriggered && (strong || follow || praise), strikes)
        {EpisodeCount=pursuit.Count,NextSeconds=seconds,Encouragement=praise,FollowThrough=follow};
    }
}
