using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;

namespace Atelier;

internal partial class MainWindow
{
    private PlannerHost planner=null!;
    private BoardPage board=null!;
    private CalendarPage calendar=null!;
    private StatsPage stats=null!;
    private CityPage city=null!;
    private DistrictAlbum album=null!;
    private CityViewport miniature=null!;
    private Guid? selectedTask,reviewTask;
    private string pickedTitle="",pickedMinutes="";
    private bool bindingTask,countingUp;
    private long plannerSecond=-1;
    private double lastCityView,lastMiniView;
    private bool plannerDeferred;
    private bool PlannerVisible=>IsVisible && WindowState!=WindowState.Minimized && !protectedDesktop;
    private PlanTask? nextToday;
    private string latestBuild="";
    private int buildClip;

    private void SetupPlanner()
    {
        planner=new PlannerHost(()=>test?new DateTime(2026,12,10,21,0,0).AddSeconds(testNow):DateTime.Now,
            test?null:PlannerHost.LocalFile);
        countingUp=planner.Data.CountUp;
        board=new(planner);
        calendar=new(planner);
        stats=new(planner,entry=>{SelectPage(7);calendar.EditEntry(entry);},()=>SelectPage(6));
        miniature=new CityViewport(!test && SystemParameters.ClientAreaAnimation,true);
        city=new(planner,!test,miniature,()=>SelectPage(0),()=>{
            Notify("「"+Lines.Words[41]+"」",6);
            if(!player.IsPlaying)Play(41);
        },()=>SelectPage(10));
        album=new(planner,()=>SelectPage(9),day=>{planner.SelectDay(day);SelectPage(8);});
        CityMini.Content=miniature;
        city.GuidanceChanged+=FooterText;
        // 从侧栏进入时焦点仍在导航按钮，跟随键也应该立即生效。
        PreviewKeyDown+=(_,e)=>{
            if(tab==9 && !city.IsKeyboardFocusWithin)city.HandleFollowKey(e);
        };
        planner.Changed+=RenderPlanner;
        IsVisibleChanged+=(_,_)=>RestorePlanner();
        StateChanged+=(_,_)=>RefreshSceneClocks();
        planner.Message+=s=>Notify(s);
        planner.Reward+=Award;
        planner.StartRequested+=StartFromTask;
        planner.PlanRequested+=task=>{
            planner.SelectDay(task.Day);SelectPage(7);calendar.NewEntry(task);
        };
        ((Grid)Content).SizeChanged+=(_,a)=>{
            bool wide=a.NewSize.Width>=1250;
            Rail.Width=wide?168:a.NewSize.Width<965?68:82;
            Rail.Tag=wide?"full":a.NewSize.Height<640?"short":"compact";
            Brand.Visibility=ShowIf(wide);
            Workspace.Margin=a.NewSize.Width<965?new Thickness(12,12,12,0):new Thickness(22,18,22,0);
        };
    }

    private void Award(int voice,string title)
    {
        if(voice>=39 && session.Phase is Phase.Working or Phase.Paused or Phase.Break or Phase.Review)
        {
            latestBuild=title+"。"+Lines.Words[voice];
            buildClip=voice;
        }
        if(!test)
        {
            PrizeText.Text=$"✦   {title}     「{Lines.Words[voice]}」";
            var animation=new DoubleAnimationUsingKeyFrames();
            animation.KeyFrames.Add(new LinearDoubleKeyFrame(0,TimeSpan.Zero));
            animation.KeyFrames.Add(new LinearDoubleKeyFrame(1,TimeSpan.FromSeconds(.18)));
            animation.KeyFrames.Add(new LinearDoubleKeyFrame(1,TimeSpan.FromSeconds(3.2)));
            animation.KeyFrames.Add(new LinearDoubleKeyFrame(0,TimeSpan.FromSeconds(3.6)));
            Prize.BeginAnimation(OpacityProperty,animation);
        }
        // 专注时只显示营造反馈，避免打断分心提醒。
        if(!session.InProgress)Line(voice,!player.IsPlaying);
        Notify(title,5);
    }

    // 保留短时切换时的缓存。离开超过半分钟后只保留城市数据和镜头参数。
    private void TrimScenes(double now,bool visible)
    {
        if(visible && tab==9)lastCityView=now;
        else if(city.World.ActiveScene!=null && now-lastCityView>=30)city.ReleaseIdleScenes();
        if(visible && tab==0)lastMiniView=now;
        else if(miniature.ActiveScene!=null && now-lastMiniView>=30)miniature.ReleaseMeshes();
    }
    // 锁屏时主计时器停止工作，但三个视口各自持有动画计时器。这里不改变用户选择的「停转」。
    private void RefreshSceneClocks()
    {
        bool suspend=WindowState==WindowState.Minimized || protectedDesktop || exiting;
        miniature.SuspendClock(suspend);
        city.World.SuspendClock(suspend);
        city.FollowCamera.SuspendClock(suspend);
        if(!suspend)RestorePlanner();
    }
    private void RestorePlanner()
    {
        if(!ready || exiting || !PlannerVisible)return;
        if(plannerDeferred || tab==9 && city.World.ActiveScene==null || tab==0 && miniature.ActiveScene==null)
            RenderPlanner();
        else if(planner.Working)UpdateDesk();
    }
    private void RenderPlanner()
    {
        // 后台仍照常记账和监督，避免自动营造时在隐藏窗口重建整座城市。
        if(!test && (exiting || IsLoaded && !PlannerVisible)){plannerDeferred=true;return;}
        plannerDeferred=false;
        if(tab==9)lastCityView=Now;
        if(tab==0)lastMiniView=Now;
        Scroller.Visibility=ShowIf(tab<6);
        PlannerPanel.Visibility=ShowIf(tab>=6);
        BoardNav.Tag=tab==6?"on":null;ScheduleNav.Tag=tab==7?"on":null;
        AnalysisNav.Tag=tab==8?"on":null;CityNav.Tag=tab>=9?"on":null;
        if(tab>=6)
        {
            DayBar.Visibility=ShowIf(tab is 6 or 8);
            PageTitle.Text=tab switch {6=>"任务清单",7=>"工坊日程",_=>"专注分析"};
            PlannerNew.Content=tab switch{6=>"＋ 新建任务",7=>"＋ 新建日程",_=>"查看日程  ›"};
            if(PickDay.SelectedDate!=planner.Day)PickDay.SelectedDate=planner.Day;
            DayName.Text=(planner.Day==planner.Now.Date?"今日   ·   ":"")+"星期"+"日一二三四五六"[(int)planner.Day.DayOfWeek];
            FrameworkElement page=tab switch{6=>board,7=>calendar,8=>stats,9=>city,_=>album};
            if(PlannerBody.Content!=page)
            {
                PlannerBody.Content=page;
                if(!test && SystemParameters.ClientAreaAnimation)
                    PlannerBody.BeginAnimation(OpacityProperty,new DoubleAnimation(.68,1,TimeSpan.FromMilliseconds(140)));
            }
            switch(tab)
            {
                case 6: board.RefreshView();break;
                case 7: calendar.RefreshView();break;
                case 8: stats.RefreshView();break;
                case 9: city.RefreshView();break;
                case 10: album.RefreshView();break;
            }
        }
        if(tab==0)
        {
            if(session.Phase==Phase.Ready)FillTaskPicker();
            miniature.LoadCity(planner.Levels,planner.Data.Parts,false,false,planner.Working,
                planner.LiveRoute,-1,planner.Data.Layout,planner.Town,city.World.ActiveScene,new(planner.Data.Estate,false));
        }
        UpdateDesk();
        FooterText();
    }
    private void TickPlanner()
    {
        long second=planner.Now.Ticks/TimeSpan.TicksPerSecond;
        if(second==plannerSecond)return;
        plannerSecond=second;
        planner.FollowToday();
        if(!test)
        {
            TrimScenes(Now,PlannerVisible);
            if(!PlannerVisible)return;
        }
        // 非计时期间，账本变化及跨日由 planner.Changed 通知，避免待机时反复扫描全部历史。
        if(planner.Working)UpdateDesk();
        switch(tab)
        {
            case 6:board.Tick();break;
            case 7:calendar.Tick();break;
            case 8:stats.Tick();break;
            case 9:city.Tick();break;
            case 10:album.Tick();break;
        }
    }
    private void UpdateDesk()
    {
        var earned=planner.Earned;
        var spent=planner.Spent;
        var balance=earned-spent;
        var gears="⚙  "+Math.Max(0,balance).ToString("N0");
        if(!Equals(GearWallet.Content,gears))GearWallet.Content=gears;
        GearWallet.ToolTip=$"今日获得 {planner.TodayGears} 枚   ·   累计 {earned} 枚   ·   已用 {spent} 枚   ·   进入机械城";
        if(tab!=0)return;
        var today=planner.Data.Tasks.Where(t=>t.Day.Date==planner.Now.Date).ToArray();
        nextToday=today.FirstOrDefault(t=>!t.Done);
        TodayInfo.Content=$"已完成 {today.Count(t=>t.Done)} / {today.Length}    ·    专注 {StatsPage.Time(planner.DailySeconds(planner.Now))}";
        NextTaskLabel.Text=session.InProgress?"查看正在进行的日程  ›":nextToday!=null?"▶  "+nextToday.Title:
            today.Length>0?"工单已验收  ·  添加新任务":"＋  添加今天的第一项任务";
        NextTask.ToolTip=nextToday==null || session.InProgress?null:"开始专注 · "+nextToday.Title;
        int i=planner.Data.Target;
        var town=planner.Town;
        if(town!=miniature.ActiveScene?.Map)
            miniature.LoadCity(planner.Levels,planner.Data.Parts,false,false,planner.Working,
                planner.LiveRoute,-1,planner.Data.Layout,town,city.World.ActiveScene,new(planner.Data.Estate,false));
        if(town.Buildings>0 && i<0 && balance>=0)
        {
            long growth=earned;
            var candidate=town.Cells.Where(c=>c.NextLevel>growth).MinBy(c=>c.NextLevel);
            long next=candidate==null?0:candidate.NextLevel-growth;
            CityGoal.Text=$"工坊   ·   {town.Population:N0} 人   {town.Buildings} 座";
            CityInfo.Text=town.Offline>0?$"{town.Offline} 座待接入   ·   检查轨道和水电":
                next>0?$"再攒 {next} 枚齿轮，检查街区升级":$"{town.Jobs:N0} 个岗位   ·   货运 +{town.TrafficBonus}%";
            CityMeter.Value=town.Offline>0?(double)(town.Buildings-town.Offline)/town.Buildings:
                next>0?Math.Max(0,1-next/(candidate?.Level==1?12d:33d)):1;
            return;
        }
        CityGoal.Text=!planner.Data.Founded?"工坊   ·   等你开工":i>=0?"营造中   ·   "+PlannerHost.Sites[i]:"机械城   ·   "+planner.Levels.Count(l=>l>0)+" / 6";
        CityInfo.Text=!planner.Data.Founded?"建起第一间齿轮工坊":balance<0?$"校准后还需补足 {-balance} 枚齿轮":
            i>=0?$"{balance} / {planner.Cost(i)} 枚齿轮    还差 {Math.Max(0,planner.Cost(i)-balance)} 枚":
            $"可用 {balance} 枚齿轮    "+(planner.Levels.All(l=>l==3)?"地标竣工":"选择下一张图纸");
        CityMeter.Value=i>=0?Math.Clamp((double)balance/Math.Max(1,planner.Cost(i)),0,1):planner.Levels.Sum()/18.0;
    }
    private void FillTaskPicker()
    {
        bindingTask=true;
        TaskPicker.Items.Clear();
        TaskPicker.Items.Add(new ComboBoxItem{Content="从清单选择  ·  或直接填写"});
        int index=0;
        var today=planner.Now.Date;
        foreach(var t in planner.Data.Tasks.Where(t=>!t.Done).OrderBy(t=>t.Day.Date==today?0:t.Day.Date<today?1:2).ThenBy(t=>t.Day))
        {
            var label=(t.Day.Date==today?"今日":t.Day.ToString("M/d"))+"  ·  "+t.Title;
            var item=new ComboBoxItem{Content=new TextBlock{Text=label,MaxWidth=173,TextTrimming=TextTrimming.CharacterEllipsis},
                Tag=t.Id,ToolTip=$"{t.Title} · {t.Minutes} 分钟"};
            TaskPicker.Items.Add(item);
            if(t.Id==selectedTask)index=TaskPicker.Items.Count-1;
        }
        if(index==0)
        {
            if(selectedTask!=null && GoalInput.Text==pickedTitle)GoalInput.Clear();
            selectedTask=null;
        }
        else if(planner.TaskById(selectedTask) is {} selected)
        {
            // 用户手动指定的时长和续写的下一步优先于清单默认值。
            if(GoalInput.Text==pickedTitle)GoalInput.Text=selected.Title;
            if(Minutes.Text==pickedMinutes)Minutes.Text=selected.Minutes.ToString();
            pickedTitle=selected.Title;pickedMinutes=selected.Minutes.ToString();
        }
        TaskPicker.SelectedIndex=index;
        bindingTask=false;
    }
    private void TaskPicked(object sender,SelectionChangedEventArgs e)
    {
        if(!ready || bindingTask || session.InProgress)return;
        selectedTask=(TaskPicker.SelectedItem as ComboBoxItem)?.Tag as Guid?;
        if(planner.TaskById(selectedTask) is {} task)LoadTask(task);
        else GoalInput.Clear();
    }
    private void GoalEdited(object sender,TextChangedEventArgs e)
    {
        if(!ready || bindingTask || selectedTask==null || session.Phase!=Phase.Ready)return;
        bindingTask=true;
        selectedTask=null;TaskPicker.SelectedIndex=0;
        bindingTask=false;
        DrawGearView();
    }
    private void LoadTask(PlanTask task)
    {
        bindingTask=true;selectedTask=task.Id;
        GoalInput.Text=pickedTitle=task.Title;Minutes.Text=pickedMinutes=task.Minutes.ToString();
        bindingTask=false;
        DrawClock();
    }
    private void StartFromTask(PlanTask task)
    {
        if(session.Phase!=Phase.Ready)
        {
            SelectPage(0);Notify("先完成本轮复盘，再开始新的工单。");return;
        }
        LoadTask(task);
        SelectPage(0);
        StartStudy(this,new RoutedEventArgs());
    }
    private void ToggleCountUp(object sender,RoutedEventArgs e)
    {
        countingUp=!countingUp;
        if(!int.TryParse(Minutes.Text,out int v)||v is <1 or >240)
        {
            bindingTask=true;Minutes.Text=prefs.Minutes.ToString();bindingTask=false;
        }
        DrawClock();
    }
    private void HearBuild(object sender,RoutedEventArgs e)
    {
        if(buildClip!=0)Play(buildClip);
    }
    private void NextTaskClicked(object sender,RoutedEventArgs e)
    {
        planner.SelectDay(planner.Now);
        if(session.InProgress)SelectPage(7);
        else if(nextToday!=null)planner.StartTask(nextToday);
        else {SelectPage(6);board.NewTask();}
    }
    private void DayJump(object sender,RoutedEventArgs e)=>planner.SelectDay(sender==GoToday?planner.Now:planner.Day.AddDays(sender==PrevDay?-1:1));
    private void DatePicked(object sender,SelectionChangedEventArgs e)
    {
        if(ready && PickDay.SelectedDate is {} day && day.Date!=planner.Day)planner.SelectDay(day);
    }
    private void AddToDay(object sender,RoutedEventArgs e)
    {
        if(tab==6)board.NewTask();else if(tab==7)calendar.NewEntry();else SelectPage(7);
    }
}
