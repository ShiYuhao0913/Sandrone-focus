namespace Atelier;

internal sealed partial class PlannerHost
{
    private GearMeter? meter;
    private GearReport assessed=new();
    private const long Unit=60000;

    // 保存本轮每一段的份额。改短按比例扣减，改长不能凭空获得计时器未观察到的奖励。
    private static long Units(PlanEntry e,int column,long? limit=null)
    {
        if(!e.Focus)return 0;
        long seconds=limit.HasValue?Math.Min(e.Seconds,limit.Value):e.Seconds;
        if(e.Gears is not {} g || !e.Automatic)return column==0?seconds*1000:0;
        if(e.RunSeconds<=0)return 0;
        long amount=column switch {0=>g.Credit,1=>g.Quality,_=>g.Effort};
        long bounded=Math.Clamp(amount,0,Math.Min(e.RunSeconds,315537897599L)*1000);
        return (long)((decimal)bounded*Math.Min(seconds,e.RunSeconds)/e.RunSeconds);
    }
    private long Bank(int column,bool omitRound=false,DateTime? excludeDay=null)
    {
        long sum=0;
        foreach(var e in Data.Entries)
        {
            if(!e.Focus || omitRound && round.Contains(e.Id))continue;
            long credit=Units(e,column);
            if(excludeDay is {} day && e.On(day)>0)
            {
                long to=(long)Math.Max(0,(day.AddDays(1)-e.Start).TotalSeconds);
                long from=(long)Math.Max(0,(day-e.Start).TotalSeconds);
                credit-=Units(e,column,to)-Units(e,column,from);
            }
            sum+=credit;
        }
        return sum;
    }
    private long Accrued(DateTime? excludeDay=null)
        =>Bank(0,false,excludeDay)/Unit+Bank(1,false,excludeDay)/Unit+Bank(2,false,excludeDay)/Unit;

    private void UpdateEvidence()
    {
        if(meter==null)return;
        var items=RoundEntries.OrderBy(x=>x.MeterOffset).ToList();
        assessed=meter.Measure(items);
        // 进行中只让已取得的基础和实际货运参与自动施工，浮动加成在结束时入账。
        if(InProgress)
        {
            long quality=0,effort=0;
            foreach(var e in items)
            {
                quality+=Units(e,1);effort+=Units(e,2);
                e.Gears=e.Gears! with{Quality=0,Effort=0};
            }
            assessed.QualityBonus=(Bank(1,true)%Unit+quality)/Unit;
            assessed.DifficultyBonus=(Bank(2,true)%Unit+effort)/Unit;
        }
    }
    public void ReviseAssessment()
    {
        if(meter==null)return;
        UpdateEvidence();
        Save();
    }
    public void ClearAssessment()=>meter=null;
    public GearReport RoundReport(int completion=0)
    {
        long Increase(int c)=>Bank(c)/Unit-Bank(c,true)/Unit;
        return assessed with {
            Completion=completion,Base=Increase(0),Cargo=CargoGears()-CargoGears(true),
            QualityBonus=InProgress?assessed.QualityBonus:Increase(1),
            DifficultyBonus=InProgress?assessed.DifficultyBonus:Increase(2)
        };
    }
    public GearReport Project(GearMeter settings,int minutes,int completion)
    {
        var ideal=settings.Ideal(minutes);
        long cargo=0;
        if(Data.Founded)
        {
            int route=OpenRoute(Data.Route)?Data.Route:0;
            long size=CargoSize(route);
            cargo=(Cargo(route)%size+ideal.Credit/1000*Efficiency(route))/size*CargoValue[route];
        }
        return new GearReport{
            Seconds=ideal.Credit/1000,Score=100,Coverage=100,Completion=completion,Cargo=cargo,
            Base=(Bank(0)%Unit+ideal.Credit)/Unit,QualityBonus=(Bank(1)%Unit+ideal.Quality)/Unit,
            DifficultyBonus=(Bank(2)%Unit+ideal.Effort)/Unit
        };
    }
}
