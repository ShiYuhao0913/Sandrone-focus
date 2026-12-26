using Atelier;

internal static class GearTests
{
    public static void Run(Action<bool,string> check)
    {
        var now=new DateTime(2026,1,1,10,0,0);
        var basic=new PlannerHost(()=>now);
        foreach(var (m,wanted) in new[]{(1,1),(4,4),(5,6),(15,19),(25,32),(45,58),(60,78),(240,312)})
        {
            var result=basic.Project(new(0,0,0),m,5);
            check(result.Base==m && result.Total==wanted && result.Completion==5,"满分预估与验收分开 "+m);
        }
        GearReport Simulate(int mode=0,int difficulty=0,int steps=0,bool enabled=true,string? kind="study",
            int idle=0,int keys=1,int clicks=0,bool burst=false,int missed=0)
        {
            var host=new PlannerHost(()=>now);
            var meter=new GearMeter(mode,difficulty,steps){Missed=missed};
            host.Begin(null,"模拟",meter);
            for(int i=1;i<=1500;i++)
                meter.Observe(i,kind,idle,!burst?keys:i==1?9000:0,clicks,enabled,i==1 && kind=="game"?0:-1);
            host.Sync(1500);
            var live=host.RoundReport();
            check(host.Earned==live.Base,"进行中只把基础加入余额");
            host.Finish(1500);
            var report=host.RoundReport();
            check(host.Earned==live.Total && report.Total==live.Total,"预结算与实发一致");
            return report;
        }
        var perfect=Simulate();
        check(perfect is {Score:100,Total:32,QualityBonus:7,ActiveBlocks:50,Keys:1500,Streak:1500},"满分测试");
        var boosted=Simulate(1,2,9);
        check(boosted.DifficultyBonus==4 && boosted.Total==36 && boosted.Score==100,"难度与子任务封顶");
        check(Simulate(1,0,0,true,"study",0,0,1) is {Score:100,Clicks:1500},"鼠标分布可独立贡献");
        check(Simulate(burst:true).Score<perfect.Score && Simulate(keys:9999,clicks:999).Total==32,"突发点击不能替代持续工作，饱和后无收益");
        check(Simulate(2,keys:0).Score==90 && Simulate(2,keys:0,enabled:false).Score==100,"采集不可用时中性处理");
        check(Simulate(3,idle:600,keys:0).Score==100 && Simulate(4,idle:600,keys:0).Score==100,"阅读听课不要求输入");
        check(Simulate(1,idle:600,keys:0) is {Score:0,IdleSeconds:1500,Base:12,Away:1},"互动任务长空闲只计半速");
        check(Simulate(kind:"game",keys:50,clicks:50) is {Alerts:1,Total:0,ActiveBlocks:0},"游戏里操作不能刷奖励");
        check(Simulate(kind:null) is {Coverage:0,Score:0,QualityBonus:0},"缺失样本不冒充满分");
        check(Simulate(missed:1).Score<100,"漏报参与评分");
        var vote=0;
        var capture=new GearMeter(0,0,0){Vote=_=>vote};
        var h=new PlannerHost(()=>now);
        h.Begin(null,"工作",capture);
        for(int i=1;i<=600;i++)capture.Observe(i,i<=300?"feed":"study",0,1,0,true,i==1?0:-1);
        now=now.AddMinutes(10);h.Finish(600);
        check(h.RoundReport() is {OffSeconds:300,StudySeconds:300,Alerts:1,Base:5},"按分心时长扣除");
        vote=-1;h.ReviseAssessment();
        check(h.RoundReport() is {Score:100,OffSeconds:0,Alerts:0,Total:13},"纠正误判恢复工作与奖励");
        vote=1;h.ReviseAssessment();check(h.RoundGears==5,"重复纠正不叠加");
        vote=-1;h.ReviseAssessment();
        var row=h.RoundEntries.Single().Copy();
        row.End=row.Start.AddMinutes(5);
        check(h.PutEntry(row,out _) && h.Earned==6 && h.RoundReport().StudySeconds==300,"复盘前缩短校准只折减一次");
        h.ClearAssessment();
        now=now.AddMinutes(30);row.End=now;
        check(h.PutEntry(row,out _) && h.Earned==13,"拉长不能超过实测收益");
        h.DeleteEntry(row.Id);check(h.Earned==0,"删除时同步回收所有奖励");
        var undecided=new GearMeter(0,0,0){Vote=_=>vote};
        vote=0;
        h.Begin(null,"未知用途",undecided);
        for(int i=1;i<=120;i++)undecided.Observe(i,"chatcheck",0,0,0,true,i==1?0:-1);
        h.Finish(120);
        check(h.RoundReport() is {Alerts:0,OffSeconds:0,Base:2,QualityBonus:0},"用途询问不算分心");
        vote=1;h.ReviseAssessment();
        check(h.RoundReport() is {Alerts:1,OffSeconds:120,Base:0},"主动确认闲聊后回收基础");
        var partial=new GearMeter(0,0,0);
        h.Begin(null,"采集中断",partial);
        partial.Observe(150,"study",0,640,12,true);
        for(int i=151;i<=300;i++)partial.Observe(i,"study",0,1,0,true);
        h.Finish(300);
        check(h.RoundReport() is {Coverage:50,StudySeconds:150,QualityBonus:0,Keys:150},"长时间采集中断不倒填按键或满分");
        now=new DateTime(2026,3,2,23,55,0);
        var path=Path.Combine(AppContext.BaseDirectory,"sandrone-test-"+Guid.NewGuid().ToString("N")+".json");
        try
        {
            var disk=new PlannerHost(()=>now,path);
            var good=new GearMeter(3,0,0);
            disk.Found();
            var expected=disk.Project(good,12,0);
            disk.Begin(null,"跨日",good);
            for(int i=1;i<=720;i++)good.Observe(i,"study",400,0,0,false);
            now=now.AddMinutes(12);disk.Finish(720);
            check(disk.Earned==expected.Total && disk.RoundGears==expected.Total && expected.Cargo==2,"预估含真实线路");
            var again=new PlannerHost(()=>now,path);
            check(again.TodayGears==11 && again.Earned==17,$"跨日基础、品质和货运及重启一致 {again.TodayGears}/{again.Earned} / {disk.Earned} {disk.Warning}");
            check(!File.ReadAllText(path).Contains("Clicks") && !File.ReadAllText(path).Contains("Keys"),"不落盘键鼠次数");
            var next=new GearMeter(0,0,0);
            var prior=again.Earned;
            again.Begin(null,"两段",next);
            for(int i=1;i<=150;i++)next.Observe(i,"study",0,1,0,true);
            now=now.AddSeconds(150);next.Split();again.Pause(150);
            now=now.AddMinutes(30);again.Resume();
            for(int i=151;i<=300;i++)next.Observe(i,"study",0,1,0,true);
            now=now.AddSeconds(150);again.Finish(300);
            check(again.RoundReport() is {Streak:150,StudySeconds:300,Score:90} && again.RoundGears==again.Earned-prior,
                "暂停不生产，打断连续段，续计跨段统一结算");
        }
        finally
        {
            foreach(var ext in new[]{"",".bak",".tmp"})File.Delete(path+ext);
        }
    }
}
