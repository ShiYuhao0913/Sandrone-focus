using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;

namespace Atelier;

/// <summary>只匹配站点，不查询网络。规则不保留路径、查询串或用户浏览过的域名。</summary>
public static class SitePolicy
{
    public const string DefaultBlocked =
        "bilibili.com, b23.tv, bilibili.tv, douyin.com, kuaishou.com, tiktok.com, xiaohongshu.com, ixigua.com, " +
        "douyu.com, huya.com, twitch.tv, v.qq.com, iqiyi.com, youku.com, mgtv.com, netflix.com, disneyplus.com, " +
        "4399.com, 7k7k.com, poki.com, crazygames.com";

    // 搜索服务只放行指定主机，避免把同一公司旗下的娱乐子站一并放行。
    public const string DefaultAllowed =
        "www.baidu.com, baike.baidu.com, www.google.com, www.bing.com, cn.bing.com, scholar.google.com, " +
        "wikipedia.org, cnki.net, arxiv.org, icourse163.org, xuetangx.com, chaoxing.com, coursera.org, edx.org, khanacademy.org, " +
        "unity.com, unity.cn, unity3d.com, learn.microsoft.com, code.visualstudio.com, marketplace.visualstudio.com, " +
        "dotnet.microsoft.com, nuget.org, github.com, gitlab.com, gitee.com, stackoverflow.com, stackexchange.com, " +
        "developer.mozilla.org, w3.org, docs.python.org, pypi.org, npmjs.com, docs.docker.com, developer.android.com, " +
        "developer.apple.com, docs.nvidia.com, leetcode.cn, leetcode.com, blog.csdn.net, runoob.com, " +
        "developers.openai.com, platform.openai.com, chatgpt.com, chat.deepseek.com, " +
        "kdocs.cn, docs.qq.com, docs.google.com, drive.google.com, figma.com, notion.so, localhost, 127.0.0.1";

    public static IReadOnlyList<(string Host, string Name, string Purpose)> Sites { get; } =
    [
        ("bilibili.com", "哔哩哔哩（B 站）", "视频、直播和动态，学习时可报备"),
        ("b23.tv", "哔哩哔哩短链接", "跳转到 B 站内容"),
        ("bilibili.tv", "Bilibili 国际版", "动画和视频"),
        ("douyin.com", "抖音", "短视频和直播"),
        ("kuaishou.com", "快手", "短视频和直播"),
        ("tiktok.com", "TikTok", "短视频和直播"),
        ("xiaohongshu.com", "小红书", "图文和视频推荐"),
        ("ixigua.com", "西瓜视频", "视频推荐"),
        ("douyu.com", "斗鱼", "游戏和娱乐直播"),
        ("huya.com", "虎牙", "游戏和娱乐直播"),
        ("twitch.tv", "Twitch", "游戏和娱乐直播"),
        ("v.qq.com", "腾讯视频", "影视、综艺和视频"),
        ("iqiyi.com", "爱奇艺", "影视和综艺"),
        ("youku.com", "优酷", "影视和综艺"),
        ("mgtv.com", "芒果 TV", "影视和综艺"),
        ("netflix.com", "Netflix", "影视和剧集"),
        ("disneyplus.com", "Disney+", "影视和剧集"),
        ("4399.com", "4399", "在线游戏"),
        ("7k7k.com", "7k7k", "在线游戏"),
        ("poki.com", "Poki", "在线游戏"),
        ("crazygames.com", "CrazyGames", "在线游戏"),
        ("www.baidu.com", "百度搜索", "检索资料"),
        ("baike.baidu.com", "百度百科", "概念查询"),
        ("www.google.com", "Google 搜索", "检索资料"),
        ("www.bing.com", "必应", "检索资料"),
        ("cn.bing.com", "必应中文站", "检索资料"),
        ("scholar.google.com", "Google 学术搜索", "检索论文"),
        ("wikipedia.org", "维基百科", "百科资料"),
        ("cnki.net", "中国知网", "期刊和学术资源"),
        ("arxiv.org", "arXiv", "论文预印本"),
        ("icourse163.org", "中国大学 MOOC", "在线课程"),
        ("xuetangx.com", "学堂在线", "在线课程"),
        ("chaoxing.com", "超星", "学习通和课程资料"),
        ("coursera.org", "Coursera", "在线课程"),
        ("edx.org", "edX", "在线课程"),
        ("khanacademy.org", "可汗学院", "课程和练习"),
        ("unity.com", "Unity", "引擎学习、资源和开发讨论"),
        ("unity.cn", "Unity 中国", "中文引擎文档和开发资料"),
        ("unity3d.com", "Unity 引擎文档", "手册和脚本 API"),
        ("learn.microsoft.com", "Microsoft Learn", "微软开发文档和课程"),
        ("code.visualstudio.com", "Visual Studio Code", "编辑器文档"),
        ("marketplace.visualstudio.com", "Visual Studio Marketplace", "开发工具扩展"),
        ("dotnet.microsoft.com", ".NET", "开发平台、下载和指南"),
        ("nuget.org", "NuGet", ".NET 软件包"),
        ("github.com", "GitHub", "项目源码、问题和协作"),
        ("gitlab.com", "GitLab", "代码托管和持续集成"),
        ("gitee.com", "Gitee", "代码托管和协作"),
        ("stackoverflow.com", "Stack Overflow", "编程问答"),
        ("stackexchange.com", "Stack Exchange", "专业问答"),
        ("developer.mozilla.org", "MDN", "Web 开发文档"),
        ("w3.org", "W3C", "Web 规范"),
        ("docs.python.org", "Python 文档", "语言和标准库手册"),
        ("pypi.org", "PyPI", "Python 软件包"),
        ("npmjs.com", "npm", "JavaScript 软件包"),
        ("docs.docker.com", "Docker 文档", "容器开发指南"),
        ("developer.android.com", "Android Developers", "安卓开发资料"),
        ("developer.apple.com", "Apple Developer", "苹果平台开发资料"),
        ("docs.nvidia.com", "NVIDIA 文档", "图形和计算开发手册"),
        ("leetcode.cn", "力扣", "算法题和编程练习"),
        ("leetcode.com", "LeetCode", "算法题和编程练习"),
        ("blog.csdn.net", "CSDN 博客", "技术文章和问题排查"),
        ("runoob.com", "菜鸟教程", "编程教程"),
        ("developers.openai.com", "OpenAI 开发者文档", "Codex 和开发指南"),
        ("platform.openai.com", "OpenAI Platform", "开发平台和 API 资料"),
        ("chatgpt.com", "ChatGPT", "开发辅助和资料整理"),
        ("chat.deepseek.com", "DeepSeek", "开发辅助和资料整理"),
        ("kdocs.cn", "金山文档", "WPS 在线文档和表格"),
        ("docs.qq.com", "腾讯文档", "在线办公和协作"),
        ("docs.google.com", "Google 文档", "在线文档、表格和演示"),
        ("drive.google.com", "Google 云端硬盘", "文件管理和协作"),
        ("figma.com", "Figma", "界面设计和原型"),
        ("notion.so", "Notion", "笔记和项目管理"),
        ("localhost", "本机开发服务", "本机项目调试和预览"),
        ("127.0.0.1", "本机回环地址", "本机项目调试和预览")
    ];

    private static readonly IdnMapping Idn = new() { UseStd3AsciiRules = true };
    private static readonly HashSet<string> Allowed = Parse(DefaultAllowed);
    private static readonly HashSet<string> Blocked = Parse(DefaultBlocked);

    /// <summary>接受主机或 HTTP(S) 地址。保留 www，避免扩大用户指定的放行范围。</summary>
    public static string NormalizeHost(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "";
        var text = value.Trim();
        if (text.Any(char.IsControl) || text.Contains('\\')) return "";
        bool url = text.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                   text.StartsWith("http://", StringComparison.OrdinalIgnoreCase);
        if (!url && IPAddress.TryParse(text, out var rawIp) && rawIp.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6)
            return rawIp.ToString();
        if (!url) text = "https://" + text;
        int start = text.IndexOf("://", StringComparison.Ordinal) + 3;
        int end = text.IndexOfAny(['/', '?', '#'], start);
        var authority = text[start..(end < 0 ? text.Length : end)];
        if (authority.Length is 0 or > 512 || authority.Any(char.IsWhiteSpace) ||
            authority.IndexOfAny(['@', '%', '*']) >= 0 || authority.EndsWith(':')) return "";
        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri) ||
            uri.HostNameType is not (UriHostNameType.Dns or UriHostNameType.IPv4 or UriHostNameType.IPv6)) return "";
        if (uri.HostNameType == UriHostNameType.IPv6) return uri.Host.Trim('[', ']');
        // 不接受被 Uri 自动补全的缩写或八进制 IPv4 地址。
        var host = authority.Split(':')[0];
        if (uri.HostNameType == UriHostNameType.IPv4) return host == uri.Host ? uri.Host : "";
        try
        {
            var ascii = Idn.GetAscii(host).ToLowerInvariant();
            if (ascii.EndsWith('.')) ascii = ascii[..^1];
            if (ascii == "localhost") return ascii;
            if (ascii.Length is 0 or > 253 || !ascii.Contains('.') || ascii.EndsWith('.') ||
                Uri.CheckHostName(ascii) != UriHostNameType.Dns || ascii[(ascii.LastIndexOf('.') + 1)..].All(char.IsDigit))
                return "";
            if (ascii.Contains("xn--", StringComparison.Ordinal)) _ = Idn.GetUnicode(ascii);
            return ascii;
        }
        catch (ArgumentException) { return ""; }
    }

    public static bool IsMatch(string host, string domain)
    {
        string name = NormalizeHost(host), rule = NormalizeHost(domain);
        return rule.Length != 0 && (name == rule || (!IPAddress.TryParse(rule, out _) &&
            name.EndsWith("." + rule, StringComparison.Ordinal)));
    }

    private static HashSet<string> Parse(string? value) =>
        (value ?? "").Split([',', '，', '、', ';', '；', '\r', '\n'],
            StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(NormalizeHost).Where(x => x.Length != 0).ToHashSet(StringComparer.Ordinal);

    /// <summary>从完整主机逐级去掉左侧标签。更具体的规则优先，同级冲突时黑名单优先。</summary>
    public static string Match(string host, string allowed, string blocked)
    {
        string name = NormalizeHost(host);
        if (name.Length == 0) return "unknown";
        var deny = blocked == DefaultBlocked ? Blocked : Parse(blocked);
        var permit = allowed == DefaultAllowed ? Allowed : Parse(allowed);
        while (true)
        {
            if (deny.Contains(name)) return "block";
            if (permit.Contains(name)) return "allow";
            int dot = name.IndexOf('.');
            if (dot < 0 || IPAddress.TryParse(name, out _)) return "unknown";
            name = name[(dot + 1)..];
        }
    }

    private static readonly Regex BrowserSuffix = new(
        @"\s+[-–—|]\s+(?:(?:个人|工作|学校|个人资料\s*\d*|Profile\s*\d+|Personal|Work)\s+[-–—|]\s+)?(?:Google Chrome|Microsoft Edge|Mozilla Firefox|Firefox|Chromium|Brave|Opera|Vivaldi|Arc|360安全浏览器|360极速浏览器|QQ浏览器|夸克浏览器|搜狗高速浏览器)(?:\s*[(（]?(?:InPrivate|Incognito|隐身模式|无痕式窗口|隐私浏览)[)）]?)?$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    private static readonly Regex ExtraTabs = new(
        @"(?:\s*(?:和其他|和另外|等)\s*\d+\s*个(?:页面|标签页|选项卡)|\s+and\s+\d+\s+(?:more|other)\s+(?:tabs?|pages?))$",
        RegexOptions.IgnoreCase|RegexOptions.CultureInvariant|RegexOptions.NonBacktracking);
    private static readonly Regex BiliBrand = new(
        @"(?:^|[_|｜\-–—·])\s*哔哩哔哩[_\- ]bilibili(?:\s*[-–—]\s*[^|｜\r\n]{1,50})?$",
        RegexOptions.IgnoreCase|RegexOptions.CultureInvariant|RegexOptions.NonBacktracking);

    private static readonly Dictionary<string,string> Brands = new(StringComparer.OrdinalIgnoreCase)
    {
        ["哔哩哔哩"] = "bilibili.com", ["bilibili"] = "bilibili.com", ["B站"] = "bilibili.com",
        ["B 站"] = "bilibili.com", ["哔哩哔哩直播"] = "live.bilibili.com", ["哔哩哔哩漫画"] = "manga.bilibili.com",
        ["抖音"] = "douyin.com", ["快手"] = "kuaishou.com", ["TikTok"] = "tiktok.com",
        ["小红书"] = "xiaohongshu.com", ["西瓜视频"] = "ixigua.com", ["斗鱼"] = "douyu.com",
        ["斗鱼直播"] = "douyu.com", ["虎牙直播"] = "huya.com", ["Twitch"] = "twitch.tv",
        ["腾讯视频"] = "v.qq.com", ["爱奇艺"] = "iqiyi.com", ["优酷"] = "youku.com", ["芒果TV"] = "mgtv.com",
        ["Netflix"] = "netflix.com", ["Disney+"] = "disneyplus.com", ["4399小游戏"] = "4399.com",
        ["7k7k小游戏"] = "7k7k.com", ["Poki"] = "poki.com", ["CrazyGames"] = "crazygames.com",
        ["百度搜索"] = "www.baidu.com", ["百度一下，你就知道"] = "www.baidu.com", ["百度百科"] = "baike.baidu.com",
        ["Google 搜索"] = "www.google.com", ["Google Search"] = "www.google.com", ["必应"] = "www.bing.com",
        ["Bing"] = "www.bing.com", ["Google 学术搜索"] = "scholar.google.com", ["Google Scholar"] = "scholar.google.com",
        ["Wikipedia"] = "wikipedia.org", ["维基百科，自由的百科全书"] = "wikipedia.org", ["中国知网"] = "cnki.net",
        ["中国大学MOOC"] = "icourse163.org", ["学堂在线"] = "xuetangx.com", ["Coursera"] = "coursera.org",
        ["Unity Learn"] = "learn.unity.com", ["Unity Documentation"] = "docs.unity.com",
        ["Microsoft Learn"] = "learn.microsoft.com", ["Visual Studio Code"] = "code.visualstudio.com",
        ["GitHub"] = "github.com", ["GitLab"] = "gitlab.com", ["Gitee"] = "gitee.com",
        ["Stack Overflow"] = "stackoverflow.com", ["MDN"] = "developer.mozilla.org",
        ["Docker Docs"] = "docs.docker.com", ["LeetCode"] = "leetcode.com", ["力扣"] = "leetcode.cn",
        ["CSDN博客"] = "blog.csdn.net", ["菜鸟教程"] = "runoob.com", ["ChatGPT"] = "chatgpt.com",
        ["DeepSeek"] = "chat.deepseek.com", ["金山文档"] = "kdocs.cn", ["腾讯文档"] = "docs.qq.com",
        ["Google Docs"] = "docs.google.com", ["Google 文档"] = "docs.google.com", ["Figma"] = "figma.com",
        ["Notion"] = "notion.so", ["YouTube"] = "youtube.com", ["知乎"] = "zhihu.com", ["微博"] = "weibo.com"
    };

    /// <summary>仅在地址不可用时使用。优先识别最右侧站名，避免把搜索词和文档名当成所在网站。</summary>
    public static string InferHost(string title)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Length > 1024) return "";
        var page = BrowserSuffix.Replace(title.Replace("\u200b", "").Trim(), "").Trim();
        page=ExtraTabs.Replace(page,"").Trim();
        if (Brands.TryGetValue(page, out var direct)) return direct;
        // 部分无标题页面仅显示域名。需要完全匹配已知站点，不能取正文中的任意链接。
        if (page.Contains('.') && page.IndexOfAny(['/', '?', '#', ':', ' ']) < 0)
        {
            string host = NormalizeHost(page);
            if (host.Length > 0 && (Allowed.Contains(host) || Blocked.Contains(host) ||
                (host.StartsWith("www.", StringComparison.Ordinal) &&
                 (Allowed.Contains(host[4..]) || Blocked.Contains(host[4..]))))) return host;
        }
        int separator = page.LastIndexOfAny(['-', '–', '—', '|', '｜', '_', '·', '•']);
        if (separator >= 0 && Brands.TryGetValue(page[(separator+1)..].Trim(), out var suffix)) return suffix;
        if(BiliBrand.IsMatch(page) && !page.Contains("搜索") && !page.Contains("Search",StringComparison.OrdinalIgnoreCase))
            return "bilibili.com";
        if(page.StartsWith("哔哩哔哩直播 - 二次元") || page.StartsWith("哔哩哔哩直播 - 直播"))return "live.bilibili.com";
        if (page is "抖音 - 记录美好生活" or "抖音推荐" || page.StartsWith("抖音推荐 - ") || page.StartsWith("抖音推荐 · ")) return "douyin.com";
        if (page is "TikTok - Make Your Day") return "tiktok.com";
        if (page is "小红书 - 你的生活兴趣社区") return "xiaohongshu.com";
        if (page.StartsWith("哔哩哔哩直播，", StringComparison.Ordinal)) return "live.bilibili.com";
        if (page.StartsWith("Unity - Manual:", StringComparison.OrdinalIgnoreCase) ||
            page.StartsWith("Unity - Scripting API:", StringComparison.OrdinalIgnoreCase)) return "docs.unity3d.com";
        if (page.StartsWith("GitHub - ", StringComparison.OrdinalIgnoreCase) && page.Contains('/')) return "github.com";
        if (separator > 0 && page[..separator].Trim().Equals("哔哩哔哩", StringComparison.Ordinal) &&
            !page.Contains("搜索") && !page.Contains("文档") && !page.Contains('.') &&
            !page.Contains("Search", StringComparison.OrdinalIgnoreCase) && !page.Contains("WPS", StringComparison.OrdinalIgnoreCase))
            return "bilibili.com";
        return "";
    }
}
