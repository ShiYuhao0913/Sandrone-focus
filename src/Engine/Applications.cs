using System.IO;
using System.Text.RegularExpressions;

namespace Atelier;

public sealed record AppRule(string Aliases, string Name, string Purpose, string Policy, string Reason, string Source)
{
    public string Label => Policy switch
    {
        "work"=>"工作", "browser"=>"按网站", "chat"=>"按聊天", "game"=>"游戏", "leisure"=>"分心",
        "media"=>"用途待确认", "neutral"=>"中性", "system"=>"系统", _=>"未收录"
    };
    public bool Custom => Source=="个人设置";
}

public static class Applications
{
    private static readonly Dictionary<string,AppRule> ByProcess=new(StringComparer.OrdinalIgnoreCase);
    public static IReadOnlyList<AppRule> Catalog {get;}
    public static int AliasCount => ByProcess.Count;
    public static string Key(string? name)
    {
        var value=(name??"").Trim();
        return (value.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)?value[..^4]:value).ToLowerInvariant();
    }

    static Applications()
    {
        var entries=new List<AppRule>();
        using var data=typeof(Applications).Assembly.GetManifestResourceStream("Atelier.AppCatalog.tsv")
            ?? throw new InvalidDataException("应用映射表缺失");
        using var reader=new StreamReader(data);
        reader.ReadLine();
        while(reader.ReadLine() is {} row)
        {
            if(string.IsNullOrWhiteSpace(row))continue;
            var f=row.Split('\t',StringSplitOptions.TrimEntries);
            if(f.Length!=6 || f.Any(string.IsNullOrWhiteSpace))throw new InvalidDataException("应用映射列不完整");
            var rule=new AppRule(f[0],f[1],f[2],f[3],f[4],f[5]);
            if(rule.Label=="未收录")throw new InvalidDataException("应用规则无法识别 "+f[0]);
            foreach(var alias in FocusEngine.Split(rule.Aliases))
                if(!ByProcess.TryAdd(Key(alias),rule))throw new InvalidDataException("进程别名重复 "+alias);
            entries.Add(rule);
        }
        Catalog=entries;
    }

    public static AppRule? Find(string name) => ByProcess.GetValueOrDefault(Key(name));
    public static bool Browser(string name) => Find(name)?.Policy=="browser";
    public static bool Conversation(string process,string title) => ChatRules.IsClient(process)
        ? ChatRules.IsConversation(process,title) : Find(process)?.Policy=="chat";

    // 不把窗口标题当成进程名。仅在已知套件内根据文档类型进一步细分。
    public static AppRule Resolve(ActivitySample sample, IReadOnlyDictionary<string,AppRule>? personal=null)
    {
        var key=Key(sample.Process);
        if(personal!=null && personal.TryGetValue(key,out var custom))return custom;
        var known=Find(key);
        if(key=="launcher" && sample.Product is "米哈游启动器" or "库洛游戏")
            return new(key,sample.Product,"启动或更新游戏","leisure","游戏启动器","本机产品信息");
        if(key=="autoupdate" && sample.Product=="比心大神")
            return new(key,"比心大神","游戏社交","leisure","游戏社交应用","本机产品信息");
        if(key=="client-win64-shipping" && sample.IsWutheringClient)
            return new(key,"鸣潮","游戏客户端","game","鸣潮安装目录内的游戏进程","程序目录特征");
        if(known==null)
        {
            var product=sample.Product.Trim();
            return new(key, product.Length>0 ? product : key, "用途未核实","unknown","未收录应用，不自动判为分心",
                product.Length>0?"本机产品信息":"进程名");
        }
        if(key=="chatgpt" && sample.Product.Equals("ChatGPT",StringComparison.OrdinalIgnoreCase))
            return known with {Name="ChatGPT",Purpose="通用 AI 助手",Reason="AI 助手 · 默认用于工作",Policy="work"};
        if(key is "wps" or "wpsoffice")
        {
            var title=sample.Title??"";
            string? component= title.Contains("WPS 表格") || HasFile(title,"xlsx?|xlsm|et|csv") ? "WPS 表格" :
                title.Contains("WPS 演示") || HasFile(title,"pptx?|dps") ? "WPS 演示" :
                title.Contains("WPS PDF") || HasFile(title,"pdf") ? "WPS PDF" :
                title.Contains("WPS 文字") || HasFile(title,"docx?|wps") ? "WPS 文字" : null;
            if(component!=null)return known with {Name=component};
        }
        return known;
    }

    private static bool HasFile(string title,string extension) =>
        Regex.IsMatch(title,@"\.(?:"+extension+@")(\s*[-—|·]\s*WPS\b.*)?\s*$",RegexOptions.IgnoreCase);

    public static bool TryPersonal(string? text,out Dictionary<string,AppRule> result,out string error)
    {
        result=new(StringComparer.OrdinalIgnoreCase);
        error="";
        int i=0;
        foreach(var line in (text??"").Split('\n'))
        {
            i++;
            if(string.IsNullOrWhiteSpace(line))continue;
            var f=line.Replace('｜','|').Split('|',StringSplitOptions.TrimEntries);
            if(f.Length!=3 || f.Any(string.IsNullOrWhiteSpace) || f[1].Length>50 ||
               f[0].IndexOfAny(['/', '\\',':','*','?',',',';','\t'])>=0 || Key(f[0]).Length==0)
            { error=$"第 {i} 行请填「进程名 | 显示名 | 分类」。";return false; }
            var key=Key(f[0]);
            var policy=f[2] switch {"工作"=>"work","分心"=>"leisure","中性"=>"neutral","视频"=>"media",_=>""};
            if(policy==""){error=$"第 {i} 行分类可填工作、分心、中性或视频。";return false;}
            if(Browser(key)||ChatRules.IsClient(key)||Find(key)?.Policy=="chat")
            {error=$"第 {i} 行是浏览器或聊天客户端，请用网站或聊天规则。";return false;}
            if(!result.TryAdd(key,new(key,f[1],"自定义应用",policy,"个人设置 · "+f[2],"个人设置")))
            {error=$"第 {i} 行重复指定了同一进程。";return false;}
        }
        return true;
    }
}

public sealed record StudyPass(string Domain, string Purpose, int Minutes, double Since)
{
    public bool Active(double elapsed) => Minutes==0 || elapsed < Since+Minutes*60;
}

// 仅在内存中保留本轮报备。时间来自自习计时，暂停和休息不占用报备时长。
public sealed class StudyPasses
{
    private readonly List<StudyPass> entries=[];
    public IReadOnlyList<StudyPass> Entries => entries;
    public bool Add(string domain,string purpose,int minutes,double elapsed)
    {
        var host=SitePolicy.NormalizeHost(domain);
        if(host.Length==0 || minutes is <0 or >240 || purpose.Length>100)return false;
        Remove(host);
        entries.Add(new(host,purpose.Trim(),minutes,elapsed));
        return true;
    }
    public void Remove(string domain)=>entries.RemoveAll(x=>x.Domain==domain);
    public void Clear()=>entries.Clear();
    public bool Applies(string host,double elapsed) => host.Length>0 &&
        entries.Any(p=>p.Active(elapsed) && SitePolicy.IsMatch(host,p.Domain));
}
