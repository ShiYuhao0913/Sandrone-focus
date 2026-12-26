namespace Atelier;

internal partial class MainWindow
{
    private readonly ActivityCounter activityCounter=new();
    private GearMeter? gearMeter;
    private long openingForecast;
    private string? gearKind;
    private int gearIdle;
    private GearMeter OptionsForRound()
    {
        int steps=planner.TaskById(selectedTask)?.Steps.Where(s=>!s.Done && !string.IsNullOrWhiteSpace(s.Title))
            .Select(s=>s.Title.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Take(4).Count()??0;
        return new GearMeter(GearMode.SelectedIndex,GearDifficulty.SelectedIndex,steps,prefs.Rules.IdleSeconds)
        {
            Vote=i=>i>=0 && i<session.Items.Count?session.Items[i].Vote:0
        };
    }
    private GearReport GearEstimate(int minutes)=>planner.Project(OptionsForRound(),minutes,5);
    private GearReport GearNow()
    {
        bool canComplete=session.Phase==Phase.Review
            ? planner.TaskById(ReviewedId) is {Done:false} || (CanAddQuickGoal && CompleteQuickGoal.IsChecked==true)
            : planner.TaskById(reviewTask) is not {Done:true};
        return planner.RoundReport(canComplete?5:0);
    }
    private void StartCounting()
    {
        gearKind=null;gearIdle=0;
        if(!test && GearCounting.IsChecked==true && !activityCounter.Start(this))
            Notify("未获得键鼠计数，本轮改按窗口和时长评估。");
    }
    private void RecordActivity(Candidate? hit=null)
    {
        if(gearMeter==null)return;
        if(session.Phase==Phase.Working)
        {
            gearKind=session.Current?.Kind;
            gearIdle=session.Last?.IdleSeconds??0;
        }
        var (keys,clicks)=activityCounter.Drain();
        gearMeter.Observe(session.Elapsed,gearKind,gearIdle,keys,clicks,activityCounter.Available,
            hit is {Info.Encouragement:false}?session.Items.Count-1:-1);
    }
    private void SuspendCounting()
    {
        RecordActivity();
        activityCounter.Stop();
        gearMeter?.Split();
        gearKind=null;gearIdle=0;
    }
    private void RevalueRound()
    {
        if(gearMeter!=null)
        {
            gearMeter.Missed=session.Missed;
            planner.ReviseAssessment();
        }
        DrawReview();
    }
}
