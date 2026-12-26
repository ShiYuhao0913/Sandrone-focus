using System.Text;
using Atelier;

internal static class Rulebook
{
    private static string Cell(string s)=>s.Replace("|","\\|").Replace("\r"," ").Replace("\n"," ").Replace("；","，");
    internal static void Export(string file)
    {
        var sb=new StringBuilder();
        void Line(string text="")=>sb.AppendLine(text);
        var catalog=Applications.Catalog;
        var sites=SitePolicy.Sites;
        var defaults=new Rules();
        string Policy(string host)=>SitePolicy.Match(host,defaults.AllowedSites,defaults.BlockedSites);
        Line("# 工坊自习室 · 应用与网站判断手册");
        Line();
        Line($"本版有 **{catalog.Count} 条应用映射，覆盖 {Applications.AliasCount} 个进程名**。不同版本的应用可能使用不同的进程名。网站分为 {sites.Count(x=>Policy(x.Host)=="block")} 个默认分心域名和 {sites.Count(x=>Policy(x.Host)=="allow")} 个工作学习域名。");
        Line();
        Line("这份表由实际打包的规则生成，列出出厂值。「应用与网站」里保存的个人修改优先生效，不会改写此文件。可用 Ctrl + F 搜索进程名、显示名或域名。参见[使用说明](使用说明.md)。");
        Line();
        Line("## 如何判断");
        Line();
        Line("1. 只在自习进行中，约每 0.25 秒检查前台。任务栏、桌面、凭据窗口、自习室自身和无法访问的窗口不累计分心时间。暂停、休息、锁屏时停止，后台开着的应用不参与判断。");
        Line("2. 本轮手动标记优先。报备此页只匹配应用、站点和标题，通用标题及聊天标记限 5 分钟。整站报备覆盖所填域名及其子域，10 分钟、25 分钟或本轮有效。手动标为分心的单页仍按分心处理。");
        Line("3. 应用按不区分大小写的实际进程名匹配。先看个人修正，再看本机产品名、安装目录特征、WPS 组件和下方映射。浏览器和聊天应用单独管理。共享宿主只在识别到明确线索时细分。");
        Line("4. 浏览器尝试通过 Windows 辅助功能读取未编辑的地址栏。读不到域名时仅从标题里的独立站名、固定后缀等推断。实际域名高于标题，更具体子域高于上级域，同域冲突时黑名单优先。黑名单高于学习关键词和本轮目标。名单只决定是否提醒，不拦截网络访问。");
        Line("5. 工作软件、白名单和已报备资料不主动催促。游戏、娱乐应用、网站黑名单和娱乐推荐流默认连续 2 秒提醒。普通网页不一概判为分心。未命中名单时再参考学习关键词、本轮目标和娱乐特征。用途不明的媒体默认 2 秒只问一次。");
        Line("6. 聊天用途不明时默认 2 秒后询问。微信、飞书可单独选择本机关键词判断。其他聊天应用只计时。手动标记为闲聊或明确闲聊时，才开始连续催促。能辨认的微信与飞书文档、日历、会议不按聊天判断，朋友圈、视频号等娱乐入口单独处理。");
        Line("7. 进入新的明确分心场景，达到阈值就有首句。米哈游启动器、原神、B 站各有专属提醒，彼此不共用冷却。持续没有回到工作时，默认先等 20 秒，再等 15 秒，之后每 10 秒轮换提醒，直到稳定回归、手动纠正、暂停或结束。自习室自身、无有效前台、锁屏和茶歇时不触发新催促。");
        Line("8. 中性工具不会单独开启催促，已开始的催促不会因切到中性工具而解除。已确认游戏和视频黑名单优先于键鼠空闲。普通窗口空闲 180 秒会询问状态。默认 300 秒的询问间隔适用于空闲、聊天和视频用途确认。语音模式下询问也会播报，仅文字模式不发声，静默校准只记候选。");
        Line("9. 已触发分心提醒后，连续回到工作应用、白名单网站或已确定的资料 3 秒，结束催促并鼓励一次。只掠过工作窗口不会重置。手动纠正误判时直接取消催促。鼓励不算分心记录。");
        Line("10. 未收录的软件优先展示本机文件产品名，缺少信息则显示进程名。可用「填入最近应用」修正。不会索要管理员权限、截图、翻阅文档或读取浏览历史。自习页可选键鼠计数，仅统计次数和分布，不记录键位、输入内容或鼠标位置。");
        Line();
        Line("## 同名与联合窗口");
        Line();
        Line("- ChatGPT.exe 默认对应 Codex，若文件产品名明确为 ChatGPT 则显示 ChatGPT。codex.exe 是命令行入口，运行在终端时可能只显示终端名称。");
        Line("- WPS 统一窗口按组件名称和文档扩展名区分文字、表格、演示和 PDF。Unity 编辑器内播放项目仍算开发，独立游戏另判。");
        Line("- launcher.exe 只有产品名对应米哈游启动器或库洛游戏才归为娱乐。autoupdate.exe 明确是比心大神时归为娱乐。Client-Win64-Shipping.exe 需匹配鸣潮安装位置特征才按鸣潮判断。");
        Line("- Windows 应用框架的外层窗口只在存在唯一可见的 CoreWindow 宿主时改用该应用进程。Edge WebView2、远程桌面和虚拟机无法可靠推断内部使用内容。");
        Line();
        foreach(var policy in new[]{"work","browser","chat","game","leisure","media","neutral","system"})
        {
            var items=catalog.Where(x=>x.Policy==policy).OrderBy(x=>x.Name,StringComparer.OrdinalIgnoreCase).ToList();
            if(items.Count==0)continue;
            Line($"## 应用 · {items[0].Label}（{items.Count} 条）");Line();
            Line("| 显示名称 | 系统进程 | 实际用途 | 默认判断依据 |");
            Line("| --- | --- | --- | --- |");
            foreach(var x in items)
            {
                string executables=string.Join("、",x.Aliases.Split(',').Select(a=>"`"+Cell(a.Trim())+".exe`"));
                Line($"| {Cell(x.Name)} | {executables} | {Cell(x.Purpose)} | {Cell(x.Reason)} |");
            }
            Line();
        }
        foreach(var p in new[]{"block","allow"})
        {
            Line("## "+(p=="block"?"网站黑名单 · 默认分心":"网站白名单 · 工作学习"));Line();
            Line("| 网站 | 域名及子域 | 用途 |");Line("| --- | --- | --- |");
            foreach(var x in sites.Where(x=>Policy(x.Host)==p))
                Line($"| {Cell(x.Name)} | `{x.Host}` | {Cell(x.Purpose)} |");
            Line();
        }
        Line("## 维护");
        Line();
        Line("个人例外请在软件内设置。更新内置规则时修改工程中的 src/Engine/AppCatalog.tsv 与 src/Engine/SitePolicy.cs，运行工程根目录的 build.ps1 完成测试、重建本手册与打包。");
        File.WriteAllText(file,sb.ToString(),new UTF8Encoding(false));
    }
}
