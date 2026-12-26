using Atelier;

// 仅使用固定的虚构样本，不读取桌面。
internal static class ChatTests
{
    private static readonly ActivitySample WeChat = new("Weixin.exe", "微信", 0);
    private static readonly ActivitySample Feishu = new("Feishu", "消息 - 飞书", 0);
    private static readonly ActivitySample Editor = new("Code", "Test - Visual Studio Code", 0);

    private static Decision Until(FocusEngine engine, ActivitySample sample, int start, int end)
    {
        var d = engine.Observe(sample, start);
        for (int t = start + 2; t <= end; t += 2) d = engine.Observe(sample, t);
        return d;
    }

    private static FocusEngine TwoVisits()
    {
        var e = new FocusEngine(new Rules { ReadChatText = true, ChatSeconds = 60 }, "");
        Until(e, WeChat, 0, 10);
        Until(e, Editor, 12, 16);
        Until(e, WeChat, 18, 28);
        return e;
    }

    public static void Run(Action<bool,string> check)
    {
        var rules = new Rules();
        check(rules is { WatchChats: true, ReadChatText: false, ChatSeconds: 2 }, "默认只监督聊天停留两秒");
        foreach (string name in new[]{ "Weixin.exe", " WECHAT ", "Feishu", "lark.EXE" })
            check(ChatRules.IsClient(name), "聊天进程 " + name);
        foreach (string name in new[]{ "WeChatAppEx", "WeCom.exe", "Teams", "LarkHelper", "chrome" })
            check(!ChatRules.IsConversation(name, "微信 - 消息"), "不误识别 " + name);
        foreach (string t in new[]{ "日历 - 飞书", "项目 - 飞书云文档", "飞书会议", "Lark | Calendar", "资料 · 多维表格", "视频会议", "通讯录" })
            check(!ChatRules.IsConversation("Feishu", t), "独立工具 " + t);
        foreach (string t in new[]{ "飞书", "项目会议沟通群", "排期与文档", "需求群 - 飞书", "日历发布", "课程讨论" })
            check(ChatRules.IsConversation("Feishu", t), "含工作词的普通聊天 " + t);

        ChatHint Analyze(params string[] messages) => ChatRules.Analyze(messages, "完成风力发电机设计", rules.WorkTerms);
        check(Analyze("项目排期明天再确认") == ChatHint.Work, "默认工作关键词");
        check(Analyze("发电机尺寸有变化吗") == ChatHint.Work, "明确目标词");
        check(Analyze("晚上来开黑吗") == ChatHint.Social, "明显闲聊");
        check(Analyze("哈哈哈", "这个表情包太好笑了") == ChatHint.Social, "多条闲聊线索");
        check(Analyze("收到", "好的", "哈哈") == ChatHint.Unknown, "微弱信号不推断");
        check(Analyze("发电机尺寸", "追剧吗") == ChatHint.Unknown, "跨消息混合");
        check(Analyze("开会后打游戏吗") == ChatHint.Unknown, "同一句中工作与闲聊混合");
        check(Analyze() == ChatHint.Unknown, "空消息");
        check(ChatRules.Analyze(["这里要加垫片"], "", "图号，垫片") == ChatHint.Work, "自定义工作词");
        check(ChatRules.Analyze(["Spring"], "", "PR") == ChatHint.Unknown, "英文片段不误判");
        check(ChatRules.Analyze(["pr 已提交"], "", "PR") == ChatHint.Work, "独立英文词忽略大小写");

        var social = WeChat with { Chat = ChatHint.Social };
        var work = Feishu with { Chat = ChatHint.Work };
        var quick = new FocusEngine(new Rules { ReadChatText = true }, "");
        check(Until(quick, work, 0, 2) is { Kind: "study", Trigger: false }, "工作沟通两秒后仍放行");
        quick.Observe(social, 3);
        check(!quick.Observe(social, 4.999).Trigger, "明确闲聊不足两秒不提醒");
        check(quick.Observe(social, 5) is { Kind: "chat", Trigger: true, Audible: true }, "明确闲聊满两秒语音提醒");
        rules.ChatSeconds = 60;
        var e = new FocusEngine(rules, "项目排期");
        check(e.Observe(WeChat with { Chat = ChatHint.Work }, 0).Kind == "chatcheck", "关闭正文读取时忽略工作信号");
        check(e.Observe(social with { Title = "项目排期 - 教程" }, 2).Kind == "chatcheck", "标题不直接放行，忽略闲聊信号");
        check(Until(e, social, 4, 58) is { Trigger: false, Dwell: 58 }, "通用标题变化不停表");
        check(e.Observe(social, 60) is { Kind: "chatcheck", Trigger: true, Audible: false, Dwell: 60 }, "一分钟未知聊天只确认");
        check(!Until(e, social, 62, 362).Trigger, "未知聊天同段不重复");
        check(e.Observe(Feishu with { Title = "飞书会议" }, 364).Kind == "study", "独立会议不按聊天处理");
        e = new FocusEngine(new Rules { WatchChats = false, ReadChatText = true }, "");
        check(Until(e, social, 0, 60) is { Kind: "other", Trigger: false }, "关闭聊天监督");

        var enabled = new Rules { ReadChatText = true, ChatSeconds = 8, CooldownSeconds = 10, RepeatSeconds=10 };
        e = new FocusEngine(enabled, "");
        check(Until(e, work, 0, 8).Kind == "study", "有工作信号不打扰");
        check(e.Observe(work with { IdleSeconds = 600 }, 10).Kind == "study", "查看工作资料");
        check(Until(e, social, 12, 20) is { Kind: "chat", Trigger: true, Audible: true }, "持续闲聊语音");
        e.DiscardTrigger();
        check(e.Observe(social, 22) is { Trigger: true, Strike: 1 }, "撤回过期语音不占冷却");
        check(!Until(e, social, 24, 30).Trigger, "聊天语音冷却");
        check(e.Observe(social, 32) is { Trigger: true, Strike: 2 }, "持续闲聊第二次");
        check(Until(e, social, 34, 40) is { Trigger:true, Strike:3 }, "持续闲聊继续追催");
        check(e.Observe(social with { IdleSeconds = 180 }, 44) is { Kind: "chat", Audible: false }, "明确闲聊保持追催计时");
        e.Allow(social, 46);
        check(e.HasChatMark(social, 47) && e.Observe(social, 48).Kind == "study", "工作标记阻止正文采样与提醒");
        check(!e.HasChatMark(Feishu, 50), "不同聊天软件不共用标记");
        check(!e.HasChatMark(social, 346) && e.Observe(social, 346).Kind == "chat", "工作标记五分钟过期");
        e.Flag(work, 348);
        check(e.HasChatMark(work, 350) && e.Observe(work, 350).Kind == "chat", "手动闲聊覆盖正文判断");
        e.ClearAllows();
        check(!e.HasChatMark(work, 352) && e.Observe(work, 352).Kind == "study", "清除手动标记");
        e = new FocusEngine(rules, "");
        e.Flag(WeChat, 0);
        check(Until(e, WeChat, 0, 60).Audible, "不读正文时也可主动标注闲聊");
        check(!e.HasChatMark(WeChat, 300), "通用聊天窗口不会永久标为闲聊");

        e = TwoVisits();
        Until(e, Editor, 30, 34);
        check(!Until(e, WeChat, 36, 44).Trigger, "三次累计不足半分钟");
        check(e.Observe(WeChat, 46) is { Kind: "chatcheck", Dwell: 30, Threshold: 30, Trigger: true, Audible: false }, "三次回访提前静默询问");
        check(!e.Observe(WeChat, 48).Trigger, "第三次回访不重复触发");
        e = TwoVisits();
        e.Observe(Editor, 30);
        check(!Until(e, WeChat, 32, 42).Trigger, "暂离两秒不算新回访");
        e = TwoVisits();
        Until(e, Feishu, 30, 34);
        check(!Until(e, WeChat, 36, 40).Trigger, "第三次切回不足六秒");
        e = TwoVisits();
        check(Until(e, Feishu, 30, 40).Trigger, "跨客户端累计未知聊天");
        e = TwoVisits();
        Until(e, Editor, 30, 184);
        check(!Until(e, WeChat, 186, 196).Trigger, "三分钟外的旧记录失效");
        e = TwoVisits();
        Until(e, Editor, 30, 34);
        check(!Until(e, WeChat, 60, 70).Trigger, "长时间漏采不拼接旧记录");
        e = TwoVisits();
        e.Observe(work, 30);
        Until(e, Editor, 32, 36);
        check(!Until(e, WeChat, 38, 48).Trigger, "工作沟通清空回访");
        e = TwoVisits();
        e.Allow(Feishu, 30);
        Until(e, Editor, 32, 36);
        check(!Until(e, WeChat, 38, 48).Trigger, "主动放行清空回访");
        e = TwoVisits();
        e.Interrupt();
        Until(e, Editor, 30, 34);
        check(!Until(e, WeChat, 36, 46).Trigger, "暂停和休息清空回访");
        e = TwoVisits();
        e.Observe(new ActivitySample("", "", 0), 30);
        Until(e, Editor, 32, 36);
        check(!Until(e, WeChat, 38, 48).Trigger, "空前台不形成回访");
    }
}
