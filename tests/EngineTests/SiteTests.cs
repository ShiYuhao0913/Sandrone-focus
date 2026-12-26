using Atelier;

// 输入均为固定字符串，不查询真实浏览器或 DNS。
internal static class SiteTests
{
    public static void Run(Action<bool,string> check)
    {
        static string Default(string host) =>
            SitePolicy.Match(host, SitePolicy.DefaultAllowed, SitePolicy.DefaultBlocked);
        var allowed = SitePolicy.DefaultAllowed.Split(',', StringSplitOptions.TrimEntries);
        var blocked = SitePolicy.DefaultBlocked.Split(',', StringSplitOptions.TrimEntries);
        var catalog = SitePolicy.Sites;
        check(catalog.Count == allowed.Length + blocked.Length &&
              catalog.Select(x => x.Host).Distinct().Count() == catalog.Count &&
              catalog.All(x => x.Host == SitePolicy.NormalizeHost(x.Host) && x.Name.Length > 0 && x.Purpose.Length > 0) &&
              allowed.Concat(blocked).ToHashSet().SetEquals(catalog.Select(x => x.Host)),
              "文档与网站清单一一对应");
        check(allowed.All(x => Default(x) == "allow") && blocked.All(x => Default(x) == "block"),
              "默认黑白名单没有冲突");
        check(SitePolicy.NormalizeHost("  hTTps://VIDEO.BiliBili.Com.:443/path?id=1#f  ") == "video.bilibili.com",
              "只保留规范化主机");
        check(SitePolicy.NormalizeHost("docs.example.org:80/a?key=42") == "docs.example.org", "无协议的带端口地址");
        check(SitePolicy.NormalizeHost("例子。中国") == "xn--fsqu00a.xn--fiqs8s", "国际化主机规范化");
        check(SitePolicy.IsMatch("https://a.例子.中国/知乎", "xn--fsqu00a.xn--fiqs8s"), "国际化子域匹配");
        check(SitePolicy.IsMatch("[::1]:8080", "::1"), "IPv6 端口");
        check(Default("http://localhost:5173/app") == "allow" && Default("127.0.0.1:9999") == "allow",
              "本机调试服务");
        foreach (string invalid in new[] { "", "  ", "https://", "file:///C:/a", "chrome://settings", "ftp://example.com",
                 "user@bilibili.com", "https://bilibili.com@other.test/", "bilibili com", "com", "*.github.com", "a..b.com",
                 "-bad.com", "bad-.com", "bad_test.com", "a.b:65536", "localhost:", "x.com\\z", "bili\nbili.com" })
            check(SitePolicy.NormalizeHost(invalid) == "" && Default(invalid) == "unknown", "拒绝无效主机 " + invalid);
        foreach (string host in new[] { "bilibili.com", "WWW.BILIBILI.COM", "live.bilibili.com", "b23.tv/abc",
                 "https://space.bilibili.com/123", "www.douyin.com", "huya.com", "v.qq.com" })
            check(Default(host) == "block", "默认娱乐站 " + host);
        foreach (string host in new[] { "github.com", "docs.unity3d.com", "learn.unity.com", "docs.qq.com",
                 "www.baidu.com", "developer.mozilla.org", "www.google.com" })
            check(Default(host) == "allow", "默认资料站 " + host);
        foreach (string host in new[] { "notbilibili.com", "bilibili.com.fake.site", "qq.com", "tieba.baidu.com",
                 "unknown.org/?q=bilibili.com", "https://other.org/github.com", "youtube.com" })
            check(Default(host) == "unknown", "不扩大域名范围 " + host);
        check(!SitePolicy.IsMatch("evilgithub.com", "github.com") && !SitePolicy.IsMatch("", ""),
              "拒绝相似名称和空站点");
        check(SitePolicy.IsMatch("https://www.bilibili.com/video/test", "bilibili.com"), "报备覆盖子域");
        check(SitePolicy.Match("a.b.c.test", "a.b.c.test", "c.test, b.c.test") == "allow", "具体白名单优先");
        check(SitePolicy.Match("a.b.c.test", "c.test", "b.c.test") == "block", "具体黑名单优先");
        check(SitePolicy.Match("a.b.c.test", "b.c.test", "B.C.TEST.") == "block", "同域冲突黑名单优先");
        check(SitePolicy.Match("git.test", "foo.test，bar.test\ngit.test", "") == "allow", "多行用户配置");
        check(SitePolicy.Match("bilibili.com", "", "") == "unknown", "删除默认配置后按新清单判断");
        check(SitePolicy.InferHost("www.bilibili.com - Google Chrome（无痕式窗口）") == "www.bilibili.com",
              "仅有明确完整域名的标签页");
        foreach (string title in new[] { "哔哩哔哩", "B站", "哔哩哔哩 (゜-゜)つロ 干杯~-bilibili",
                 "Unity 教程_哔哩哔哩_bilibili - 个人 - Microsoft Edge", "简明 C# 教程 - 哔哩哔哩 - Google Chrome",
                 "哔哩哔哩 - 夏夜", "Unity 教程 - BILIBILI — Mozilla Firefox",
                 "欢乐演示_哔哩哔哩_bilibili 和其他 2 个页面 - 个人 - Microsoft Edge",
                 "首页_哔哩哔哩_bilibili - 自定义配置名 - Microsoft Edge" })
            check(SitePolicy.InferHost(title) == "bilibili.com", "B 站标题 " + title);
        check(SitePolicy.InferHost("哔哩哔哩直播 - 二次元弹幕直播平台 - Google Chrome")=="live.bilibili.com","直播主页");
        foreach (string title in new[] { "B站教程 - 百度搜索 - Google Chrome", "哔哩哔哩 - Google 搜索", "哔哩哔哩 - 腾讯文档",
                 "B站视频整理 - GitHub", "Unity - Scripting API: Transform", "Physics | Microsoft Learn" })
            check(Default(SitePolicy.InferHost(title)) == "allow", "识别外围网站 " + title);
        foreach (string title in new[] { "", "B站数据分析报告.docx - WPS", "怎么使用 bilibili", "哔哩哔哩 - 搜索", "哔哩哔哩开发工具",
                 "B站流量趋势图", "bilibili.com/example", "哔哩哔哩 - 课件.pptx", "哔哩哔哩 - Search", "我常用的几个站点，包括 GitHub" })
            check(SitePolicy.InferHost(title) == "", "不把普通提及当作站名 " + title);
    }
}
