using Atelier;

int passed = 0;
void Check(bool ok, string test)
{
    if (!ok) throw new InvalidOperationException($"未通过 · {test}");
    passed++;
}

var game = new ActivitySample("YuanShen.exe", "原神", 0);
var tutorial = new ActivitySample("msedge", "如何排版教程 - YouTube", 0);
var clip = new ActivitySample("msedge", "夏夜 - YouTube", 0);
var feed = new ActivitySample("msedge", "推荐 - 抖音", 0);
var other = new ActivitySample("msedge", "未分类", 0);
var blank = new ActivitySample("", "", 0);
var defaults = new Rules();
Check(defaults is { GameSeconds: 2, FeedSeconds: 2, VideoSeconds: 2, ChatSeconds: 2,
    IdleSeconds: 180, CooldownSeconds: 300 }, "默认停留两秒，空闲与提醒间隔不变");
foreach (var (sample, kind, audible) in new[]
{
    (game, "game", true),
    (feed, "feed", true),
    (clip, "video", false),
    (new ActivitySample("Weixin", "微信", 0), "chatcheck", false),
    (new ActivitySample("Feishu", "消息 - 飞书", 0), "chatcheck", false)
})
{
    var quick = new FocusEngine(defaults, "");
    Check(quick.Observe(sample, 0) is { Threshold: 2, Trigger: false }, sample.Process + " " + kind + " 开始计时");
    Check(!quick.Observe(sample, 1.999).Trigger, kind + " 两秒前不触发");
    var atLimit = quick.Observe(sample, 2);
    Check(atLimit.Kind == kind && atLimit.Trigger && atLimit.Audible == audible && atLimit.Strike == 1,
        kind + " 满两秒按类别触发");
    Check(!quick.Observe(sample, 2.25).Trigger, kind + " 后续采样不重复触发");
}

var longRules = new Rules { GameSeconds = 30, FeedSeconds = 45, VideoSeconds = 90 };
var e = new FocusEngine(longRules, "算出这对齿轮的传动比，写出推导");
Check(e.Observe(blank, 0) is { Kind: "unknown", Trigger: false }, "无前台");
Check(e.Observe(tutorial with { IdleSeconds = 600 }, 1).Kind == "study", "已知教程阅读");
Check(e.Observe(clip with { Title = "带轮传动比 - YouTube" }, 3).Kind == "study", "中文目标匹配");
Check(e.Observe(other with { Title = "原神新闻 YuanShen.exe" }, 4).Kind == "other", "标题含游戏名不计游戏");
Check(e.Observe(game with { Process = "YuanShenTool" }, 6).Kind == "other", "进程精确匹配");
Check(e.Observe(game, 10.4) is { Kind: "game", Dwell: 0 }, "初始计时");
Check(!e.Observe(game, 40.3).Trigger, "不足 30 秒");
e.Observe(blank, 41);
Check(e.Observe(game, 42).Dwell == 0, "前台丢失清零");
e.Observe(tutorial, 68);
Check(e.Observe(game, 69).Dwell == 0, "切回学习清零");
Check(e.Observe(game with { Title = "另一地图" }, 99) is { Dwell: 30, Trigger: true, Audible: true, Strike: 1 }, "游戏标题变化连续");
Check(e.Observe(game, 100) is { Trigger: false, Audible: false, Strike: 1 }, "提醒只触发一帧");
Check(!e.Observe(game, 118).Trigger, "首次追催前不重复");
Check(e.Observe(game, 119) is { Trigger: true, Strike: 2 }, "同一段第二次");
Check(e.Observe(game, 134) is { Trigger:true, Strike:3 }, "同一段第三次");
Check(e.Observe(game, 144) is { Trigger:true, Strike:4 }, "继续加强追催");

e = new FocusEngine(longRules, "");
Check(e.Observe(feed, 0).Threshold == 45, "娱乐自定义长阈值");
Check(e.Observe(feed with { Title = "抖音推荐 - 2" }, 44).Dwell == 44, "推荐页标题变化累计");
Check(e.Observe(feed, 46).Audible, "跨过阈值立即触发");
e.Interrupt();
Check(e.Observe(game, 127).Dwell == 0, "暂停不累计");
Check(e.Observe(game, 157) is {Trigger:true,Strike:1}, "换应用有独立首句");
Check(e.Observe(game, 346) is { Strike: 2, Trigger: true }, "停留后继续催促");
Check(e.Observe(feed, 350).Dwell == 0, "切换类别");
Check(e.Observe(feed with { Process = "chrome" }, 391).Dwell == 0, "不同前台进程");

e = new FocusEngine(longRules, "");
Check(e.Observe(clip, 0).Kind == "video", "模糊视频不直接归类分心");
Check(e.Observe(clip with { Title = "另一场直播" }, 88).Dwell == 0, "另一个视频重新计时");
e.Observe(clip, 90);
Check(e.Observe(clip, 180) is { Strike: 1, Trigger: true, Audible: false }, "模糊视频 90 秒仅文字");
Check(!e.Observe(clip, 490).Trigger, "模糊视频不重复");
Check(e.Observe(clip with { IdleSeconds = 180 }, 491) is { Kind: "idle", Dwell: 180, Trigger: true, Audible: false }, "静止只询问");
Check(!e.Observe(other with { IdleSeconds = 180 }, 493).Trigger, "静默跨窗口冷却");
e.Observe(game, 500);
Check(e.Observe(game, 530).Audible, "静默确认不影响语音");
Check(e.Observe(game with { IdleSeconds = 350 }, 900).Kind == "game", "游戏或手柄操作不因键鼠空闲而放行");

e = new FocusEngine(longRules, "");
e.Observe(game, 0);
Check(e.Observe(game, 30).Trigger, "待复核的游戏提醒");
e.DiscardTrigger();
e.DiscardTrigger();
e.Interrupt();
e.Observe(feed, 32);
Check(e.Observe(feed, 77) is { Trigger: true, Strike: 1 }, "撤销过期语音不会占用冷却");
e.ResetFeedback();
e.Observe(clip, 80);
Check(e.Observe(clip, 170).Trigger, "待复核的静默提示");
e.DiscardTrigger();
Check(e.Observe(clip, 171) is { Trigger: true, Strike: 1 }, "重新确认后仅触发一次");
e.Observe(game, 172);
e.DiscardTrigger();
Check(e.Observe(game, 202).Trigger, "文字提醒不影响游戏首句");

e = new FocusEngine(longRules, "");
e.Allow(clip, 1);
Check(e.Observe(clip, 2).Kind == "study", "单页放行");
Check(e.Observe(clip with { Title = "另一视频 - YouTube" }, 6).Kind == "video", "不放行整个站点");
Check(e.Observe(clip with { Process = "chrome" }, 7).Kind == "video", "不同进程同标题");
e.Interrupt();
Check(e.Observe(clip, 3000).Kind == "study", "长时放行与暂停");
e.Flag(clip, 3001);
Check(e.IsFlagged(clip, 3002) && !e.IsFlagged(tutorial, 3002), "分心标记单页");
Check(e.Observe(clip, 3003) is { Kind: "feed", Dwell: 0 }, "标记覆盖放行");
Check(e.Observe(clip, 3048).Audible, "主动标记分心可提醒");
e.Allow(clip, 3049);
Check(!e.IsFlagged(clip, 3050) && e.Observe(clip, 3050).Kind == "study", "放行覆盖分心");
e.Flag(tutorial, 3051);
Check(e.Observe(tutorial, 3052).Kind == "feed", "手动分心优先于学习关键词");
e.ClearAllows();
Check(!e.IsFlagged(tutorial, 3054) && e.Observe(clip, 3054).Kind == "video", "清空两类标记");
e.Allow(game, 3056);
Check(e.Observe(game, 3057).Kind == "study", "临时允许游戏实测");
var generic = new ActivitySample("msedge", "", 0);
e.Flag(generic, 4000);
Check(e.IsFlagged(generic, 4299) && !e.IsFlagged(generic, 4300), "无标题只标五分钟");
e.Allow(generic, 4300);
Check(e.Observe(generic, 4599).Kind == "study" && e.Observe(generic, 4600).Kind == "unknown", "无标题放行会过期");
e.Flag(blank, 5000);
Check(!e.IsFlagged(blank, 5001), "无进程不标记");

var settings = new Rules { Games = "  APP.EXE，Test\nPlay  ", Feeds = "自定义; Hello", Study = "讲座、读书", Videos = "看片", GameSeconds = 4, FeedSeconds = 10, VideoSeconds = 12, IdleSeconds = 14, CooldownSeconds = 20 };
e = new FocusEngine(settings, "复习Python，完成 2 道题");
settings.GameSeconds = 500;
Check(e.Observe(new("APP", "", 0), 0).Threshold == 4, "自定义进程忽略扩展名，配置快照");
Check(e.Observe(new("test.exe", "", 0), 1).Kind == "game", "中英文逗号");
Check(e.Observe(new("Play", "", 0), 2).Kind == "game", "换行");
Check(e.Observe(new("edge", "看片-读书", 0), 3).Kind == "study", "学习关键词优先");
Check(e.Observe(new("edge", "看片-PYTHON", 0), 4).Kind == "study", "中英目标");
Check(e.Observe(new("edge", "看片", 0), 5).Threshold == 12, "自定义模糊视频");
Check(e.Observe(new("edge", "hello", 0), 6).Threshold == 10, "分号与大小写");
Check(e.Observe(new("edge", "未识别", 14), 7).Kind == "idle", "自定义静止");
Check(!e.Observe(clip, 8).Reason.Contains(clip.Title), "理由不含标题");
ChatTests.Run(Check);
SiteTests.Run(Check);
ApplicationTests.Run(Check);
if(args is ["--rulebook",var file]) Rulebook.Export(file);
Console.WriteLine($"引擎测试通过 {passed} 项");
