using Atelier;

// 只使用模拟时钟和隔离的测试文件。
var start = new DateTime(2026, 12, 24, 21, 0, 0);
var now = start;
int checks = 0;
void Check(bool ok, string label)
{
    if (!ok) throw new InvalidOperationException(label);
    checks++;
}

PlanTask Sample(PlannerHost host)
{
    var task = new PlanTask
    {
        Title = "整理实验笔记", GroupId = host.Data.Groups[0].Id, Description = "测量与校准",
        Day = host.Day, Minutes = 45, Priority = 1,
        Steps = [new() { Title = "采集", Done = true }, new() { Title = "归档" }]
    };
    host.Data.Tasks.Add(task);
    return task;
}

// 验证 21:00:00 到 21:35:20 的时段在结束前已经显示。
{
    var host = new PlannerHost(() => now);
    var task = Sample(host);
    host.Begin(task.Id, task.Title);
    var live = host.Data.Entries.Single();
    Check(live.Running && live.Automatic && live.Focus && live.TaskId == task.Id && live.Start == start,
        "自动日程应在专注开始时出现");
    host.Begin(null, "不能重入");
    host.Resume();
    Check(host.Data.Entries.Count == 1 && host.Working && host.ActiveTaskId == task.Id, "禁止多个并发计时器");
    now = start.AddSeconds(89);
    host.Sync(89);
    host.Sync(80);
    Check(live.End == now && host.TaskSeconds(task.Id) == 89, "实时更新且忽略过期心跳");
    var modified = live.Copy();
    modified.Running = false;
    Check(!host.PutEntry(modified, out _), "不能改写正在运行的记录");
    host.DeleteEntry(live.Id);
    Check(host.Data.Entries.Count == 1, "不能删除正在运行的记录");
    now = start.AddMinutes(35).AddSeconds(20);
    host.Finish(2120);
    Check(!host.InProgress && !host.Working && !live.Running && live.End == now && live.Seconds == 2120, "精确到 21:35:20");
    Check(host.DailySeconds(start) == 2120 && host.TaskSeconds(task.Id, start) == 2120, "专注总时长与任务时长一致");
    modified = live.Copy();
    modified.Start = start.AddSeconds(20);
    Check(host.PutEntry(modified, out _) && host.TaskSeconds(task.Id) == 2100, "按秒校准后立即重算");
    modified.Start = start;
    Check(host.DailySeconds(start) == 2100, "编辑草稿不应泄漏到已保存时段");
    host.Data.Tasks.Clear();
    host.Save();
    Check(host.Data.Entries.Single().TaskId == null && host.DailySeconds(start) == 2100, "删任务时保留真实用时");
}

// 继续计时传入的是本轮累计秒数。
{
    now = start;
    var host = new PlannerHost(() => now);
    var task = Sample(host);
    host.Begin(task.Id, task.Title);
    now = now.AddSeconds(41);
    host.Pause(41);
    Check(host.InProgress && !host.Working && host.ActiveTaskId == task.Id, "暂停保留任务关联");
    now = now.AddMinutes(5);
    host.Sync(341);
    Check(host.TaskSeconds(task.Id) == 41, "暂停期间不累计");
    host.Resume();
    now = now.AddSeconds(19);
    host.Pause(60);
    host.Resume();
    host.Finish(60);
    var periods = host.Data.Entries;
    Check(periods.Count == 2 && periods[0].Seconds == 41 && periods[1].Seconds == 19, "暂停分段，不落零秒记录");
    Check(periods[1].Start == start.AddSeconds(341) && host.TaskSeconds(task.Id) == 60 && host.Earned == 1, "休息不计收益");
}

{
    now = start.Date.AddDays(1).AddSeconds(-17);
    var host = new PlannerHost(() => now);
    var task = Sample(host);
    host.Begin(task.Id, task.Title);
    now = now.AddSeconds(60);
    host.Sync(60);
    host.FollowToday();
    Check(host.Day == now.Date && task.Day == start.Date, "跟随午夜跨天，保留任务计划日期");
    Check(host.DailySeconds(start) == 17 && host.DailySeconds(now) == 43, "跨日按午夜精确切分");
    Check(host.TaskSeconds(task.Id, start) + host.TaskSeconds(task.Id, now) == 60, "跨天不重复计时");
    host.Finish(60);
    host.SelectDay(start.Date);
    now = now.AddDays(1);
    host.FollowToday();
    Check(host.Day == start.Date, "查看历史时不强制切换日期");
}

// 不足一秒的余量累积成整秒时，前后两段不得出现重叠。
{
    now=start;
    var host=new PlannerHost(()=>now);
    host.Begin(null,"频繁暂停");
    now=start.AddMilliseconds(900);host.Pause(0);
    now=start.AddSeconds(2);host.Resume();
    now=start.AddMilliseconds(2200);host.Pause(1);
    now=start.AddMilliseconds(2300);host.Resume();
    now=start.AddSeconds(5);host.Finish(3);
    Check(host.Data.Entries.Count==2 && host.Data.Entries[0].End<=host.Data.Entries[1].Start &&
        host.DailySeconds(now)==3,"快速暂停后不重叠，累计整秒不丢失");
}

// 计划允许重叠。实际时段左闭右开，仅允许端点相接。
{
    now = start;
    var host = new PlannerHost(() => now);
    PlanEntry Slot(int left, int right, bool focus = true) =>
        new() { Start = now.AddSeconds(left), End = now.AddSeconds(right), Focus = focus };
    bool Allowed(PlanEntry item) => host.PutEntry(item, out _);
    Check(Allowed(Slot(-200, -100)), "新建实际专注");
    Check(Allowed(Slot(-200, 20, false)) && Allowed(Slot(-110, 45, false)), "计划可重叠并可跨入未来");
    Check(!Allowed(Slot(-300, -150)) && !Allowed(Slot(-150, -50)) &&
          !Allowed(Slot(-199, -101)) && !Allowed(Slot(-400, -10)), "实际专注拒绝相交、包含和被包含");
    Check(!Allowed(Slot(-1, 1)) && !Allowed(Slot(1, 2)) && !Allowed(Slot(-1, -1)) && !Allowed(Slot(0, -1)),
        "拒绝未来、零长和反向专注");
    Check(Allowed(Slot(-300, -200)) && Allowed(Slot(-100, 0)), "相邻边界不算重叠");
    Check(host.DailySeconds(now) == 300 && host.Earned == 5, "仅实际专注计入统计和齿轮");
    var record = host.Data.Entries[0].Copy();
    record.End = record.End.AddSeconds(1);
    Check(!Allowed(record) && host.DailySeconds(now) == 300, "校准冲突时保留原数据");
    host.DeleteEntry(record.Id);
    Check(host.DailySeconds(now) == 200 && host.Earned == 3, "删除记录同步校准统计与齿轮");
}

{
    var host = new PlannerHost(() => now);
    host.Data.Target = -1;
    host.Found();
    var task = Sample(host);
    int rewards = 0;
    host.Reward += (_, _) => rewards++;
    task.Done = true;
    host.Save();
    host.Save();
    Check(task.CompletedAt == now && host.Earned == 5 && host.TodayGears == 5 && rewards == 1,
        "完成只奖励一次，重复保存不叠加");
    task.Done = false;
    host.Save();
    Check(task.CompletedAt == null && host.Earned == 0 && host.Balance == 0, "取消完成回收奖励");
    int price = host.Cost(1);
    Check(price == 8 && host.Levels[0] == 1 && host.Levels[1] == 0 && host.Spent == 0, "建筑初始状态");
    host.Commission(1);
    Check(host.Data.Target == 1 && host.Data.Builds.Count == 0, "齿轮不足时仅挂图纸");
    host.Commission(1);
    Check(host.Data.Target == -1, "可撤下图纸");
    host.Commission(1);
    host.Begin(task.Id, task.Title);
    now = now.AddSeconds(179);
    host.Sync(179);
    Check(host.Earned == 2 && host.Spent == 0, "按总秒数累计整分钟齿轮");
    now = now.AddSeconds(1);
    host.Finish(180);
    task.Done = true;
    host.Save();
    Check(host.Earned == price && host.Spent == price && host.Balance == 0 && host.Levels[1] == 1 &&
          host.Data.Target == -1 && host.Data.Builds.Count == 1, "完成任务触发自动施工并扣费");
    task.Done = false;
    host.Save();
    Check(host.Earned == 3 && host.Spent == price && host.Levels[1] == 1, "撤销后保留已建建筑和实际花费");
    task.Done = true;
    host.Save();
    Check(host.Balance == 0 && host.Data.Builds.Count == 1, "重新勾选不重复获利");
    int upgrade = host.Cost(1);
    host.Begin(null, "临时专注");
    now = now.AddMinutes(upgrade);
    host.Finish(upgrade * 60);
    host.Commission(1);
    Check(host.Levels[1] == 2 && host.Spent == price + upgrade && host.Balance == 6, "升级按本级价格扣费，额外保留三批驳船收益");
    host.Commission(2);
    host.Begin(null, "临时专注");
    int cost = host.Cost(2);
    now = now.AddMinutes(cost);
    host.Sync(cost * 60);
    Check(host.Levels[2] == 1 && host.Working && host.Balance == 8, "实时达到目标自动施工，累计四批货运");
    host.Finish(cost * 60);
}

{
    now=start;
    var host=new PlannerHost(()=>now);
    host.Data.Target=-1;
    host.Found();
    host.Dispatch(2);
    Check(host.Data.Route==0 && !host.Install(0),"未解锁空运且未攒够装配费用");
    host.Begin(null,"河运");now=now.AddMinutes(12);host.Finish(720);
    Check(host.CargoGears()==2 && host.Earned==14 && host.TodayGears==14 && host.RoundGears==14,"十二分钟首批河运与计时收益");
    Check(host.Install(0) && !host.Install(0) && host.Balance==5 && host.Efficiency(0)==105,"副飞轮一次扣费、全线生效");
    Check(!host.Install(1) && !host.Install(2) && host.Cargo(0)==72000,"装配等级限制且不追溯发货");
    var edited=host.Data.Entries.Single().Copy();edited.Start=edited.Start.AddMinutes(1);
    Check(host.PutEntry(edited,out _) && host.CargoGears()==0 && host.Balance==2,"缩短用时回收货运收益");
    edited.Start=edited.Start.AddMinutes(-10);
    Check(host.PutEntry(edited,out _) && host.Cargo(0)==72000,"手动增加时长不额外装货");
    var record=new PlanEntry{Start=now.AddHours(-4),End=now.AddHours(-1),Focus=true};
    Check(host.PutEntry(record,out _) && host.CargoGears()==2,"补记不推进任何线路");
    host.Commission(3);host.Commission(5);
    host.Dispatch(1);host.Begin(null,"列车");host.Dispatch(2);
    Check(host.LiveRoute==1 && host.Data.Route==2,"进行中的线路不被改派");
    now=now.AddMinutes(18);host.Pause(1080);now=now.AddHours(1);host.Resume();
    Check(host.LiveRoute==2 && host.Cargo(2)==0 && host.CargoGears()==6,"续计启用新线路，暂停不产货");
    now=now.AddMinutes(28);host.Finish(2760);
    Check(host.CargoGears()==13,"三条线路独立累计");
    Check(host.SaveLayout([4,1,0,3,2,5]) && !host.SaveLayout([1,0,2,3,4,5]) && !host.SaveLayout([0,1,0,3,4,5]),"保护固定站点和地块唯一性");
}

{
    now=start;
    var game=new PlannerHost(()=>now);
    Check(!game.Data.Founded && game.Levels.Sum()==0 && !game.Zone([(0,3)],1,0,out _),"空岛需从第一间工坊开工");
    game.Found();
    Check(game.Levels.Sum()==1 && game.Data.Target==-1 && game.FundLeft==12 && game.Balance==0,"免费工坊不透支也不强制选择目标");
    Check(game.Zone([(1,4)],2,3,out _) && game.Town.Offline==1 && game.Town.Population==0,"断轨居住舱保留规划，不提供人口");
    Check(game.Zone([(0,2),(0,3),(0,4),(0,4),(0,5)],1,0,out _) && game.Town.Connections==1 &&
        game.Town.Population==12 && game.Town.RoadCount==3 && game.FundLeft==5 && game.Town.At(1,4)?.Facing==3,"拖线去重，码头不扣费，桥梁按三枚计价");
    Check(!game.Zone([(1,5),(-1,5)],7,0,out _) && game.Town.Buildings==1 && game.Town.Cost==7,"批量操作预算不足不做部分扣款");
    Check(!game.Zone([(0,0),(0,3),(0,4),(99,99)],2,0,out _) && !game.Zone([(7,7)],6,0,out _),"保护河心岛、已建设用地、地图外和远岸水轮泵");
    var growth=new PlanEntry{Start=now.AddMinutes(-12),End=now,Focus=true};
    Check(game.PutEntry(growth,out _) && game.Town.At(1,4)?.State=="五格内需要机械花园","居住舱需邻近机械花园");
    Check(game.Zone([(-1,4)],8,1,out _) && game.Town.Population==24,"机械花园启用即重新计算居住舱升级");
    growth.Start=now.AddMinutes(-45);
    Check(game.PutEntry(growth,out _) && game.Town.At(1,4)?.State=="七格内需要电车站","三级需要电车");
    Check(game.Zone([(1,5)],7,0,out _) && game.Town.Population==36 && game.Town.TrafficBonus==3 && game.Balance==41,"电车加入居住舱升级并加速货运");
    Check(game.Zone([(0,3)],0,0,out _) && game.Town.Population==0 && game.Town.Offline==3 && game.Town.TrafficBonus==0,"拆桥切断服务");
    game.UndoPlan();
    Check(game.Town.Population==36 && game.Balance==41,"撤销后恢复接驳、楼龄和余额");
    game.Zone([(0,5),(1,5),(1,4),(-1,4),(0,3),(0,4)],0,0,out _);
    Check(game.Town.Buildings==0 && game.Town.RoadCount==0 && game.FundLeft==12 && game.Balance==45,"拆除不能套取补贴");
    var town=new MetroMap([new(0,3,1,0,0),new(0,4,1,0,0),new(0,5,1,0,0),new(0,6,1,0,0),
        new(1,4,10,0,0),new(1,5,10,0,0),new(1,6,2,0,0)],0,true);
    Check(town.Offline==1 && town.Used==10 && town.Population==90 && !town.At(1,6)!.Operating,"水电分给最早建成的街区");
    var demo=MetroMap.Showcase();
    Console.WriteLine($"预览有 {demo.Buildings} 座建筑、{demo.RoadCount} 格铁轨，{demo.Offline} 座待投用，水电消耗 {demo.Used}，供水 {demo.Water}，动力 {demo.Power}。");
    Check(demo.Connections==4 && demo.Buildings>220 && demo.RoadCount>300 && demo.Offline==0,"样板城连接四座桥，轨道网水电覆盖全城");
    Check(demo.Cells.Where(c=>c.Kind>1).All(c=>c.Served(1)) && demo.Cells.Where(c=>c.Kind==2 && c.Level==3).All(c=>c.Served(8) && c.Served(7)),
        "铁轨、机械花园和电车图层与实际运营一致");
    var late=new PlannerHost(()=>now);
    late.Begin(null,"计时中建城");late.Found();
    Check(late.LiveRoute==-1 && late.LiveEfficiency==100,"计时中创立工坊需等下一段发货，调度可正常估时");
    now=now.AddMinutes(12);late.Pause(720);late.Resume();
    Check(late.Cargo(0)==0 && late.LiveRoute==0,"空岛时段不追发货运");
    now=now.AddMinutes(12);late.Finish(1440);
    Check(late.CargoGears()==2,"建城后继续计时正常发货");
    late.Zone([(0,3),(0,4),(0,5),(0,6)],1,0,out _);
    late.Zone([(1,4),(1,5)],10,0,out _);
    late.Zone([(1,4),(1,5)],0,0,out _);
    late.Commission(3);
    late.UndoPlan();
    Check(late.Town.Buildings==0 && late.Balance==8,"拆除后已将退料花在地标上时不能透支撤销");
}

// 每次创建独立目录，避免读写真实的清单数据。
var folder = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "planner-fixture-" + Guid.NewGuid().ToString("N")));
var file = Path.Combine(folder.FullName, "planner.json");
try
{
    now = start;
    PlannerHost Open() => new(() => now, file);
    var host = Open();
    host.Found();host.Commission(1);
    var task = Sample(host);
    host.Data.CountUp = true;
    host.Begin(task.Id, task.Title);
    now = now.AddMinutes(8);
    host.Finish(480);
    task.Done = true;
    host.Save();
    Check(host.Warning.Length == 0 && File.Exists(file), "首次写盘");
    var next = Open();
    var copy = next.Data.Tasks.Single();
    Check(copy.Id == task.Id && copy.GroupId == next.Data.Groups[0].Id && copy.Day == task.Day &&
          copy.Steps.Count == 2 && copy.Steps[0].Done && !copy.Steps[1].Done && copy.CompletedAt == now &&
          copy.Description == task.Description && next.Data.CountUp, "重新加载分组、任务、子项和偏好");
    Check(next.TaskSeconds(task.Id) == 480 && next.Levels[1] == 1 && next.Balance == 5, "重新加载时间和施工记录");
    var data=next.Data;
    File.WriteAllText(file,System.Text.Json.JsonSerializer.Serialize(new{data.Groups,data.Tasks,data.Entries,data.Builds,data.CountUp,data.Target}));
    next=Open();
    Check(next.Data.Founded && next.Data.Lots.Count==0 && next.Levels.SequenceEqual(host.Levels) && next.Balance==5 &&
          next.TaskSeconds(task.Id)==480,"旧存档迁移保留任务和工坊进度");
    next.Zone([(0,3),(0,4)],1,0,out _);next.Zone([(1,4)],2,1,out _);
    next=Open();
    Check(next.Town.Population==12 && next.Town.At(1,4)?.Facing==1 && next.Balance==5 && next.FundLeft==6,"重新加载桥梁、居住舱、朝向与补贴");
    var userColor=new PlanEntry{Title="机芯装配",TaskId=copy.Id,Start=now,End=now.AddMinutes(40),Color=PlannerHost.Palette[4]};
    Check(next.PutEntry(userColor,out _),"为单条计划设置独立颜色");
    next.Save();next=Open();
    var reloaded=next.Data.Entries.Single(e=>e.Id==userColor.Id);
    var timed=next.Data.Entries.Single(e=>e.Focus);
    var owner=next.TaskById(copy.Id)!;
    Check(next.EntryColor(reloaded)==userColor.Color && next.EntryColor(timed)==next.Data.Groups[0].Color,"重启后保留手选色，旧记录自动跟随分组");
    owner.GroupId=next.Data.Groups[1].Id;
    Check(next.EntryColor(reloaded)==userColor.Color && next.EntryColor(timed)==next.Data.Groups[1].Color,"跨组拖动仅更新自动颜色");
    next.Data.Groups[1].Color="#6B9385";
    Check(next.EntryColor(timed)=="#6B9385","修改分组颜色同步更新已关联的计时记录");
    reloaded.Color=null;
    Check(next.EntryColor(reloaded)=="#6B9385","取消独立配色恢复自动");
    reloaded.Color="超出范围";
    Check(next.PutEntry(reloaded,out _) && next.Data.Entries.Single(e=>e.Id==userColor.Id).Color==null,
        "无效色值不会进入渲染器");
    next.DeleteEntry(userColor.Id);
    owner.GroupId=next.Data.Groups[0].Id;
    next.Save();

    next.Begin(null, "中断测试");
    now = now.AddSeconds(10);
    next.Sync(10);
    now = now.AddSeconds(7);
    next.Sync(17);
    now = now.AddHours(5);
    var recovered = Open();
    Check(!recovered.InProgress && !recovered.Working && recovered.Recovery.Length > 0 &&
          recovered.Data.Entries.All(e => !e.Running), "中断恢复后停止计时");
    Check(recovered.Data.Entries.Last().Seconds == 10 && recovered.DailySeconds(start) == 490, "仅恢复至最后保存点");
    Check(Open().Recovery.Length == 0, "中断恢复只提示一次");
    recovered.Begin(null, "未满首个保存点");
    var restart = Open();
    Check(restart.Data.Entries.Count == 2, "中断时剔除零秒时段");

    restart.Data.Tasks.Single().Title = "可用备份";
    restart.Save();
    restart.Data.Tasks.Single().Title = "最新主文件";
    restart.Save();
    Check(Open().Data.Tasks.Single().Title == "最新主文件", "优先读取正常主文件");
    File.WriteAllText(file, "{invalid");
    var fallback = Open();
    Check(fallback.Recovery.Length > 0 && fallback.Data.Tasks.Single().Title == "可用备份", "主文件损坏时回退到备份");
    fallback.Save();
    Check(Open().Data.Tasks.Single().Title == "可用备份" && Open().Recovery.Length == 0, "从备份恢复后可正常保存");
    File.WriteAllText(file, "{invalid");
    File.WriteAllText(file + ".bak", "{also-invalid");
    var protectedHost = Open();
    protectedHost.Save();
    Check(protectedHost.Warning.Length > 0 && File.ReadAllText(file) == "{invalid" &&
          File.ReadAllText(file + ".bak") == "{also-invalid", "主备均损坏时保护原文件");
}
finally
{
    foreach (var ext in new[] { "", ".bak", ".tmp" }) File.Delete(file + ext);
    folder.Delete();
}

GearTests.Run(Check);
SpireTests.Run(Check);
ResidentTests.Run(Check);
Console.WriteLine($"PASS PlannerTests ({checks} checks)");
