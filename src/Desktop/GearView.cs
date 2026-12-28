using System.Windows;
using System.Windows.Automation;

namespace Atelier;

internal partial class MainWindow
{
    private void GearOptionChanged(object sender,RoutedEventArgs e)
    {
        if(ready) DrawGearView();
    }

    // 小窗口先给任务、收益与开始按钮留出空间，时钟和插画等比收窄。
    private void GearViewportChanged(object sender,SizeChangedEventArgs e)
    {
        if(e.NewSize.Height<=0 || GearHero==null)return;
        var h=Math.Clamp(e.NewSize.Height-355,126,230);
        bool compact=h<220;
        GearHero.Height=h;
        GearSignature.Visibility=ShowIf(!compact);
        GearHeroBody.Margin=compact?new Thickness(22,5,0,4):new Thickness(28,20,0,12);
        GearPortraitWidth.Width=new GridLength(Math.Min(h*1.25,Math.Max(140,e.NewSize.Width*.38)));
        GearClockFrame.MaxHeight=compact?Math.Clamp(h-72,54,103):double.PositiveInfinity;
        Meter.Margin=compact?new Thickness(0,2,8,3):new Thickness(0,6,8,14);
    }

    private static string GearParts(GearReport r)=>
        $"基础 {r.Base}   ·   品质 +{r.QualityBonus}   ·   难度 +{r.DifficultyBonus}   ·   货运 +{r.Cargo}";

    private string GearInputRecord(GearReport r)
    {
        if(!r.InputAvailable)return GearCounting.IsChecked==true?"本轮未取得键鼠计数":"本轮已关闭键鼠计数";
        var totals=$"按键 {r.Keys:N0} 次    ·    点击 {r.Clicks:N0} 次";
        if(r.Mode is 3 or 4)return totals+"    ·    键鼠活跃度不参与评分";
        return r.Blocks>0?totals+$"    ·    活跃时段 {r.ActiveBlocks}/{r.Blocks}（每段 30 秒）":totals;
    }

    private void DrawGearView()
    {
        if(!ready)return;
        bool settled=session.Phase==Phase.Review;
        GearReview.Visibility=ShowIf(session.Phase!=Phase.Ready);
        if(session.Phase==Phase.Ready)
        {
            GearAdvice.Visibility=Visibility.Collapsed;
            GearLiveHelp.IsChecked=GearReviewHelp.IsChecked=false;
            GearInputHint.Text=GearCounting.IsChecked!=true?"本轮不计数":
                GearMode.SelectedIndex is 3 or 4?"不影响评分":"仅计次数，不留键位";
            // 时长、难度、累计余量与货运都可能变化，预估使用实际结算公式。
            int.TryParse(Minutes.Text,out var selected);
            if(countingUp)selected=60;
            foreach(var (minutes,button) in timeButtons)
            {
                var option=GearEstimate(minutes);
                button.CommandParameter=$"+{option.Total} 齿轮";
                button.ToolTip=$"理想专注 {minutes} 分钟预计获得 {option.Total} 枚齿轮\n"+GearParts(option);
                AutomationProperties.SetName(button,$"{minutes} 分钟，预计 {option.Total} 枚齿轮");
            }
            if(selected is <1 or >240)
            {
                GearForecast.Text="待选时长";
                GearBreakdown.Text="输入 1 到 240 分钟，查看本轮预计收益。";
                return;
            }
            var plan=GearEstimate(selected);
            GearForecast.Text=countingUp?$"首小时预计 {plan.Total} 枚齿轮":$"满分预计 {plan.Total} 枚齿轮";
            GearForecast.ToolTip="按本轮全程专注和当前货运进度估算。实际收益取决于计时和复盘。";
            GearBreakdown.Text=GearParts(plan)+(plan.Completion>0?$"   |   验收另 +{plan.Completion}":"");
            return;
        }

        GearSetupHelp.IsChecked=false;
        var r=GearNow();
        string quality=r.Coverage>0 && r.Seconds>0?$"{r.Score}":"—";
        string away=r.Mode>=3?"":$"   ·   长空闲 {r.Away} 次";
        if(!settled)
        {
            GearLive.Text=$"当前 {r.Total} 枚 · "+(session.CountingUp?"首小时":"开工")+$"预计 {openingForecast} 枚";
            GearLive.ToolTip=GearParts(r)+"\n品质和难度加成在本轮结束时结算。";
            GearTrend.Text=$"品质 {quality} / 100   ·   分心提醒 {r.Alerts} 次{away}";
            GearEvidence.Text=GearInputRecord(r);
        }

        GearScore.Text=quality;
        GearScore.ToolTip="根据本轮可评估时段估算，满分 100。没有足够记录时显示横线。";
        GearCoverage.Text=$"可评估 {r.Coverage}%";
        GearLedger.Text=$"{GearMode.Text} · {GearDifficulty.Text}     {GearParts(r)}";
        GearObserved.Text=$"工作 {StatsPage.Time(r.StudySeconds)}    ·    最长连续 {StatsPage.Time(r.Streak)}    ·    分心 {StatsPage.Time(r.OffSeconds)}";
        GearInterruptions.Text=$"分心提醒 {r.Alerts} 次{away}"+(r.Mode>=3?"":$"，共 {StatsPage.Time(r.IdleSeconds)}");
        GearReviewInput.Text=GearInputRecord(r);
        GearAdvice.Text=r.Tip;
        GearAdvice.Visibility=ShowIf(!string.IsNullOrWhiteSpace(r.Tip));
        if(!settled)return;
        var task=planner.TaskById(ReviewedId);
        var cumulative=task!=null?$"任务累计专注 {StatsPage.Time(planner.TaskSeconds(task.Id))}    ·    ":"";
        var status=r.Completion>0?$"含完成奖励 {r.Completion} 枚":
            task?.Done==true?"任务已完成":
            task!=null || AddingQuickGoal?"保留待办，可继续专注":"仅记录本轮专注";
        GearChoices.Text=$"{cumulative}本轮合计 +{r.Total+r.Completion} 枚齿轮    ·    {status}";
        SaveRoundButton.Content=r.Completion>0?"保存并完成任务":"保存本轮";
    }
}
