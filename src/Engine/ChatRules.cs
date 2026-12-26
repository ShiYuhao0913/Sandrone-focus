using System.Text.RegularExpressions;

namespace Atelier;

public enum ChatHint { Unknown, Work, Social }

/// <summary>仅处理调用方提供的窗口标识及当前可见短句。消息不进入活动样本或历史。</summary>
public static class ChatRules
{
    public const string DefaultWorkTerms =
        "项目, 需求, 进度, 方案, 排期, 交付, 验收, 评审, 报价, 合同, 客户, 采购, 报销, 发票, 审批, 预算, 报表, 周报, 会议, 开会, 文档, 课件, 论文, 作业, 代码, 接口, 部署, 上线, 测试环境, 图纸, 工单, bug, deadline, pull request";

    public static bool IsClient(string process)
    {
        var name = (process ?? "").Trim().ToLowerInvariant();
        if (name.EndsWith(".exe", StringComparison.Ordinal)) name = name[..^4];
        return name is "weixin" or "wechat" or "feishu" or "lark";
    }

    private static readonly HashSet<string> Tools = new(StringComparer.OrdinalIgnoreCase)
    {
        "云文档", "飞书云文档", "文档", "飞书文档", "飞书表格", "多维表格", "电子表格",
        "日历", "飞书日历", "会议", "视频会议", "飞书会议", "会议室", "妙记", "飞书妙记",
        "工作台", "通讯录", "知识库", "邮件", "邮箱", "审批", "设置", "登录", "文件传输助手",
        "微信读书", "微信支付", "微信登录", "微信小程序", "朋友圈", "视频号", "看一看",
        "Docs", "Lark Docs", "Calendar", "Lark Calendar", "Meetings", "Lark Meetings", "Minutes",
        "Contacts", "Mail", "Settings", "File Transfer", "Sign in"
    };

    public static bool WorkTool(string title) =>
        (title??"").Split(['-', '—', '–', '|', '｜', '·'],StringSplitOptions.TrimEntries).Any(s=>
            Tools.Contains(s) && s is not ("设置" or "登录" or "通讯录" or "文件传输助手" or "微信支付" or "微信登录" or
            "微信小程序" or "朋友圈" or "视频号" or "看一看") && s.ToLowerInvariant() is not ("settings" or "sign in" or "contacts" or "file transfer"));

    public static bool IsConversation(string process, string title)
    {
        if (!IsClient(process)) return false;
        // 工具名称必须是独立的标题段。“周三会议讨论群”“文档修改”仍按聊天处理。
        foreach (var section in (title ?? "").Split(['-', '—', '–', '|', '｜', '·'],
                     StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            if (Tools.Contains(section)) return false;
        return true;
    }

    private static readonly string[] Social =
    [
        "开黑", "打游戏", "玩游戏", "来一局", "开一局", "再来一把", "开一把", "上号吗", "约饭",
        "晚上吃啥", "中午吃啥", "晚上吃什么", "周末去哪", "出去玩", "出来玩", "追剧", "看电影",
        "刷视频", "刷短视频", "聊八卦", "摸鱼", "发个表情包", "去逛街", "玩一把"
    ];

    private static readonly string[] Casual = ["哈哈", "笑死", "吃瓜", "太好笑", "表情包", "好好玩", "八卦"];

    private static bool Contains(string text, string word)
    {
        // 英文只匹配独立词，避免 PR 命中 spring 之类的误判。用户词表只做字面匹配。
        if (!char.IsAsciiLetterOrDigit(word[0])) return text.Contains(word, StringComparison.OrdinalIgnoreCase);
        for (int start = 0; start < text.Length;)
        {
            int i = text.IndexOf(word, start, StringComparison.OrdinalIgnoreCase);
            if (i < 0) break;
            int end = i + word.Length;
            if ((i == 0 || !char.IsAsciiLetterOrDigit(text[i - 1])) &&
                (end == text.Length || !char.IsAsciiLetterOrDigit(text[end]))) return true;
            start = i + 1;
        }
        return false;
    }

    private static IEnumerable<string> GoalWords(string goal)
    {
        // 去掉常见的时间、动作词。中文要求有明确的主题重合。
        var subject = Regex.Replace(goal, "今天|明天|上午|下午|晚上|完成|整理|学习|本轮|复习|准备|继续|写完|阅读|这次|一个", " ");
        foreach (Match m in Regex.Matches(subject, @"[\u3400-\u9fff]{2,}|[a-zA-Z][a-zA-Z0-9+#]{2,}"))
        {
            var term = m.Value;
            if (term[0] < 128 || term.Length == 2) yield return term;
            else for (int i = 0; i + 3 <= term.Length; i++) yield return term.Substring(i, 3);
        }
    }

    public static ChatHint Analyze(IEnumerable<string> lines, string goal, string workTerms)
    {
        if (lines is null) return ChatHint.Unknown;
        var terms = FocusEngine.Split(workTerms).Concat(GoalWords(goal ?? "")).ToArray();
        bool work = false, social = false;
        int casualLines = 0;
        foreach (var line in lines.Take(10))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            if (line.Length > 512) return ChatHint.Unknown;
            work |= terms.Any(word => Contains(line, word));
            if (Casual.Any(line.Contains)) casualLines++;
            social |= Social.Any(line.Contains) || casualLines >= 2;
            if (work && social) return ChatHint.Unknown;
        }
        return work ? ChatHint.Work : social ? ChatHint.Social : ChatHint.Unknown;
    }
}

/// <summary>只存时间和应用名。当前聊天与前两段均有六秒以上的实际采样才考虑提前静默询问。</summary>
internal sealed class ChatVisits
{
    private sealed record Visit(string Client, double Start, double End, double? Left = null);
    private readonly List<Visit> visits = [];

    public void Clear() => visits.Clear();

    public int Observe(string? unknownClient, double entered, double now)
    {
        double from = now - 180;
        visits.RemoveAll(v => v.End <= from);
        var last = visits.LastOrDefault();
        if (last != null && last.Left == null && (unknownClient == null || entered != last.Start))
            last = visits[^1] = last with { Left = now };
        if (unknownClient == null || now - entered < 6) return 0;
        // 一瞬间掠过别的窗口又回来，不把间隙算作聊天时长，也不新增一次回访。
        if (last != null && (entered == last.Start ||
                (last.Client == unknownClient && last.Left is double left && entered - left < 6)))
            visits.RemoveAt(visits.Count - 1);
        visits.Add(new(unknownClient, entered, now));
        if (visits.Count < 3) return 0;
        int count = 0;
        double total = 0;
        foreach (var v in visits)
        {
            double duration = v.End - Math.Max(v.Start, from);
            if (duration < 6) continue;
            count++;
            total += duration;
        }
        return count >= 3 ? (int)total : 0;
    }
}
