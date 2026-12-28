using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Media;

namespace Atelier;

internal partial class MainWindow
{
    private void LoadSettings()
    {
        if(VoiceList.Items.Count==0)
        {
            VoiceList.ItemsSource=Lines.Words.Values;
            VoiceList.SelectedIndex=0;
        }
        Volume.Value=prefs.Volume;
        SetOutputs(prefs.Device);
        Remember.IsChecked=prefs.Remember;
        HideOnStart.IsChecked=prefs.HideOnStart;
        ClosePolicy.SelectedIndex=(int)prefs.CloseAction;
        LoadRules(prefs.Rules);
        Erase.IsEnabled=prefs.History.Count!=0;
    }
    private void SetOutputs(string current)
    {
        var devices=test?new[]{"扬声器 · 本地测试"}:VoicePlayer.Devices();
        Output.ItemsSource=devices;
        Output.SelectedItem=devices.Contains(current)?current:null;
        if(Output.SelectedItem==null && (test || current.Length==0) && devices.Length>0) Output.SelectedIndex=0;
        Output.ToolTip=Output.SelectedItem ?? "请选择一个可用的输出设备";
    }
    private void RefreshDevices(object sender,EventArgs e) => SetOutputs(Output.SelectedItem as string??prefs.Device);
    private void VolumeChange(object sender,RoutedPropertyChangedEventArgs<double> e)
    {
        if(VolumeLabel!=null)VolumeLabel.Text=$"{e.NewValue:0}%";
    }
    private void TestVoice(object sender,RoutedEventArgs e)
    {
        if(player.IsPlaying) StopVoice();
        else if(VoiceList.SelectedIndex>=0) Play(Lines.Words.Keys.ElementAt(VoiceList.SelectedIndex),true);
    }
    private void LoadRules(Rules r)
    {
        Games.Text=r.Games; Feeds.Text=r.Feeds; Videos.Text=r.Videos; Study.Text=r.Study;
        GameSec.Text=r.GameSeconds.ToString(); FeedSec.Text=r.FeedSeconds.ToString();
        VideoSec.Text=r.VideoSeconds.ToString(); IdleSec.Text=r.IdleSeconds.ToString();
        Cooldown.Text=r.CooldownSeconds.ToString();
        RepeatSec.Text=r.RepeatSeconds.ToString();
    }
    private void ExplainInterval(object sender,TextChangedEventArgs e)
    {
        if(RepeatHint==null)return;
        RepeatHint.Text=int.TryParse(RepeatSec.Text,out int seconds) && seconds is >=10 and <=300
            ? $"持续分心时，间隔 {seconds} 秒、{FocusEngine.Interval(seconds,2)} 秒，再每 {FocusEngine.Interval(seconds,3)} 秒催一次。回到工作 3 秒后鼓励。"
            : "追催间隔可设为 10 至 300 秒。";
    }
    private void DefaultRules(object sender,RoutedEventArgs e) => LoadRules(new());
    private void ApplySettings(object sender,RoutedEventArgs e)
    {
        foreach(var box in new[]{GameSec,FeedSec,VideoSec,IdleSec,Cooldown})
        {
            if(int.TryParse(box.Text,out int seconds)&&seconds is >=2 and <=3600)continue;
            box.Focus();box.SelectAll();Notify("请将各项时间填为 2 至 3600 秒的整数。");return;
        }
        if(!int.TryParse(RepeatSec.Text,out int repeat)||repeat is <10 or >300)
        {RepeatSec.Focus();RepeatSec.SelectAll();Notify("追催间隔可填 10 至 300 秒的整数。");return;}
        prefs.Rules=new Rules {
            AllowedSites=prefs.Rules.AllowedSites,BlockedSites=prefs.Rules.BlockedSites,
            ReadBrowserDomain=prefs.Rules.ReadBrowserDomain,PersonalApps=prefs.Rules.PersonalApps,
            WatchChats=prefs.Rules.WatchChats,ReadChatText=prefs.Rules.ReadChatText,
            ChatSeconds=prefs.Rules.ChatSeconds,WorkTerms=prefs.Rules.WorkTerms,
            Games=Games.Text,Feeds=Feeds.Text,Study=Study.Text,Videos=Videos.Text,
            GameSeconds=int.Parse(GameSec.Text),FeedSeconds=int.Parse(FeedSec.Text),
            VideoSeconds=int.Parse(VideoSec.Text),IdleSeconds=int.Parse(IdleSec.Text),
            CooldownSeconds=int.Parse(Cooldown.Text),RepeatSeconds=repeat
        };
        StopVoice();
        if(Output.SelectedItem is string label) prefs.Device=label;
        outputLost=!test&&!VoicePlayer.IsAvailable(prefs.Device);
        prefs.Remember=Remember.IsChecked==true;
        if(session.Phase!=Phase.Review) SaveSummary.IsChecked=prefs.Remember;
        prefs.HideOnStart=HideOnStart.IsChecked==true;
        if(ClosePolicy.SelectedIndex>=0)prefs.CloseAction=(CloseBehavior)ClosePolicy.SelectedIndex;
        prefs.Volume=(int)Math.Round(Volume.Value);
        Save();
        SelectPage(0);
        Notify(!saved?"仅本次生效 · "+prefs.SaveError:outputLost?"语音设备不可用，其他设置已应用。":
            session.InProgress?"音量与输出已更新。新规则从下一轮生效。":
            prefs.UsingFallback?"设置已写入本机备用目录。":"设置已保存。");
    }
    private void EraseHistory(object sender,RoutedEventArgs e)
    {
        if(MessageBox.Show(this,"清空本机保存的全部自习汇总和便签？","工坊自习室",MessageBoxButton.YesNo,
            MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes) return;
        var prior=prefs.History;
        prefs.History=[];Save();
        if(!saved){prefs.History=prior;return;}
        Erase.IsEnabled=false;UsePrev.Visibility=Visibility.Collapsed;
        HistoryList.Children.Clear();Notify("本机的历史汇总已清空。");
    }

    private void MissPlus(object sender,RoutedEventArgs e){session.Missed=Math.Min(999,session.Missed+1);RevalueRound();}
    private void MissMinus(object sender,RoutedEventArgs e){session.Missed=Math.Max(0,session.Missed-1);RevalueRound();}
    private int CorrectedSeconds=>(int)Math.Min(int.MaxValue,planner.RoundEntries.Sum(e=>e.Seconds));
    private Guid? ReviewedId
    {
        get
        {
            var links=planner.RoundEntries.Select(e=>e.TaskId).Distinct().ToArray();
            return links.Length==1?links[0]:links.Length==0 && session.Elapsed<1?reviewTask:null;
        }
    }
    private bool CanAddQuickGoal=>reviewTask==null && planner.RoundEntries.Any() && planner.RoundEntries.All(e=>e.TaskId==null);
    private string ReviewedGoal=>ReviewedId is {} id && id!=reviewTask?planner.TaskById(id)?.Title??session.Goal:session.Goal;
    // 复盘时可以去日程改归属。用户勾选的只可能是当时看到的那一项任务。
    private Guid? completionTarget;
    private bool AddingQuickGoal=>AddQuickGoal.IsChecked==true && CanAddQuickGoal;
    private bool MarkingComplete=>CompleteTask.IsChecked==true && (completionTarget is {} id
        ? ReviewedId==id && planner.TaskById(id) is {Done:false}
        : AddingQuickGoal);
    private void QuickGoalChanged(object sender,RoutedEventArgs e)
    {
        if(!ready || session.Phase!=Phase.Review)return;
        RefreshTaskOptions();
        DrawGearView();
    }
    private void RefreshTaskOptions()
    {
        bool quick=CanAddQuickGoal;
        if(!quick && AddQuickGoal.IsChecked==true)AddQuickGoal.IsChecked=false;
        AddQuickGoal.Visibility=ShowIf(quick);
        var task=planner.TaskById(ReviewedId);
        Guid? target=task is {Done:false}?task.Id:null;
        bool canMark=target.HasValue || AddingQuickGoal;
        if(!canMark || target!=completionTarget)CompleteTask.IsChecked=false;
        completionTarget=target;
        CompleteTask.Visibility=ShowIf(canMark);
    }
    private void SaveRound(object sender,RoutedEventArgs e)
    {
        if(session.Phase!=Phase.Review)return;
        bool done=MarkingComplete;
        bool addTask=AddingQuickGoal;
        var finished=planner.TaskById(ReviewedId);
        if(done && finished is { Done:false } && finished.Steps.Any(s=>!s.Done) &&
            MessageBox.Show(this,"还有子任务未完成。一起勾选并完成整项任务吗？","验收工单",
                MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
        var next=Note.Text.Trim();
        bool keep=SaveSummary.IsChecked==true;
        if(keep)
        {
            var outcome=GearNow();
            prefs.History.Insert(0,new Summary(planner.Now,ReviewedGoal,CorrectedSeconds,
                session.Items.Count, session.Items.Count(x=>x.Vote==1),session.Items.Count(x=>x.Vote==-1),session.Missed,done || finished?.Done==true,next)
                {EntryIds=planner.RoundEntries.Select(e=>e.Id).ToArray(),
                    SettledGears=outcome.Total+outcome.Completion,Quality=outcome.Coverage>0?outcome.Score:null});
            Save();
            if(!saved){prefs.History.RemoveAt(0);return;}
        }
        StopAll();
        if(addTask)
        {
            finished=new PlanTask{GroupId=planner.Data.Groups[0].Id,Day=planner.Now.Date,
                Title=session.Goal,Minutes=session.CountingUp?Math.Clamp((int)Math.Ceiling(CorrectedSeconds/60.0),1,240):prefs.Minutes};
            planner.Data.Tasks.Add(finished);
            foreach(var entry in planner.RoundEntries.Where(e=>e.TaskId==null))entry.TaskId=finished.Id;
        }
        if(done && finished is {Done:false})
        {
            finished.Done=true;
            foreach(var step in finished.Steps)step.Done=true;
        }
        if(addTask || done)planner.Save();
        bool pending=finished is {Done:false};
        selectedTask=pending?finished!.Id:null;
        reviewTask=null;
        GoalInput.Text=pending && next.Length==0?finished!.Title:next;
        Note.Clear();
        planner.ClearAssessment();gearMeter=null;
        session.Reset(Now);
        GoalNow.Text="";GoalNow.ToolTip=Activity.ToolTip=null;
        EventList.Children.Clear(); ReviewGoal.Text=Activity.Text=Reason.Text=Counter.Text="";
        if(finished?.Done!=true)Line(16,true);
        SelectPage(0);
        Notify(pending?"本轮已保存，任务仍在待办中。可以继续专注，也可以切换任务。":
            done?"本轮已保存，任务已完成。":keep?"本轮汇总和专注日程已保存在本机。":"本轮已结束。可到日程查看或校准记录。");
    }
    private void DrawReview()
    {
        bool reviewing=session.Phase==Phase.Review;
        bool empty=session.Phase==Phase.Ready;
        ReviewTitle.Text=reviewing?"本轮复盘":empty?"自习记录":"本轮观察";
        var linked=reviewing?planner.TaskById(ReviewedId):null;
        ReviewGoal.Text=linked!=null && linked.Title!=ReviewedGoal?$"{linked.Title}　·　本轮目标　{ReviewedGoal}":
            reviewing?ReviewedGoal:session.Goal;
        ReviewGoal.Visibility=ShowIf(!empty);
        SummaryLine.Text=empty?"日程中可查看所有专注时段。这里单独保留你选择保存的最近 30 轮复盘汇总。"
            :$"本轮自习 {Duration(reviewing?CorrectedSeconds:(int)session.Elapsed)}　·　共 {session.Items.Count} 次候选提醒"+(session.Items.Count==0?"　·　没有触发提醒条件":"");
        ReturnButton.Visibility=ShowIf(!reviewing);
        MissRow.Visibility=ShowIf(!empty);
        FinishOptions.Visibility=ShowIf(reviewing);
        Receipt.Visibility=ShowIf(reviewing);
        HearBuildButton.Visibility=ShowIf(latestBuild.Length>0);
        if(reviewing)
        {
            RefreshTaskOptions();
            var today=planner.Now.Date;
            var seconds=planner.DailySeconds(today);
            var count=planner.Data.Tasks.Count(t=>t.Done && t.CompletedAt?.Date==today);
            ReceiptPicture.Content=new DayDistrict(today,seconds,count);
            ReceiptGears.Text=$"本轮所得  +{planner.RoundGears} 枚齿轮    ·    今日专注 {StatsPage.Time(seconds)}";
            ReceiptNote.Text=latestBuild.Length>0?latestBuild:
                planner.Data.Target is >=0 and var i?$"「再加工 {Math.Max(0,planner.Cost(i)-planner.Balance)} 枚齿轮，{PlannerHost.Sites[i]}就能开工了。」":
                "「图纸留在了工坊。下一张，你来挑。」";
        }
        DrawGearView();
        Misses.Text=session.Missed.ToString();
        EventList.Children.Clear();
        foreach(var item in session.Items.AsEnumerable().Reverse())
        {
            var row=new DockPanel {Margin=new Thickness(0,6,0,2)};
            Button vote(string text,int value)
            {
                var b=new Button { Content=(item.Vote==value?"✓ ":"")+text, FontSize=13, Padding=new Thickness(12,4,12,4),
                    Background=item.Vote==value?BrushOf("#EBF1F5"):Brushes.Transparent,
                    Margin=new Thickness(7,0,0,0), MinWidth=85 };
                b.Click+=(_,_)=>{item.Vote=item.Vote==value?0:value;RevalueRound();};
                DockPanel.SetDock(b,Dock.Right);return b;
            }
            row.Children.Add(vote("误判",-1));
            row.Children.Add(vote("提醒得对",1));
            string stage=item.Info.Audible?$"第 {item.Info.EpisodeCount} 次":"用途确认";
            row.Children.Add(new TextBlock {Text=$"{Duration(item.At)}　{item.Summary}　{stage} · {item.Delivery}", TextWrapping=TextWrapping.Wrap, FontSize=13});
            EventList.Children.Add(row);
        }
        HistoryList.Children.Clear();
        foreach(var h in prefs.History)
        {
            var body=new StackPanel();
            var duration=h.EntryIds is {Length:>0} ids && planner.Warning.Length==0?
                (int)Math.Min(int.MaxValue,planner.Data.Entries.Where(e=>e.Focus && ids.Contains(e.Id)).Sum(e=>e.Seconds)):h.Seconds;
            body.Children.Add(new TextBlock {Text=$"{h.Date:MM 月 dd 日　HH:mm}　·　{Duration(duration)}　·　{(h.Done?"已完成":"待继续")}",Style=(Style)FindResource("Hint")});
            body.Children.Add(new TextBlock {Text=h.Goal,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,6),Style=(Style)FindResource("Heading")});
            body.Children.Add(new TextBlock {Text=$"提醒 {h.Seen}　确认 {h.Right}　误判 {h.Wrong}　漏报 {h.Missed}",Style=(Style)FindResource("Hint")});
            if(h.SettledGears is {} amount)
                body.Children.Add(new TextBlock {Text=$"提交时合计 +{amount} 枚齿轮"+(h.Quality is {} q?$"    ·    专注品质 {q} / 100":""),
                    Foreground=BrushOf("#805222"),Margin=new Thickness(0,5,0,0)});
            if(!string.IsNullOrWhiteSpace(h.Note))body.Children.Add(new TextBlock {Text="下一步　"+h.Note,TextWrapping=TextWrapping.Wrap, Margin=new Thickness(0,7,0,0)});
            HistoryList.Children.Add(new Border {Style=(Style)FindResource("Panel"),Child=body,Margin=new Thickness(0,0,0,10)});
        }
    }
}
