using System.Text.Json;
using Atelier;

// 全部时间和窗口均由测试注入。不会连接桌面、播放声音或访问实际的偏好设置。
var game = new ActivitySample("testgame", "模拟游戏窗口", 0);
var feed = new ActivitySample("browser", "推荐流 - 第1条", 0);
var clip = new ActivitySample("browser", "视频站 - 烟火", 0);
var course = new ActivitySample("browser", "视频站 - 教程", 0);
var doc = new ActivitySample("reader", "模拟文件", 0);
var asleep = doc with { IdleSeconds = 180 };
int checks = 0;
var failures = new List<string>();
void Check(bool ok, string test)
{
    checks++;
    if (!ok) failures.Add(test);
}
static ActivitySample? Forbidden() => throw new Exception("在应静默的状态下请求了采样");
static Rules TestRules() => new()
{
    Games = "testgame", Study = "教程", Feeds = "推荐流", Videos = "视频站",
    GameSeconds = 4, FeedSeconds = 6, VideoSeconds = 8, IdleSeconds = 180, CooldownSeconds = 20
};
// 旧版回放每隔两秒提供一个样本。另用真实默认时钟覆盖快速提醒。
static Session Start()
{
    var session = new Session(2);
    session.Start("推导公式", 25, TestRules(), 0);
    return session;
}

var s = new Session(2);
Check(!s.InProgress && s.Phase == Phase.Ready && s.Remaining == 0, "初始状态");
s.Advance(50, Forbidden);
s.Start("  ", 20, TestRules(), 51);
s.Start("课题", 0, TestRules(), 52);
s.Start("课题", 241, TestRules(), 53);
s.Mark(false);
Check(s.Phase == Phase.Ready && !s.HasMarks, "拒绝空目标、越界时长和无效标记");
s.Start("  第一轮  ", 1, TestRules(), 100);
s.Start("重复点击", 5, TestRules(), 100);
s.Reset(100);
Check(s.InProgress && s.Phase == Phase.Working && s.Goal == "第一轮" && s.Total == 60, "开始、自习中不能重复开局");
s.Advance(100, () => doc);
Check(s.Last == doc && s.Current?.Dwell == 0, "开始时第一次采样");
s.Advance(100.75, Forbidden);
Check(s.Remaining == 60 && s.Elapsed == 0.75, "秒数向上取整");
s.Advance(101.99, Forbidden);
Check(s.Remaining == 59, "不足两秒不读取窗口");
s.Advance(102, () => game);
s.Advance(104, () => game);
Check(s.Current?.Dwell == 2 && s.Items.Count == 0, "切换游戏后从零计时");
s.Pause(104);
s.Advance(600, Forbidden);
Check(s.Phase == Phase.Paused && s.InProgress && s.Remaining == 56 && s.Last == null && s.Current == null, "暂停不采样、不计时");
s.Resume(601);
s.Advance(601, () => game);
Check(s.Current?.Dwell == 0, "恢复不沿用暂停前停留时间");
s.TakeBreak(601);
s.Advance(606, Forbidden);
Check(s.Phase == Phase.Break && s.Rest == 295 && s.Elapsed == 4 && !s.CanPrompt, "休息独立计时");
s.Resume(606);
Check(s.Phase == Phase.Working && s.Rest == 0 && s.Remaining == 56, "提前结束休息");
s.Pause(606);
s.TakeBreak(606);
for (int t = 616; t <= 906; t += 10) s.Advance(t, Forbidden);
Check(s.Phase == Phase.Paused && s.Elapsed == 4 && s.Remaining == 56, "五分钟到期后等待手动恢复");
s.Resume(910);
for (int t = 910; t < 966; t += 2) s.Advance(t, () => course);
Check(s.Remaining == 2 && s.Items.Count == 0, "网课安静计时至最后两秒");
s.Advance(966, Forbidden);
Check(s.Phase == Phase.Review && !s.InProgress && s.Elapsed == 60 && s.Remaining == 0, "计满自动结束，不再读取");
s.Advance(1000, Forbidden);
Check(s.Goal == "第一轮" && s.Last == null && s.Current == null, "复盘保留目标，释放窗口");

s = Start();
s.Advance(0, () => game);
s.Advance(2, () => game);
s.Advance(4, () => course);
Check(s.Items.Count == 0 && s.Current?.Kind == "study", "临界时已切回课程，不催促");
s.Advance(6, () => game);
s.Advance(8, () => null);
s.Advance(10, () => game);
Check(s.Current?.Dwell == 0 && !s.CanPrompt, "失去前台信息打断累计");
s.Advance(15, () => game);
Check(s.Current?.Dwell == 0 && s.Items.Count == 0, "错过两个采样周期打断累计");
s.Advance(30, Forbidden);
Check(s.Phase == Phase.Paused && s.Elapsed == 15 && s.Last == null, "休眠或长时间停顿转为暂停");

s = Start();
s.Advance(0, () => game);
s.Advance(2, () => game);
int reads = 0;
var first = s.Advance(4, () => { reads++; return game; });
Check(reads == 2 && first is { At: 4, Info.Kind: "game", Info.Audible: true, Info.Strike: 1 }, "游戏候选复核前台");
Check(s.CanPrompt && s.LastTriggered == first && s.Items.Count == 1, "候选入列且可提示");
Check(s.Advance(6, () => game) == null && s.Items.Count == 1, "同场景不重复产生候选");
s.Advance(8, () => clip);
Check(!s.CanPrompt && s.LastTriggered == null, "切换后撤回提示");
for (int t = 10; t <= 16; t += 2) s.Advance(t, () => clip);
Check(s.LastTriggered is { At: 16, Info.Kind: "video", Info.Audible: false }, "模糊视频只出静默候选");
for (int t = 18; t <= 24; t += 2) s.Advance(t, () => feed with { Title = $"推荐流 - {t}" });
Check(s.LastTriggered is { At: 24, Info.Kind: "feed", Info.Dwell: 6, Info.Audible: true }, "滚动推荐计时、静默和语音分别冷却");
s.Mark(true);
Check(s.HasMarks && !s.CanPrompt && s.LastTriggered == null, "纠正后立即撤回");
s.Advance(26, () => feed with { Title = "推荐流 - 24" });
Check(s.Current?.Kind == "study" && !s.Flagged, "放行当前页");
s.Advance(28, () => feed);
Check(s.Current?.Kind == "feed", "同站其他标题仍监督");
s.Advance(30, () => course);
s.Mark(false);
s.Advance(32, () => course);
Check(s.Current?.Kind == "feed" && s.Flagged, "本轮手动标为分心");
s.Pause(32);
s.Resume(100);
s.Advance(100, () => course);
Check(s.Flagged && s.Current?.Dwell == 0, "暂停保留标记但不保留时长");
s.Mark(true);
s.Advance(102, () => course);
Check(!s.Flagged && s.Current?.Kind == "study", "学习覆盖分心");
s.ClearMarks();
s.Advance(104, () => feed with { Title = "推荐流 - 24" });
Check(!s.HasMarks && !s.Flagged && s.Current?.Kind == "feed", "清空允许及分心标记");
var idle = s.Advance(106, () => asleep);
Check(idle is { At: 38, Info.Kind: "idle", Info.Audible: false }, "空闲单独询问，不计休息时长");
string recorded = JsonSerializer.Serialize(s.Items);
Check(s.Items.Count == 4 && !recorded.Contains("testgame"), "候选不含前台进程名");
Check(new[] { game, clip, doc, feed with { Title = "推荐流 - 24" } }
    .All(sample => !recorded.Contains(JsonSerializer.Serialize(sample.Title).Trim('"'))), "候选不含原始标题");
s.Mark(false);
s.Missed = 2;
s.Items[0].Vote = -1;
s.End(106);
Check(s.Phase == Phase.Review && !s.HasMarks && !s.Flagged && !s.CanPrompt && s.LastTriggered == null && s.Last == null, "提前结束清除当前状态");
Check(s.Items.Count == 4 && s.Items[0].Vote == -1 && s.Missed == 2, "复盘保留评价");
s.Start("新一轮", 25, TestRules(), 200);
s.Advance(200, () => doc);
Check(s.Goal == "新一轮" && s.Current?.Kind == "other" && !s.Flagged && s.Items.Count == 0 && s.Missed == 0, "新轮次不沿用旧数据");
s.Advance(202, () => asleep);
Check(s.Items.Count == 1, "新轮次不沿用冷却");
s.Missed = 1;
s.End(202);
s.Reset(203);
Check(s.Phase == Phase.Ready && s.Items.Count == 0 && s.Missed == 0 && s.Goal == "" && s.Elapsed == 0 && s.Total == 0, "完成复盘清空本轮数据");

// 同一拍两次读取之间切换。撤销候选后不能占用后续真正提醒的冷却时间。
foreach (var changed in new ActivitySample?[] { null, game with { Process = "other" }, game with { Title = "另一窗口" } })
{
    s = Start();
    s.Advance(0, () => game);
    s.Advance(2, () => game);
    reads = 0;
    var stale = s.Advance(4, () => ++reads == 1 ? game : changed);
    string label = changed == null ? "丢失前台" : changed.Process != game.Process ? "进程变化" : "标题变化";
    Check(reads == 2 && stale == null && s.Items.Count == 0 && !s.CanPrompt && s.Current == null, label + "取消过期候选");
    s.Advance(6, () => game);
    s.Advance(8, () => game);
    Check(s.Advance(10, () => game) is { Info.Strike: 1 }, label + "取消后不占冷却");
}
s = Start();
reads = 0;
Check(s.Advance(0, () => ++reads == 1 ? asleep : doc) == null && !s.CanPrompt, "复查时已操作，撤回空闲询问");
s.Advance(2, () => clip);
s.Advance(4, () => clip);
s.Advance(6, () => clip);
s.Advance(8, () => clip);
Check(s.Advance(10, () => clip) is { Info.Kind: "video" }, "过期空闲询问不妨碍模糊视频确认");

var chatRules = TestRules();
chatRules.ReadChatText = true;
chatRules.ChatSeconds = 6;
var social = new ActivitySample("Weixin","微信",0) { Chat=ChatHint.Social };
s = new Session(2);
s.Start("推导公式",25,chatRules,0);
for (int t=0; t<6; t+=2) s.Advance(t, () => social);
reads = 0;
var outdated = s.Advance(6, () => ++reads==1 ? social : social with { Chat=ChatHint.Work });
Check(reads==2 && outdated==null && !s.CanPrompt && s.Items.Count==0,"同一窗口复核改为工作沟通时撤销闲聊候选");
for (int t=8; t<14; t+=2) s.Advance(t, () => social);
Check(s.Advance(14, () => social) is { Info.Kind:"chat", Info.Audible:true, Info.Strike:1 },"过期闲聊判断不占用语音冷却");

// 模拟进入窗口恰好错过本次采样，及计时器有轻微抖动的情况。
foreach (var step in new[] { 0.25, 0.264, 0.29 })
foreach (var scenario in new[] {
    (new ActivitySample("cs2","Game",0), "game", true),
    (new ActivitySample("browser","抖音推荐",0), "feed", true),
    (new ActivitySample("browser","示例 - YouTube",0), "video", false),
    (new ActivitySample("msedge","Unity 教程_哔哩哔哩_bilibili",0), "feed", true),
    (new ActivitySample("Feishu","飞书",0), "chatcheck", false),
    (social,"chat",true)
})
{
    var (sample,kind,voice)=scenario;
    s = new Session();
    s.Start("推导公式",25,new Rules { ReadChatText=kind=="chat" },0);
    s.Advance(0, () => doc);
    Candidate? hit=null;
    double at=0;
    for (int i=1; i<=16 && hit==null; i++)
    {
        at=i*step;
        var current=kind=="chat" && at<1.5 ? sample with { Chat=ChatHint.Unknown } : sample;
        hit=s.Advance(at,()=>current);
    }
    Check(hit!=null && hit.Info.Kind==kind && hit.Info.Audible==voice && at>=step+2 && at<=3,
        $"快速提醒 {kind} / {step} 秒一次，实际 {at:F3} 秒");
}
s=new Session();
s.Start("推导公式",25,new Rules(),0);
var shortVisit=new ActivitySample("cs2","Game",0);
s.Advance(0,()=>shortVisit);
s.Advance(.24,Forbidden);
for (int i=1; i<8; i++) s.Advance(i*.25,()=>shortVisit);
s.Advance(2,()=>doc);
Check(!s.CanPrompt && s.Items.Count==0, "不足两秒切回文档不打扰");
s.Advance(2.25,()=>shortVisit);
s.Advance(4.5,()=>shortVisit);
Check(s.Current?.Dwell==0 && s.Items.Count==0, "采样中断不累计分心时长");

s=new Session();
var web=new ActivitySample("msedge","同一页面标题",0) {Domain="www.bilibili.com"};
s.Passes.Add("bilibili.com","课程",10,0);
s.Start("做笔记",25,new Rules(),0);
s.Advance(0,()=>web);
Check(s.Current?.Kind=="study","开局自动启用预报备");
s.Pause(1);
s.Resume(800);
s.Advance(800,()=>web);
Check(s.Current?.Kind=="study","暂停不占用报备时间");
s.End(801);
Check(s.Passes.Entries.Count==0,"结束即清除报备");
s.Reset(802);
s.Start("做笔记",25,new Rules(),802);
for(int i=0;i<8;i++)s.Advance(802+i*.25,()=>web);
reads=0;
var changedDomain=s.Advance(804,()=>++reads==1?web:web with {Domain="github.com"});
Check(changedDomain==null && reads==2 && !s.CanPrompt,"相同标题的不同主机复核时撤销旧提醒");
for(int i=0;i<=8;i++)s.Advance(805+i*.25,()=>web);
Check(s.CanPrompt && !JsonSerializer.Serialize(s.Items).Contains("bilibili"),"复盘数据不含实际域名");

// 从真实场景的进程别名回放，时间和窗口数据仍由测试注入。
var hyp=new ActivitySample("HYP","米哈游启动器",0);
var yuan=new ActivitySample("YuanShen","",188);
var editor=new ActivitySample("Code","",0);
var unknown=new ActivitySample("neutral-tool","普通工具",0);
var settings=new Rules();
s=new Session();
s.Start("编写脚本",25,settings,0);
var alerts=new List<Candidate>();
void Simulate(double start,double end,ActivitySample sample)
{
    for(double t=start;t<=end;t+=.25)
        if(s.Advance(t,()=>sample) is {} notification)alerts.Add(notification);
}
Simulate(0,2,hyp);Simulate(2.25,4.25,yuan);Simulate(4.5,6.5,web);
Check(alerts.Select(a=>a.Info.NextSeconds).SequenceEqual([20,15,10]) &&
    alerts.All(a=>a.Info.Audible && a.Info.Strike==1),"启动器、原神、B 站连续进入都有语音首句");
Simulate(6.75,16.5,unknown);
Check(alerts[^1].Info is { FollowThrough:true, EpisodeCount:4, Audible:true },"切到中性工具仍提醒回归");
Simulate(16.75,19.5,editor); Simulate(19.75,26.5,unknown);
Check(alerts.Count==5 && alerts[^1].Info.EpisodeCount==5,"短暂经过工作窗口不重置");
Simulate(26.75,29.75,editor); Simulate(30,40,editor);
Check(alerts.Count==6 && alerts[^1].Info.Encouragement && s.Items.Count==5,"稳定回归只鼓励一次且不计入误判率");
Simulate(40.25,103,yuan);
Check(alerts.Skip(6).Select(a=>a.At).SequenceEqual([42,62,77,87,97]),"长时间游戏按 20、15、10、10 秒持续催促，空闲不失效");
Simulate(103.25,106,editor);
reads=0;
Check(s.Advance(106.25,()=>++reads==1?editor:yuan)==null && reads==2,"鼓励前复核到新游戏时取消");
Simulate(106.5,110,editor);
Check(alerts[^1].Info.Encouragement && alerts.Count==12,"撤销后不吞掉下一次鼓励");
Simulate(110.25,113,hyp);
s.Pause(114);s.Advance(244,Forbidden);s.Resume(245);
Simulate(245,271,unknown);
Check(alerts.Count==13,"暂停不延续旧的催促");
Simulate(271.25,274,web);s.Mark(true);Simulate(274.25,321,web);
Check(alerts.Count==14 && s.Current?.Kind=="study","纠正为资料后取消催促和虚假鼓励");
Simulate(321.25,324,yuan);s.TakeBreak(325);s.Advance(327,Forbidden);s.Resume(330);
Simulate(330,365,editor);
Check(alerts.Count==15,"茶歇清除旧追催状态");
Simulate(365.25,367.25,hyp);
s.End(368);
Check(!s.CanPrompt && s.Last==null && s.Phase==Phase.Review,"结束时停止催促");

foreach (string failure in failures) Console.Error.WriteLine($"失败 · {failure}");
Console.WriteLine($"会话回放通过 {checks - failures.Count}/{checks} 项");
return failures.Count == 0 ? 0 : 1;
