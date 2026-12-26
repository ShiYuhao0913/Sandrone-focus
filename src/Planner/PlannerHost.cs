using System.Text.Json;
using System.Text.Json.Serialization;

namespace Atelier;

internal sealed class PlanGroup
{
    public Guid Id {get;set;}=Guid.NewGuid();
    public string Name {get;set;}="";
    public string Color {get;set;}="#446A8E";
}
internal sealed class PlanStep
{
    public string Title {get;set;}="";
    public bool Done {get;set;}
}
internal sealed class PlanTask
{
    public Guid Id {get;set;}=Guid.NewGuid();
    public Guid GroupId {get;set;}
    public string Title {get;set;}="";
    public string Description {get;set;}="";
    public DateTime Day {get;set;}=DateTime.Today;
    public int Minutes {get;set;}=25;
    public int Priority {get;set;}
    public bool Done {get;set;}
    public DateTime? CompletedAt {get;set;}
    public List<PlanStep> Steps {get;set;}=[];
}
internal sealed class PlanEntry
{
    // 空值实时跟随任务分组。只有逐条选色时才将颜色写入记录。
    public string? Color {get;set;}
    public Guid Id {get;set;}=Guid.NewGuid();
    public Guid? TaskId {get;set;}
    public string Title {get;set;}="";
    public string Notes {get;set;}="";
    public DateTime Start {get;set;}
    public DateTime End {get;set;}
    public bool Focus {get;set;}
    public bool Automatic {get;set;}
    public bool Running {get;set;}
    // 保存实际运行时的线路和效率，升级设备不会给历史记录重复发货。
    public int? FreightRoute {get;set;}
    public int FreightRate {get;set;}
    public long RunSeconds {get;set;}
    public GearStamp? Gears {get;set;}
    [JsonIgnore] public long MeterOffset {get;set;}
    [JsonIgnore] public long Seconds=>Math.Max(0,(long)(End-Start).TotalSeconds);
    public PlanEntry Copy()=>(PlanEntry)MemberwiseClone();
    public long On(DateTime day)
    {
        var start=day.Date;
        var end=start.AddDays(1);
        return Math.Max(0,(long)((End<end?End:end)-(Start>start?Start:start)).TotalSeconds);
    }
}
internal sealed class PlannerData
{
    public List<PlanGroup> Groups {get;set;}=[
        new(){Name="课业研习",Color="#4776CE"},new(){Name="工程开发",Color="#168779"},new(){Name="日常事务",Color="#C58034"}];
    public List<PlanTask> Tasks {get;set;}=[];
    public List<PlanEntry> Entries {get;set;}=[];
    public List<int> Builds {get;set;}=[];
    public int Target {get;set;}=1;
    public bool CountUp {get;set;}
    public int[] Parts {get;set;}=new int[6];
    public int Route {get;set;}
    public int[] Layout {get;set;}=[0,1,2,3,4,5];
    // 早期存档已有工坊。仅新创建的存档从空地开始。
    public bool Founded {get;set;}=true;
    public List<Lot> Lots {get;set;}=[];
    public EstateData Estate {get;set;}=new();
}

internal sealed partial class PlannerHost
{
    public PlannerData Data {get;private set;}=new(){Founded=false,Target=-1};
    public DateTime Day {get;private set;}
    public DateTime Now=>clock();
    public Guid? ActiveTaskId {get;private set;}
    public bool InProgress {get;private set;}
    public bool Working=>live!=null;
    public string Warning {get;private set;}="";
    public string Recovery {get;private set;}="";
    public static string LocalFile=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        "AppData","LocalLow","SandroneStudy","planner.json");
    public event Action? Changed;
    public event Action<string>? Message;
    public event Action<PlanTask>? StartRequested,PlanRequested;
    public event Action<int,string>? Reward;
    private readonly Func<DateTime> clock;
    private readonly string? file;
    private bool readOnly,fromBackup;
    private DateTime lastDate;
    private PlanEntry? live;
    private readonly HashSet<Guid> round=[];
    public IEnumerable<PlanEntry> RoundEntries=>Data.Entries.Where(e=>round.Contains(e.Id) && e.Focus);
    public long RoundGears=>RoundReport().Total;
    private string goal="";
    private long segmentBase,lastElapsed,lastWrite;
    private static DateTime Second(DateTime d)=>new(d.Ticks-d.Ticks%TimeSpan.TicksPerSecond,DateTimeKind.Unspecified);
    public PlannerHost(Func<DateTime> now,string? path=null)
    {
        clock=now;file=path; Day=lastDate=Now.Date;
        if(file==null) return;
        if(File.Exists(file)||File.Exists(file+".bak"))
        {
            if(!Load(file))
            {
                if(!Load(file+".bak"))
                {
                    readOnly=true;
                    Warning="任务与日程无法读取，已保护原文件。本次更改仅在内存中有效。";
                    return;
                }
                fromBackup=true;
                Recovery="已从最近的备份恢复清单与日程。";
            }
            // 上次进程退出后经过的时间不得计入专注。
            if(Data.Entries.Any(e=>e.Running))
            {
                Data.Entries.RemoveAll(e=>e.Running && e.Seconds==0);
                foreach(var e in Data.Entries)e.Running=false;
                Recovery="上次计时中断，已保留至最后一次自动保存。";
                Persist();
            }
        }
    }
    private bool Load(string path)
    {
        try
        {
            var data=JsonSerializer.Deserialize<PlannerData>(File.ReadAllBytes(path));
            if(data==null || data.Groups is not {Count:>0} || data.Entries==null || data.Tasks==null ||
                data.Parts is not {Length:6} || data.Parts.Any(p=>p is <0 or >3) || data.Route is <0 or >2 ||
                data.Lots==null || data.Lots.Any(p=>p==null || !MetroMap.OnMap(p.X,p.Z) || p.Kind is <1 or >10) ||
                data.Lots.Select(p=>(p.X,p.Z)).Distinct().Count()!=data.Lots.Count ||
                data.Builds==null || data.Target is < -1 or >5 ||
                data.Groups.Any(g=>g==null || g.Color==null || !System.Text.RegularExpressions.Regex.IsMatch(g.Color,"^#[0-9a-fA-F]{6}$") || g.Name==null) ||
                data.Tasks.Any(t=>t==null || t.Steps==null || t.Steps.Any(s=>s?.Title==null) || t.Title==null || t.Description==null) ||
                data.Entries.Any(e=>e==null || e.End<e.Start || e.Title==null || e.Notes==null) ||
                data.Builds.Any(i=>i is <0 or >5) || data.Estate==null || !data.Estate.Valid(data))return false;
            Data=data;
            foreach(var e in Data.Entries)if(!ValidColor(e.Color))e.Color=null;
            if(!ValidLayout(Data.Layout))Data.Layout=[0,1,2,3,4,5];
            return true;
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or JsonException){return false;}
    }
    private void Persist()
    {
        if(file==null || readOnly)return;
        var temp=file+".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            var bytes=JsonSerializer.SerializeToUtf8Bytes(Data);
            File.WriteAllBytes(temp,bytes);
            if(!File.ReadAllBytes(temp).AsSpan().SequenceEqual(bytes))throw new IOException();
            if(File.Exists(file) && !fromBackup)File.Replace(temp,file,file+".bak");
            else File.Move(temp,file,true);
            fromBackup=false;
            Warning="";
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException)
        {
            Warning="任务与日程尚未保存，请检查 LocalLow\\SandroneStudy 的空间和写入权限。";
        }
    }
    public PlanTask? TaskById(Guid? id)=>id.HasValue?Data.Tasks.Find(t=>t.Id==id):null;
    public PlanGroup? GroupById(Guid id)=>Data.Groups.Find(g=>g.Id==id);
    public string TaskColor(Guid? id)=>TaskById(id) is {} t ? GroupById(t.GroupId)?.Color??"#446A8E":"#8774A0";
    public static readonly string[] Palette=["#4776CE","#168779","#C58034","#9561C5","#D35868","#709039","#378CB2","#C5609E"];
    private static bool ValidColor(string? color)=>color is {Length:7} && color[0]=='#' && color.Skip(1).All(char.IsAsciiHexDigit);
    public string EntryColor(PlanEntry entry)
    {
        if(ValidColor(entry.Color))return entry.Color!;
        return TaskById(entry.TaskId) is {} task && GroupById(task.GroupId) is {} group?
            group.Color:entry.Focus?"#168779":"#4776CE";
    }
    public string TaskTitle(PlanEntry e)=>string.IsNullOrWhiteSpace(e.Title)?TaskById(e.TaskId)?.Title??"临时专注":e.Title;
    public long TaskSeconds(Guid id,DateTime? day=null)=>Data.Entries.Where(e=>e.Focus && e.TaskId==id).Sum(e=>day is {} d?e.On(d):e.Seconds);
    public long DailySeconds(DateTime day)=>Data.Entries.Where(e=>e.Focus).Sum(e=>e.On(day));
    public long TodayGears
    {
        get
        {
            var today=Now.Date;
            return Accrued()-Accrued(today)+5L*Data.Tasks.Count(t=>t.Done && t.CompletedAt?.Date==today)+TodayCargoGears();
        }
    }
    public void SelectDay(DateTime day)
    {
        if(day.Year is < 2 or > 9998){Notify("请选择其他日期。");return;}
        Day=day.Date;Changed?.Invoke();
    }
    public void FollowToday()
    {
        if(lastDate==Now.Date)return;
        if(Day==lastDate)Day=Now.Date;
        lastDate=Now.Date;Changed?.Invoke();
    }
    public void StartTask(PlanTask task)
    {
        if(InProgress){Notify("请先结束当前专注。");return;}
        StartRequested?.Invoke(task);
    }
    public void PlanFor(PlanTask task)=>PlanRequested?.Invoke(task);
    public void Notify(string text)=>Message?.Invoke(text);
    public void Save(string message="",bool autoBuild=true)
    {
        var completed=false;
        foreach(var t in Data.Tasks)
        {
            if(t.Done && t.CompletedAt==null){completed=true;t.CompletedAt=Second(Now);}
            if(!t.Done)t.CompletedAt=null;
        }
        var ids=Data.Tasks.Select(t=>t.Id).ToHashSet();
        foreach(var e in Data.Entries.Where(e=>e.TaskId is {} id && !ids.Contains(id)))e.TaskId=null;
        var built=autoBuild?TryTarget():-1;
        Persist();Changed?.Invoke();
        if(message.Length>0)Notify(message);
        if(built>=0)CelebrateBuild(built);
        else if(completed)Reward?.Invoke(37+Data.Tasks.Count(t=>t.Done)%2,"工序验收  ·  齿轮 +5");
    }
    public bool PutEntry(PlanEntry edited,out string error)
    {
        var old=Data.Entries.FindIndex(e=>e.Id==edited.Id);
        var item=edited.Copy();
        if(!ValidColor(item.Color))item.Color=null;
        item.Start=Second(item.Start); item.End=Second(item.End);
        if(item.Running || old>=0 && Data.Entries[old].Running)error="请暂停或结束计时，再校准这段专注。";
        else if(item.End<=item.Start)error="结束时间要晚于开始时间。";
        else if(item.Focus && item.End>Now)error="未来时段只能记作计划。";
        else if(item.Focus && Data.Entries.Any(e=>e.Id!=item.Id && e.Focus && (e.Running || item.Start<e.End) && item.End>e.Start))
            error="与另一段实际专注重叠。请调整起止时间。";
        else
        {
            if(string.IsNullOrWhiteSpace(item.Title))item.Title=TaskTitle(item);
            if(old<0)Data.Entries.Add(item);
            else
            {
                var actual=Data.Entries[old];
                item.Gears=actual.Gears;item.RunSeconds=actual.RunSeconds;item.MeterOffset=actual.MeterOffset;
                item.Automatic=actual.Automatic;item.FreightRate=actual.FreightRate;item.FreightRoute=actual.FreightRoute;
                Data.Entries[old]=item;
            }
            if(round.Contains(item.Id))UpdateEvidence();
            error="";return true;
        }
        return false;
    }
    public void DeleteEntry(Guid id)
    {
        if(Data.Entries.RemoveAll(e=>e.Id==id&&!e.Running)>0 && round.Contains(id))UpdateEvidence();
    }
    public void Begin(Guid? task,string title,GearMeter? metrics=null)
    {
        if(InProgress)return;
        InProgress=true;ActiveTaskId=task;goal=title;
        round.Clear();
        meter=metrics;assessed=new();
        segmentBase=lastElapsed=lastWrite=0;
        Resume();
    }
    public void Resume()
    {
        if(!InProgress || live!=null)return;
        segmentBase=lastElapsed;
        var start=Second(Now);
        // 频繁暂停后，累计秒数进位可能让上段结束时间比当前整秒多一秒。
        var previous=Data.Entries.Where(e=>e.Focus).Select(e=>e.End).DefaultIfEmpty(start).Max();
        if(previous>start)start=previous;
        int route=OpenRoute(Data.Route)?Data.Route:0;
        live=new(){Start=start,End=start,TaskId=ActiveTaskId,Title=goal,Focus=true,Automatic=true,Running=true,MeterOffset=segmentBase,
            FreightRoute=Data.Founded?route:null,FreightRate=Data.Founded?Efficiency(route):0};
        Data.Entries.Add(live);
        round.Add(live.Id);
        Persist();Changed?.Invoke();
    }
    // 按本轮累计秒数切分暂停前后的记录，
    // 避免频繁暂停时反复丢弃不足一秒的余量。
    public void Sync(long elapsed)
    {
        if(live==null||elapsed<=lastElapsed)return;
        live.End=live.Start.AddSeconds(elapsed-segmentBase);
        live.RunSeconds=live.Seconds;
        UpdateEvidence();
        lastElapsed=elapsed;
        int built=TryTarget();
        if(elapsed-lastWrite>=10 || built>=0)
        {
            lastWrite=elapsed;Persist();
            if(built>=0){Changed?.Invoke();CelebrateBuild(built);}
        }
    }
    public void Pause(long elapsed)
    {
        Sync(elapsed);
        if(live!=null)
        {
            live.Running=false;
            if(live.Seconds==0)Data.Entries.Remove(live);
            live=null;
        }
        UpdateEvidence();
        Persist();Changed?.Invoke();
    }
    public void Finish(long elapsed)
    {
        InProgress=false;ActiveTaskId=null;Pause(elapsed);goal="";
        if(meter!=null && Data.Target>=0 && Balance>=Cost(Data.Target))Save();
    }

    public static readonly string[] Sites=["齿轮工坊","钟楼","温室","高架铁路","天文台","飞空港"];
    private static readonly int[][] Costs=[[0,25,130],[8,35,155],[12,50,195],[18,70,230],[25,95,285],[35,120,360]];
    public int[] Levels
    {
        get
        {
            int[] levels=[Data.Founded?1:0,0,0,0,0,0];
            foreach(var i in Data.Builds)if(levels[i]<3)levels[i]++;
            return levels;
        }
    }
    public long Earned=>Accrued()+5L*Data.Tasks.Count(t=>t.Done)+CargoGears();
    public const int PlanningFund=12;
    public int FundLeft=>Math.Max(0,PlanningFund-Town.Cost);
    public int Spent=>Levels.Select((level,i)=>Costs[i].Take(level).Sum()).Sum()+InstalledCost+Math.Max(0,Town.Cost-PlanningFund)+Data.Estate.Expense;
    public long Balance=>Earned-Spent;
    public int Cost(int i)
    {
        int level=Levels[i];
        return level<3?Costs[i][level]:0;
    }
    public void Commission(int i)
    {
        if(!Data.Founded){Found();return;}
        if(i is <0 or >5 || Cost(i)==0)return;
        if(Data.Target==i && Balance<Cost(i))
        {
            Data.Target=-1;Save("已撤下图纸，齿轮会继续积攒。");return;
        }
        if(Balance>=Cost(i))
        {
            Data.Builds.Add(i);
            if(Data.Target==i)Data.Target=-1;
            Persist();Changed?.Invoke();CelebrateBuild(i);return;
        }
        Data.Target=i;Save("已选定"+Sites[i]+"，攒够齿轮后自动建造。");
    }
    private int TryTarget()
    {
        int i=Data.Target;
        if(!Data.Founded || i<0 || Cost(i)==0 || Balance<Cost(i))return -1;
        Data.Builds.Add(i);Data.Target=-1;return i;
    }
    private void CelebrateBuild(int i)=>Reward?.Invoke(i==1?42:Levels[i]==1?40:39,$"{Sites[i]}  ·  {Levels[i]} 级竣工");
}

// 运输以百分之一标准秒为单位。外观动画、预览、后台等待和手动补记都不推动货运。
internal sealed partial class PlannerHost
{
    public static readonly string[] Routes=["运河驳船","环城货运","远空航线"];
    private MetroMap? town;
    private readonly Stack<(List<Lot> plots,int cost)> changes=new();
    private long nextGrowth=-1,computed;
    public bool CanUndo=>changes.Count>0;
    public MetroMap Town
    {
        get
        {
            long g=Earned;
            if(town==null || g<computed || g>=nextGrowth)
            {
                town=new MetroMap(Data.Lots,g,Data.Founded,Data.Estate);
                computed=g;
                nextGrowth=Data.Lots.Where(p=>p.Kind>=2).SelectMany(p=>new[]{p.Built+12,p.Built+45})
                    .Where(n=>n>g).DefaultIfEmpty(long.MaxValue).Min();
            }
            else if(g!=computed)
            {
                // 只刷新文字，跨越升级门槛时才需要重建模型。
                town.UpdateCountdown(g);computed=g;
            }
            return town;
        }
    }
    public void Found()
    {
        if(Data.Founded)return;
        Data.Founded=true;town=null;
        Save("齿轮工坊已落成。先接通码头，再沿轨道规划第一条轨道。");
    }
    public string UndoPlan()
    {
        if(!changes.TryPeek(out var previous))return "没有可撤销的规划。";
        if(previous.plots.Any(p=>Town.At(p.X,p.Z)?.Pier==true))return "原地块已建升降井，无法恢复旧建筑。";
        // 拆除后如已把退料用于别处，就不能凭空恢复原建筑。
        long missing=previous.cost-Town.Cost-FundLeft-Math.Max(0,Balance);
        if(missing>0)return $"退料已使用，还差 {missing} 枚齿轮才能恢复原建筑。";
        Data.Lots=changes.Pop().plots;town=null;
        const string text="已撤销上一步规划。";
        Save(text,autoBuild:false);return text;
    }
    public bool Zone(IEnumerable<(int x,int z)> points,int kind,int facing,out string message)
    {
        if(!Data.Founded || kind<0 || kind>10){message="请先建立工坊。";return false;}
        var old=Town;
        var cells=points.Distinct().Select(p=>old.At(p.x,p.z)).OfType<Cell>().ToArray();
        var valid=cells.Where(c=>old.Restriction(c,kind).Length==0).ToArray();
        if(valid.Length==0){message=cells.Length>0?old.Restriction(cells[0],kind):"请在地图内选择地块。";return false;}
        int charge=valid.Sum(c=>kind==0?-MetroMap.Price(c,c.Kind):MetroMap.Price(c,kind));
        if(charge>0 && charge>Math.Max(0,Balance)+FundLeft){message=$"需要 {charge} 枚齿轮，含补贴可用 {Math.Max(0,Balance)+FundLeft} 枚。请缩短范围。";return false;}
        changes.Push((Data.Lots,old.Cost));
        var keys=valid.Select(c=>(c.X,c.Z)).ToHashSet();
        Data.Lots=Data.Lots.Where(p=>!keys.Contains((p.X,p.Z))).ToList();
        long built=Earned;
        if(kind!=0)foreach(var c in valid)Data.Lots.Add(new(c.X,c.Z,kind,facing&3,built));
        town=null;
        message=kind==0?$"已拆除 {valid.Length} 格，返还 {-charge} 枚建造费用。":
            $"已规划 {MetroMap.Names[kind]} {valid.Length} 格，造价 {charge} 枚，优先用补贴。";
        Save(message,autoBuild:false);return true;
    }
    private static bool ValidLayout(int[]? layout)=>layout is {Length:6} && layout[1]==1 && layout[3]==3 &&
        layout.Order().SequenceEqual(Enumerable.Range(0,6));
    public bool SaveLayout(int[] layout)
    {
        if(!ValidLayout(layout))return false;
        Data.Layout=(int[])layout.Clone();
        Persist();Changed?.Invoke();Notify("街区已重新布置，等级与装配件保留。");return true;
    }
    public static readonly int[] LoadMinutes=[12,18,28], CargoValue=[2,4,7];
    public sealed record Part(string Name,int Cost,int Route,int Boost);
    public static readonly Part[] Modules=[
        new("副飞轮",9,-1,5),new("蓄压罐",38,-1,10),
        new("报时钟",12,1,12),new("信号天线",35,2,14),
        new("输水泵",12,0,15),new("育苗花圃",38,0,25),
        new("货场",16,1,15),new("加挂车厢",48,1,25),
        new("副镜",22,0,18),new("导航信标",52,2,22),
        new("货运吊臂",30,2,15),new("增派飞艇",64,2,30)];
    public bool Installed(int slot)=>(Data.Parts[slot/2] & (1<<(slot%2)))!=0;
    private int InstalledCost=>Enumerable.Range(0,Modules.Length).Where(Installed).Sum(i=>Modules[i].Cost);
    // 空岛上已开始的计时段没有货单。中途建好工坊后，下一段才有线路和效率。
    public int LiveRoute=>live==null?Data.Route:live.FreightRoute??-1;
    public int LiveEfficiency=>live is {FreightRate:>0}?live.FreightRate:Efficiency(Data.Route);
    public bool OpenRoute(int r)=>r switch{0=>true,1=>Levels[3]>0,2=>Levels[5]>0,_=>false};
    public int Efficiency(int route)
    {
        var levels=Levels;
        int percent=100+4*(levels[0]-1)+levels[1]*3;
        percent+=route switch{0=>levels[2]*7,1=>Math.Max(0,levels[3]-1)*10,2=>Math.Max(0,levels[5]-1)*10,_=>0};
        if(route!=0)percent+=levels[4]*4;
        for(int i=0;i<Modules.Length;i++)
            if(Installed(i) && (Modules[i].Route==-1 || Modules[i].Route==route))percent+=Modules[i].Boost;
        return percent+Town.TrafficBonus+Data.Estate.Bonus(route);
    }
    public void Dispatch(int route)
    {
        if(!OpenRoute(route)){Notify(route==1?"先建成环城车站。":"先建成飞空港。");return;}
        Data.Route=route;
        Save(Routes[route]+(Working?"已排班，暂停后继续或下段计时生效。":"已排班，下段专注自动装货。"));
    }
    public bool Install(int slot)
    {
        if(slot<0 || slot>=Modules.Length || Installed(slot))return false;
        int required=slot%2+1;
        if(Levels[slot/2]<required){Notify("该部件需要主体达到 "+required+" 级。");return false;}
        var part=Modules[slot];
        if(Balance<part.Cost){Notify($"还需要 {part.Cost-Balance} 枚齿轮。");return false;}
        Data.Parts[slot/2]|=1<<(slot%2);
        Persist();Changed?.Invoke();Reward?.Invoke(39,part.Name+" 已装配");
        return true;
    }
    public static long CargoSize(int route)=>LoadMinutes[route]*6000L;
    private static long CargoOf(PlanEntry e)=>e.Automatic && e.Focus && e.FreightRate is >=100 and <=400?
        Math.Min(Math.Clamp(e.RunSeconds,0,e.Seconds),Units(e,0)/1000)*e.FreightRate:0;
    public long Cargo(int route,bool omitRound=false)=>Data.Entries.Where(e=>e.FreightRoute==route && (!omitRound || !round.Contains(e.Id))).Sum(CargoOf);
    public long CargoGears(bool omitRound=false)
    {
        long value=0;
        for(int i=0;i<3;i++)value+=Cargo(i,omitRound)/CargoSize(i)*CargoValue[i];
        return value;
    }
    public long TodayCargoGears()
    {
        long value=0;var today=Now.Date;
        for(int i=0;i<3;i++)
        {
            long prior=0;
            foreach(var e in Data.Entries.Where(e=>e.FreightRoute==i && e.Start<today))
                prior+=Math.Min(CargoOf(e),Math.Max(0,(long)(today-e.Start).TotalSeconds*e.FreightRate));
            value+=prior/CargoSize(i)*CargoValue[i];
        }
        return CargoGears()-value;
    }
}
