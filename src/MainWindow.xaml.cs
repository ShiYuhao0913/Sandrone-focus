using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Interop;
using System.Windows.Automation;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Atelier;

internal partial class MainWindow : Window
{
    private readonly Session session=new();
    private readonly Preferences prefs;
    private readonly VoicePlayer player=new();
    private readonly DispatcherTimer heartbeat=new(){Interval=TimeSpan.FromMilliseconds(250)};
    private readonly bool test;
    private readonly Stopwatch watch=Stopwatch.StartNew();
    private readonly Dictionary<int,Button> timeButtons;
    private double Now => test ? testNow : watch.Elapsed.TotalSeconds;
    private int voiceId=1, tab, lastShown=-1;
    private bool ready, exiting, protectedDesktop, outputLost, saved=true;
    private double noticeUntil;
    private string notice="";
    private static Brush BrushOf(string hex)=> (Brush)new BrushConverter().ConvertFromString(hex)!;
    private static Visibility ShowIf(bool yes)=>yes ? Visibility.Visible : Visibility.Collapsed;
    private static string Duration(int seconds)=> $"{seconds/60:00}:{seconds%60:00}";

    public MainWindow(bool verify)
    {
        test=verify;
        prefs=test?new():Preferences.Load();
        InitializeComponent();
        WorkshopMark.Source=WorkshopIcon.Portrait;
        timeButtons=new() { [15]=D15,[25]=D25,[45]=D45,[60]=D60 };
        SetupPlanner();
        if(!test)
        {
            var area=SystemParameters.WorkArea;
            MinWidth=Math.Min(MinWidth,area.Width);
            MinHeight=Math.Min(MinHeight,area.Height);
            Height=Math.Min(Height,area.Height);
            Width=Math.Min(Width,area.Width);
            if(string.IsNullOrEmpty(prefs.Device)) prefs.Device=VoicePlayer.DefaultDevice();
            else outputLost=!VoicePlayer.IsAvailable(prefs.Device);
            InstallTray();
            SystemEvents.SessionSwitch+=OnSessionSwitch;
            SystemEvents.PowerModeChanged+=OnPower;
            SourceInitialized+=InstallHotKey;
            StateChanged+=WindowStateChanged;
            Application.Current.SessionEnding+=OnSessionEnding;
            heartbeat.Tick+=(_,_)=>Pulse();
            heartbeat.Start();
        }
        Minutes.Text=prefs.Minutes.ToString();
        GearCounting.IsChecked=prefs.CountActivity;
        GearMode.SelectedIndex=Math.Clamp(prefs.TaskMode,0,4);
        GearDifficulty.SelectedIndex=Math.Clamp(prefs.TaskDifficulty,0,2);
        ModePicker.SelectedIndex=(int)prefs.Mode;
        Line(1);
        ready=true;
        SelectPage(0);
        if(planner.Recovery.Length!=0)Notify(planner.Recovery,12);
        Loaded+=(_,_)=>GoalInput.Focus();
    }

    private void Save()
    {
        if(!test) saved=prefs.Save();
        FooterText();
    }

    private void Notify(string s, int length=5)
    {
        notice=s; noticeUntil=Now+length;
        FooterText();
    }
    private void FooterText()
    {
        Footer.ToolTip=prefs.StorageLabel+(prefs.SaveError.Length>0?" · "+prefs.SaveError:"");
        var t = planner.Warning.Length>0 ? planner.Warning
            : Now<noticeUntil ? notice
            : outputLost && prefs.Mode==Feedback.Voice ? "选定的语音输出不可用，已暂停语音。请到设置中重新选择。"
            : !saved ? "未保存 · "+prefs.SaveError
            : tab==2 && prefs.UsingFallback ? "设置保存在本机备用目录 · "+prefs.StorageLabel
            : tab==2 && prefs.SaveError.Length>0 ? prefs.SaveError
            : tab==5 ? "报备只在内存中有效，结束本轮后自动清除。"
            : tab==4 ? "仅自习时检查前台应用。不会保存浏览历史、窗口标题或网页内容。"
            : tab==3 ? "仅在本机运行   ·   不截图、不上传消息、不记录键盘输入"
            : tab==2 ? "清单和专注时段保存在本机。不会保存前台标题、截图或按键。"
            : tab==1 ? "实际专注已自动计入日程。复盘汇总单独保存。"
            : tab==6 ? "当日视图只展示所选日期的任务    ·    在「全部待办」找回之前未完成的工单"
            : tab==10 ? "专注时间决定建筑规模    ·    完成任务点亮街灯    ·    点击街区查看那一天的记录"
            : tab==7 ? "拖动时段可调整日程    ·    计划不计时，实际专注可精确到秒"
            : tab==8 ? "按本机日期拆分跨天时段    ·    点击记录可校准实际用时"
            : tab==9 ? city.Gestures
            : session.Phase==Phase.Working ? (activeChat is {WatchChats:true,ReadChatText:true} ?
                "监督中  ·  微信与飞书可见消息仅在本机分析" : domainEnabled?"监督中  ·  本机判断前台应用、标题、域名与空闲时间":"监督中  ·  本机判断前台应用、标题与空闲时间")+(hotKey?"     Ctrl + Alt + F8  暂停":"")
            : session.InProgress ? "监督已暂停，不读取前台活动。"+(hotKey?"     Ctrl + Alt + F8  继续":"")
            : prefs.Rules is {WatchChats:true,ReadChatText:true} ? "开始后将在本机分析微信与飞书的可见消息   ·   可在「聊天监督」关闭"
            : (prefs.Rules.ReadBrowserDomain?"自习时检查前台应用、标题和网站域名":"自习时检查前台应用与标题")+"   ·   仅本机处理，不截图、不联网";
        if(Footer.Text!=t) Footer.Text=t;
        Footer.Visibility=ShowIf(tab!=7 || planner.Warning.Length>0 || Now<noticeUntil || outputLost || !saved);
    }

    private void Navigate(object sender,RoutedEventArgs e)
    {
        if(sender==TodayInfo || sender==AllTasks)planner.SelectDay(planner.Now);
        SelectPage(sender==ReviewNav?1:sender==SettingsNav?2:sender==ChatNav?3:sender==AppsNav?4:
            sender==BoardNav||sender==AllTasks?6:sender==ScheduleNav?7:sender==AnalysisNav||sender==TodayInfo?8:
            sender==CityNav||sender==GearWallet||sender==VisitCity||sender==ReceiptCity?9:0);
    }
    private void SelectPage(int to)
    {
        if(to==0 && session.Phase==Phase.Review) to=1;
        if(to==2 && tab!=2) LoadSettings();
        if(to==3 && tab!=3) LoadChat();
        if(to==4 && tab!=4) LoadApplications();
        if(to==5 && tab!=5) LoadReports();
        tab=to;
        if(to<6 || to==9)planner.FollowToday();
        AppsNav.Tag=tab==4?"on":null;
        AppsPanel.Visibility=ShowIf(tab==4);ReportsPanel.Visibility=ShowIf(tab==5);
        ChatNav.Tag=tab==3?"on":null;ChatPanel.Visibility=ShowIf(tab==3);
        HomeNav.Tag=tab==0?"on":null; ReviewNav.Tag=tab==1?"on":null; SettingsNav.Tag=tab is 2 or 3 or 4?"on":null;
        HomePanel.Visibility=ShowIf(tab==0); ReviewPanel.Visibility=ShowIf(tab==1); SettingsPanel.Visibility=ShowIf(tab==2);
        if(tab==1) DrawReview();
        RenderPlanner();
        Scroller.ScrollToTop();
        DrawHome();
        FooterText();
    }

    private void TimeChanged(object sender,TextChangedEventArgs e)
    {
        if(!ready || session.Phase!=Phase.Ready) return;
        if(!bindingTask)countingUp=false;
        DrawClock();
    }
    private void ChooseTime(object sender,RoutedEventArgs e)
    {
        countingUp=false;
        Minutes.Text=timeButtons.First(x=>x.Value==sender).Key.ToString();
        DrawClock();
    }

    private void UsePrevious(object sender,RoutedEventArgs e)
    {
        if (prefs.History.FirstOrDefault() is {} prev)
        {
            // 按时段找回原任务，避免同名待办或下一步便签导致计时归错项。
            var links=prev.EntryIds is {Length:>0} ids
                ? planner.Data.Entries.Where(e=>e.Focus && ids.Contains(e.Id)).Select(e=>e.TaskId).Distinct().ToArray()
                : [];
            var task=links.Length==1?planner.TaskById(links[0]):null;
            if(task is {Done:false})LoadTask(task);
            else selectedTask=null;
            FillTaskPicker();
            bindingTask=true;
            GoalInput.Text=string.IsNullOrWhiteSpace(prev.Note)?(selectedTask!=null?task!.Title:prev.Goal):prev.Note;
            bindingTask=false;
            DrawGearView();
        }
        GoalInput.Focus(); GoalInput.SelectAll();
    }
    private void GoalKey(object sender,KeyEventArgs e)
    {
        if (e.Key==Key.Enter && !e.IsRepeat) { e.Handled=true; StartStudy(sender,e); }
    }
    private void StartStudy(object sender,RoutedEventArgs e)
    {
        if (session.Phase!=Phase.Ready || protectedDesktop) return;
        if(string.IsNullOrWhiteSpace(GoalInput.Text))
        {
            GoalInput.Focus();Notify("先写下一件想完成的小事。");return;
        }
        if(!int.TryParse(Minutes.Text,out var mins)||mins is <1 or >240)
        {
            Minutes.Focus();Minutes.SelectAll();Notify("自习时长可填 1 到 240 分钟的整数。");return;
        }
        StopAll();
        noticeUntil=0;
        prefs.Minutes=mins;
        session.Start(GoalInput.Text,mins,prefs.Rules,Now,countingUp);
        planner.Data.CountUp=countingUp;
        reviewTask=selectedTask;
        CompleteTask.IsChecked=false;
        AddQuickGoal.IsChecked=false;
        completionTarget=null;
        latestBuild="";
        prefs.CountActivity=GearCounting.IsChecked==true;
        prefs.TaskMode=GearMode.SelectedIndex;
        prefs.TaskDifficulty=GearDifficulty.SelectedIndex;
        gearMeter=OptionsForRound();
        openingForecast=planner.Project(gearMeter,countingUp?60:mins,5).Total;
        planner.Begin(selectedTask,session.Goal,gearMeter);
        StartCounting();
        lastCue=null;
        domainEnabled=prefs.Rules.ReadBrowserDomain;
        activeChat=new Rules { WatchChats=prefs.Rules.WatchChats, ReadChatText=prefs.Rules.ReadChatText,
            WorkTerms=prefs.Rules.WorkTerms,IdleSeconds=prefs.Rules.IdleSeconds };
        BindPause(true);
        Note.Clear();
        SaveSummary.IsChecked=prefs.Remember;
        GoalNow.Text=session.Goal; GoalNow.ToolTip=session.Goal;
        Line(8,true);
        Save();
        DrawHome();
        if(prefs.HideOnStart && !test)MinimizeToTray();
    }

    private void PauseOrResume(object? sender=null,RoutedEventArgs? e=null)
    {
        if(!session.InProgress || protectedDesktop) return;
        StopAll();
        if(session.Phase==Phase.Working) { ClearReaders();session.Pause(Now);SuspendCounting();planner.Pause((long)session.Elapsed); Say("先停一停。怀表已经按住了。"); }
        else { session.Resume(Now);planner.Resume();StartCounting(); Say("继续吧，就从刚才停下的地方开始。"); }
        noticeUntil=0;
        DrawHome();
    }
    private void Rest(object? sender=null,RoutedEventArgs? e=null)
    {
        if(!session.InProgress||session.Phase==Phase.Break || protectedDesktop) return;
        StopAll();
        ClearReaders();session.TakeBreak(Now);
        SuspendCounting();
        planner.Pause((long)session.Elapsed);
        Say("茶歇五分钟。这次，怀表归我管。");
        noticeUntil=0;
        DrawHome();
    }
    private void EndStudy(object? sender=null,RoutedEventArgs? e=null)
    {
        if(!session.InProgress) return;
        StopAll();
        session.End(Now);
        Completed(false);
    }

    private void Completed(bool expired)
    {
        // 自然到点时保留正在播报的一句，结束提示接在其后。手动结束会立即静音。
        if(expired && alerts?.Busy==true) ClosePopup();
        else StopAll();
        SuspendCounting();
        planner.Finish((long)session.Elapsed);
        BindPause(false);
        ClearReaders();activeChat=null;domainEnabled=false;
        ClearTransientFields();
        Activity.ToolTip=null;
        Reason.Text=Activity.Text="";
        Line(10);
        SelectPage(1);
        if(expired && !test)
        {
            if(prefs.Mode!=Feedback.Calibrate)
                Alert("本轮计时结束",10,"已停止读取前台窗口。打开自习室复盘本轮。");
            else if(!IsVisible)
                tray?.Notify("计时结束","已停止监督。单击机械人偶图标查看本轮复盘。");
        }
    }
    private void ModeChanged(object sender,SelectionChangedEventArgs e)
    {
        if(!ready || ModePicker.SelectedIndex<0) return;
        prefs.Mode=(Feedback)ModePicker.SelectedIndex;
        StopAll();
        Save(); DrawHome();
    }
    private void HelpMe(object sender,RoutedEventArgs e) => Line(session.Goal.Contains("齿轮") && session.Goal.Contains("传动比")?3:9,true);
    private void MarkStudy(object? sender=null,RoutedEventArgs? e=null)=>Mark(true);
    private void MarkDistraction(object? sender=null,RoutedEventArgs? e=null)=>Mark(false);
    private void Mark(bool allow,Candidate? correction=null)
    {
        if(session.Last==null || session.Phase!=Phase.Working) return;
        StopAll();
        bool chat=RecentChat;
        correction??=session.LastTriggered;
        chatReader.Clear();
        session.Mark(allow);
        if(chat)
        {
            if(correction!=null)correction.Vote=allow?-1:1;
            Say(allow?"好，正事先谈完。五分钟后我再来看。":"那就先放下聊天窗口。手里的事还等着你呢。");
            DrawHome();
            Notify(allow?"此聊天窗口已按工作沟通放行 5 分钟。":"已标记为闲聊 5 分钟。继续停留将按聊天规则提醒。");
            return;
        }
        if(allow)
        {
            if(correction!=null) correction.Vote=-1;
            Line(7);
        }
        else Say("记住了。下次看到这一页，我可要看表了。");
        DrawHome();
        Notify(allow?"已报备为本轮资料。仅限同一应用、网站和标题，通用标题只记 5 分钟。":"已标为分心，按推荐流规则计时。通用标题只记 5 分钟。");
    }
    private void Unmark(object sender,RoutedEventArgs e)
    {
        session.ClearMarks(); StopAll(); DrawHome(); Notify("本轮手动标记已清除。");
    }

    private void Say(string text)
    {
        voiceId=0;
        Quote.Text="「"+text+"」";
        ReplayButton.Visibility=Visibility.Collapsed;
    }
    private void Line(int id,bool speak=false)
    {
        Say(Lines.Words[id]);
        voiceId=id;
        ReplayButton.Visibility=Visibility.Visible;
        if(speak&&prefs.Mode==Feedback.Voice) Play(id);
    }
    private void Replay(object sender,RoutedEventArgs e)
    {
        if(player.IsPlaying || alerts?.Busy==true) { StopVoice(); Notify("已停止播放。",2); }
        else if(voiceId>0) Play(voiceId);
    }

    private void Play(int id,bool preview=false)
    {
        if(test||protectedDesktop) return;
        if(!preview && alerts?.Busy==true){Notify("提醒播完后可再点播这句话。",3);return;}
        StopVoice();
        string selected=preview?Output.SelectedItem as string??"":prefs.Device;
        int volume=preview?(int)Volume.Value:prefs.Volume;
        if(volume==0){Notify("语音音量为零，可在设置中调整。");return;}
        if(!preview && outputLost)
        {
            outputLost=!VoicePlayer.IsAvailable(selected);
            if(outputLost){Notify("语音暂停中，请到设置中重新选择输出。");return;}
        }
        if(!player.Play(Lines.Audio(id),selected,volume))
        {
            if(!preview) outputLost=true;
            Notify("未能连接选定的音频设备，已保留文字提示。");
        }
    }

    private string TimerText()=>session.CountingUp && session.Phase!=Phase.Break
        ? Duration((int)session.Elapsed) : Duration(session.Remaining);

    private void DrawClock()
    {
        bool setup=session.Phase==Phase.Ready;
        var valid=int.TryParse(Minutes.Text,out var mins)&&mins is >=1 and <=240;
        Clock.Text=setup?(countingUp?"00:00":valid?Duration(mins*60):"— : —"):
            TimerText();
        Clock.FontSize=Clock.Text.Length>5?62:72;
        Meter.Value=setup?0:session.Phase==Phase.Break?1-session.Rest/300:session.CountingUp?session.Elapsed%60/60:session.Elapsed/session.Total;
        if(setup) foreach(var p in timeButtons) p.Value.Tag=!countingUp && p.Key==mins?"on":null;
        CountUp.Tag=countingUp?"on":null;
        DrawGearView();
        string label=session.Phase switch
        {
            Phase.Working=>session.CountingUp?"正计时":"自习中", Phase.Paused=>"已暂停", Phase.Break=>"茶歇中", Phase.Review=>"待复盘", _=>countingUp?"正计时":"待开始"
        };
        MiniClock.Visibility=ShowIf(tab!=0 && session.InProgress);
        MiniClock.Content=Clock.Text;
        MiniClock.ToolTip=session.Phase==Phase.Paused?"已暂停，回到本轮专注":"回到本轮计时";
        if(PhaseLabel.Text!=label || lastShown<0)
        {
            PhaseLabel.Text=label;
            ClockBadge.Background=BrushOf(session.Phase==Phase.Working?"#DDECE4":"#F2EBDA");
            PhaseLabel.Foreground=BrushOf(session.Phase==Phase.Working?"#245C47":"#80541D");
        }
        UpdateTrayClock();
    }
    private void UpdateTrayClock()
    {
        if(tray!=null)
        {
            string labelText="工坊自习室 · "+PhaseLabel.Text+(session.InProgress?"  "+TimerText():"");
            if(tray.Text!=labelText) tray.Text=labelText;
        }
    }
    private void DrawHome()
    {
        AdjustHeartbeat();
        bool running=session.Phase==Phase.Working;
        bool setup=session.Phase==Phase.Ready;
        Setup.Visibility=StartButton.Visibility=ShowIf(setup);
        Working.Visibility=WorkActions.Visibility=ShowIf(!setup);
        UsePrev.Visibility=ShowIf(prefs.History.Count>0);
        Marks.Visibility=ShowIf(running);
        ClearButton.IsEnabled=session.HasMarks;
        AllowButton.IsEnabled=FlagButton.IsEnabled=session.Last!=null;
        RestButton.Visibility=ShowIf(session.Phase!=Phase.Break);
        PauseButton.Content=running?"暂停自习":"继续自习";
        ModeHint.Text=prefs.Mode switch
        {
            Feedback.Calibrate=>setup?"只记候选，结束后复盘":"仅记录",
            Feedback.Text=>setup?"仅弹出文字卡片":"无语音",
            _=>outputLost?"输出不可用":prefs.Volume==0?"音量为零":setup?"桑多涅 · 本地语音":"本地语音"
        };
        DrawClock();
        DrawActivity();
        FooterText();
        lastShown=session.Remaining;
    }

    private void DrawActivity()
    {
        if(!session.InProgress) return;
        AllowButton.IsEnabled=FlagButton.IsEnabled=session.Last!=null;
        var d=session.Current;
        AllowButton.Content=RecentChat?"工作沟通":"报备此页";
        FlagButton.Content=RecentChat?"是闲聊":"标为分心";
        Activity.Text=session.Phase switch
        {
            Phase.Break=>"休息不计入自习时长",
            Phase.Paused=>"已暂停计时和监督",
            _=>session.Last!=null?DescribeLast(session.Last):"等待切换到学习窗口"
        };
        Activity.ToolTip=session.Last is {} recent?DescribeLast(recent)+"\n"+session.Describe(recent).Purpose+
            (recent.Site.Length>0?" · "+recent.SiteSource:""):null;
        Reason.Text=session.Phase!=Phase.Working?"按「继续自习」后恢复前台判断。"
            :d==null?(session.Last==null?"切到目标窗口，再回来就能标记。":"上次判断 · "+session.RecentReason)
            :d.Reason+(d.EpisodeCount>0 && d.NextSeconds>0 && (d.Strike>0 || d.Threshold==0 || d.Dwell>=d.Threshold)
                ? $"  ·  {d.NextSeconds} 秒后"+(d.Kind=="study"?"确认回归":"再次催促")
                :d.Threshold>0?$"  ·  {d.Dwell} / {d.Threshold} 秒":"");
        string delivery=lastCue==null?"可在复盘中纠正":
            (lastCue.Info.Encouragement?"回归鼓励":"上次提醒")+" · "+lastCue.Delivery;
        Counter.Text=$"已自习 {Duration((int)session.Elapsed)}　·　提醒候选 {session.Items.Count} 次　·　{delivery}";
    }

    // 专注和语音队列仍按 250 毫秒检查。待机时只需刷新日历和页脚。
    private void AdjustHeartbeat()
    {
        var interval=TimeSpan.FromMilliseconds(session.Phase==Phase.Working || alerts?.Busy==true || popup!=null ? 250 : 1000);
        if(heartbeat.Interval!=interval)heartbeat.Interval=interval;
    }
    private double lastDeviceCheck;
    private void Pulse()
    {
        if(exiting || protectedDesktop) return;
        var prior=session.Phase;
        var now=Now;
        var interrupt=now-lastPulse>12;
        lastPulse=now;
        var hit=session.Advance(now,ReadActivity);
        if(prior==Phase.Working)
        {
            if(session.Phase==Phase.Working)RecordActivity(hit);
            else SuspendCounting();
        }
        planner.Sync((long)session.Elapsed);
        TickPlanner();
        if (prior!=session.Phase)
        {
            ClearReaders();
            if(session.Phase==Phase.Review) { Completed(true); return; }
            planner.Pause((long)session.Elapsed);
            StopAll();
            if(prior==Phase.Break && !interrupt)
            {
                Line(11);
                if(prefs.Mode!=Feedback.Calibrate)
                    Alert("茶歇结束",11,"计时仍暂停，等你确认继续。",resume:true);
            }
            else Say("刚才的计时已暂停。等你回来再继续。");
            DrawHome();
        }
        alerts?.Tick(Now);
        if(hit!=null) Offer(hit);
        if(popupFor!=null && popupFor!=session.LastTriggered) ClosePopup();
        if(popup!=null && Now>=popupUntil) ClosePopup();
        if(session.InProgress && lastShown!=session.Remaining)
        {
            lastShown=session.Remaining;
            if(test || (IsVisible && WindowState!=WindowState.Minimized))
            {
                UpdatePasses(); DrawClock(); DrawActivity();
            }
            else UpdateTrayClock();
        }
        if(session.InProgress && prefs.Mode==Feedback.Voice && Now-lastDeviceCheck>=5)
        {
            lastDeviceCheck=Now;
            bool unavailable=!VoicePlayer.IsAvailable(prefs.Device);
            if(unavailable!=outputLost){outputLost=unavailable;DrawHome();}
        }
        if(player.Failed && alerts?.Busy!=true)
        {
            StopVoice();
            Notify("设备播放失败，请检查输出设备。语音不会自动切换到扬声器。");
        }
        AdjustHeartbeat();
        if(test || IsVisible)FooterText();
    }
    private double lastPulse;
}
