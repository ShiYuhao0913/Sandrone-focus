using Atelier;

internal static class ApplicationTests
{
    public static void Run(Action<bool,string> check)
    {
        var defaults=new Rules();
        var e=new FocusEngine(defaults,"完成 Unity 教程");
        var browser=new ActivitySample("msedge","Unity 教程_哔哩哔哩_bilibili - Microsoft Edge",0);
        foreach(var (name,expected) in new[] { ("CHATGPT.exe","Codex"),("Code","Visual Studio Code"),
            ("Unity","Unity 编辑器"),("Unity Hub","Unity Hub"),("et","WPS 表格"),("wpp","WPS 演示"),("wpspdf","WPS PDF") })
        {
            var sample=new ActivitySample(name,"下一个视频_哔哩哔哩_bilibili",0);
            check(e.Describe(sample).Name==expected && e.Observe(sample,0).Kind=="study","常用应用映射 "+name);
        }
        check(e.Describe(new("ChatGPT","",0){Product="ChatGPT"}).Name=="ChatGPT","区分另一产品");
        check(e.Describe(new("wps","计划.xlsx - WPS Office",0)).Name=="WPS 表格","WPS 统一宿主");
        check(e.Describe(new("wps","方案.pptx",0)).Name=="WPS 演示","WPS 演示文档");
        check(e.Describe(new("ChatGPT","",0){Product="Codex"}).Name=="Codex","Codex 已核实产品");
        check(e.Describe(new("launcher","",0){Product="库洛游戏"}).Policy=="leisure","专用启动器");
        check(e.Describe(new("launcher","",0){Product="其他程序"}).Policy=="neutral","非游戏启动器");
        check(e.Describe(new("Client-Win64-Shipping","",0)).Policy=="neutral","不凭共享名称判断");
        check(e.Describe(new("Client-Win64-Shipping","",0){IsWutheringClient=true}).Name=="鸣潮","鸣潮专用安装位置");
        check(e.Describe(new("unlisted","",0){Product="新工具"}).Name=="新工具","使用系统产品名");
        check(e.Observe(new("QQ","模拟消息",0),0).Kind=="chatcheck","其他聊天应用不读正文");
        check(e.Observe(new("Feishu","云文档 - 飞书",0),0).Kind=="study","飞书独立工具");
        check(e.Observe(new("Weixin","朋友圈",0),0).Kind=="feed","微信娱乐功能");
        check(e.Observe(new("Steam","",0),0).Kind=="feed","游戏商店");
        check(e.Observe(new("vlc","本地播放",0),0).Kind=="video","模糊媒体只确认");
        check(e.Observe(new("explorer","教程 - 抖音",0),0).Kind=="other","文件夹不算娱乐网站");
        check(e.Observe(browser,0) is { Kind:"feed",Trigger:false } && e.Observe(browser,2) is {Trigger:true,Audible:true},
            "黑名单优先于教程标题和当轮目标");
        check(e.Observe(browser with { Domain="github.com" },3).Kind=="study","真域名优先于标题推断");
        check(e.Observe(browser with { Domain="bilibili.com.example" },4).Kind=="study","相似域名不冒认");
        check(e.Observe(browser with { Domain="live.bilibili.com" },5).Kind=="feed","子域同样默认分心");
        check(e.Observe(new("chrome","B站教程 - 百度搜索 - Google Chrome",0),6).Kind=="study","搜索页不冒认");
        e=new FocusEngine(defaults,"");
        e.Allow(browser,0);
        check(e.Observe(browser with {Domain="www.bilibili.com"},1).Kind=="study","本页报备支持先推断后获取主机");
        check(e.Observe(browser with {Title="另一个教程 - B站"},2).Kind=="feed","不放行另一个视频");
        check(e.Observe(browser with {Domain="douyin.com"},3).Kind=="feed","不放行异站同名页面");
        e.ClearAllows();
        check(e.Passes.Add("bilibili.com","Unity 光照",10,5),"申请 10 分钟报备");
        check(e.Observe(browser,6).Kind=="study" && e.Observe(browser with {Domain="live.bilibili.com"},7).Kind=="study","全站及子域放行");
        check(e.Observe(new("bilibili-desktop","",0),8).Kind=="study","客户端报备");
        check(!e.Passes.Applies("fakebilibili.com",10),"拒绝相似站名");
        check(e.Observe(browser,604.99).Kind=="study" && e.Observe(browser,605).Kind=="feed","报备结束自动回到黑名单");
        check(e.Observe(browser,607).Audible,"到期后重新计时");
        e.Passes.Add("bilibili.com","",0,610);
        check(e.Passes.Entries.Count==1 && e.Observe(browser,7200).Kind=="study","同站更新为整轮");
        e.Flag(browser,7201);
        check(e.Observe(browser,7202).Kind=="feed","本页手动分心高于网站报备");
        e.ClearAllows();
        e.Passes.Remove("bilibili.com");
        check(e.Observe(browser,7203).Kind=="feed","撤销后生效");
        check(!e.Passes.Add("","",0,0) && !e.Passes.Add("com","",0,0),"无效报备不生效");
        check(!Applications.TryPersonal("msedge|浏览器|工作",out _,out _),"禁止整浏览器绕过黑名单");
        check(!Applications.TryPersonal("x|工具|工作\nX.exe|游戏|分心",out _,out _),"修正进程不可重复");
        e=new FocusEngine(new Rules {PersonalApps="Steam | 调试工具 | 工作\nTestGame.exe | 试玩 | 分心\ncustom | 资料 | 视频",
            BlockedSites="example.org", AllowedSites="bilibili.com"},"");
        check(e.Observe(browser,0).Kind=="study","个人白名单");
        check(e.Observe(browser with { Domain="example.org" },1).Kind=="feed","个人黑名单");
        check(e.Observe(new("steam","",0),2).Kind=="study","覆盖应用");
        check(e.Observe(new("testgame","课程",0),3).Kind=="feed","新增分心应用");
        check(e.Observe(new("custom","播放",0),4).Kind=="video","新增视频应用");
    }
}
