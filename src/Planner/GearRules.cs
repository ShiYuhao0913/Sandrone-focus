namespace Atelier;

// 只有折算结果存入日程。键鼠、前台分类、提醒和投票之间的关联仅在本轮内存中存在。
internal sealed record GearStamp(long Credit, long Quality, long Effort, int Score);
internal sealed record GearReport
{
    public long Base,QualityBonus,DifficultyBonus,Cargo,Seconds,OffSeconds,IdleSeconds,StudySeconds,Streak;
    public int Completion,Score,Mode,Difficulty,Alerts,Away,Keys,Clicks,ActiveBlocks,Blocks,Coverage;
    public bool InputAvailable;
    public string Tip="";
    public long Total=>Base+QualityBonus+DifficultyBonus+Cargo;
}

internal sealed class GearMeter(int mode,int difficulty,int steps,int idleThreshold=180)
{
    private const int Block=30000;
    private readonly int mode=Math.Clamp(mode,0,4),difficulty=Math.Clamp(difficulty,0,2);
    private readonly int steps=Math.Clamp(steps,0,4);
    private readonly int idleLimit=Math.Clamp(idleThreshold,60,1800);
    private bool Passive=>mode>=3;
    private enum State { Missing, Neutral, Work, Idle, Off }
    // 相同状态合并为短区间，不保留按键明细或具体时刻。
    private sealed class Slice(long start,long end,State state,int alert,int span,bool available)
    {
        public readonly long Start=start;
        public long End=end;
        public readonly State Kind=state;
        public readonly int Alert=alert,Span=span;
        public readonly bool Available=available;
        public int Keys,Clicks;
    }
    private readonly List<Slice> slices=[];
    private long cursor;
    private int lastAlert=-1,span;
    private string? lastKind;
    public Func<int,int> Vote {get;init;}=_=>0;
    public int Missed {get;set;}
    public void Split()
    {
        lastKind=null;lastAlert=-1;span++;
    }

    public void Observe(double elapsed,string? kind,int idle,int keys,int clicks,bool available,int alert=-1)
    {
        long end=(long)Math.Round(elapsed*1000);
        if(end<=cursor)return;
        if(lastKind!=kind){lastAlert=-1;lastKind=kind;}
        if(alert>=0)lastAlert=alert;
        bool strong=kind is "feed" or "game" or "chat";
        var state=kind switch{
            null or "unknown"=>State.Missing,
            _ when strong && lastAlert>=0=>State.Off,
            _ when !Passive && idle>=idleLimit=>State.Idle,
            "study"=>State.Work,
            _=>State.Neutral
        };
        // 一次卡顿后看到的窗口不能代表整个空档。
        if(end-cursor>2000){state=State.Missing;available=false;lastAlert=-1;}
        while(cursor<end)
        {
            long until=Math.Min(end,(cursor/Block+1)*Block);
            var prior=slices.LastOrDefault();
            if(prior==null || prior.Kind!=state || prior.Span!=span || prior.Available!=available ||
                prior.Alert!=lastAlert || prior.Start/Block!=cursor/Block)
            {
                prior=new Slice(cursor,until,state,lastAlert,span,available);
                slices.Add(prior);
            }
            prior.End=until;
            if(until==end && available)
            {
                prior.Keys+=Math.Clamp(keys,0,10000);
                prior.Clicks+=Math.Clamp(clicks,0,10000);
            }
            cursor=until;
        }
    }

    private sealed class Part(long duration)
    {
        public long Credit=duration,Work;
    }
    private sealed class Batch
    {
        public long Known,Countable;
        public double Press,Click;
    }
    private static int Percent(double value)=>(int)Math.Clamp(Math.Round(value*100,MidpointRounding.AwayFromZero),0,100);
    // 只在有明确工作证据的时间上发品质和难度奖，输入再多也无法把娱乐时间变成工作。
    private GearStamp Stamp(long credit,long work,int score,long totalMs)
    {
        int gain=totalMs>=300000 ? Math.Max(0,score-60):0;
        return new(credit,work*30*gain/4000,work*(difficulty*6+steps)*gain/4000,score);
    }
    public GearStamp Ideal(int minutes)
    {
        long ms=Math.Clamp(minutes,1,240)*60000L;
        return Stamp(ms,ms,100,ms);
    }
    public GearReport Measure(IReadOnlyList<PlanEntry> entries)
    {
        var report=new GearReport { Mode=mode,Difficulty=difficulty };
        var parts=new List<(PlanEntry Entry, Part Part)>();
        var bins=new Dictionary<long,Batch>();
        var alerts=new HashSet<int>();
        long duration=0,known=0,study=0,away=0,off=0,longest=0,streak=0;
        int previous=-1,index=0;
        bool idleBefore=false;
        foreach(var e in entries)
        {
            long start=e.MeterOffset*1000, end=start+Math.Min(e.Seconds,e.RunSeconds)*1000;
            var part=new Part(end-start);
            parts.Add((e,part));
            duration+=end-start;
            report.Seconds+=e.Seconds;
            streak=0;idleBefore=false;
            while(index<slices.Count && slices[index].End<=start)index++;
            for(int j=index;j<slices.Count && slices[j].Start<end;j++)
            {
                var s=slices[j];
                long ms=Math.Min(end,s.End)-Math.Max(s.Start,start);
                if(ms<=0)continue;
                if(previous!=s.Span){previous=s.Span;streak=0;idleBefore=false;}
                int vote=s.Alert<0?0:Vote(s.Alert);
                State state=vote<0?State.Work:vote>0?State.Off:s.Kind;
                if(s.Alert>=0 && state==State.Off)alerts.Add(s.Alert);
                if(state==State.Idle && !idleBefore)report.Away++;
                idleBefore=state==State.Idle;
                if(state==State.Off){off+=ms;part.Credit-=ms;}
                if(state==State.Idle){away+=ms;part.Credit-=ms/2;}
                streak=state==State.Work?streak+ms:0;
                longest=Math.Max(longest,streak);
                report.InputAvailable|=s.Available;
                double fraction=ms/(double)(s.End-s.Start);
                report.Keys+=(int)Math.Round(s.Keys*fraction);
                report.Clicks+=(int)Math.Round(s.Clicks*fraction);
                if(state==State.Missing)continue;
                known+=ms;
                long block=s.Start/Block;
                if(!bins.TryGetValue(block,out var bin))bins[block]=bin=new();
                bin.Known+=ms;
                if(state!=State.Work)continue;
                study+=ms;part.Work+=ms;
                if(!s.Available)continue;
                bin.Countable+=ms;
                bin.Press+=s.Keys*fraction;
                bin.Click+=s.Clicks*fraction;
            }
        }
        report.Alerts=alerts.Count;
        report.IdleSeconds=away/1000;report.OffSeconds=off/1000;
        report.StudySeconds=study/1000;report.Streak=longest/1000;
        report.Blocks=bins.Count;
        double input=0,countable=0;
        foreach(var b in bins.Values)
        {
            if(b.Press+b.Click>0)report.ActiveBlocks++;
            // 分块饱和。一次突发操作最多证明所在时间块有活动。
            double load=mode switch {1=>b.Press/24+b.Click/8,2=>b.Press/12+b.Click/6,_=>b.Press/12+b.Click/4};
            input+=Math.Min(1,load)*b.Countable;
            countable+=b.Countable;
        }
        long total=Math.Max(1,duration);
        report.Coverage=Percent(known/(double)total);
        double work=study/(double)total;
        double continuous=Math.Min(1,longest/(double)Math.Min(total,900000));
        double clean=1.0/(1+Math.Min(6,report.Alerts+Missed)*.65);
        double presence=1.0/(1+report.Away*.35);
        // 无法采集或任务以阅读为主时，把相应权重还给工作时长，避免无输入就判低质。
        double rhythm=Passive?work:(input+study-countable)/total;
        double points=40*work+20*continuous+15*work*clean+15*work*presence+10*rhythm;
        report.Score=(int)Math.Clamp(Math.Round(points,MidpointRounding.AwayFromZero),0,100);
        report.Tip=duration==0?"等待第一段专注记录":report.Coverage<50?"可判断的样本较少，未识别的时间只计基础奖励。":
            off>0?"确认分心的时段不计收益。误判可在下方纠正。":
            away>0?"长时间无操作按半速计时。阅读或听课可选对应类型。":
            duration<300000?"有效计时满 5 分钟后开始计算额外奖励。":
            report.Score<=60?"更多时间留在工作窗口，品质分超过 60 后可获加成。":
            report.Alerts+Missed==0?"「工序很稳。这批齿轮，值得刻上你的名字。」":"「回到工位就好，继续保持。」";
        foreach(var (e,part) in parts)
        {
            // 复盘前校准后只评价保留的区间。折回原始秒数的比例，防止账本再次折减。
            long kept=Math.Min(e.Seconds,e.RunSeconds);
            long Scale(long value)=>kept>0?(long)Math.Ceiling((decimal)value*e.RunSeconds/kept):0;
            e.Gears=Stamp(Scale(part.Credit),Scale(part.Work),report.Score,duration);
        }
        return report;
    }
}
