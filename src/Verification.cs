using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Atelier;

internal static partial class Verification
{
    public static int Run(string dir)
    {
        Directory.CreateDirectory(dir);
        try
        {
            var window=new MainWindow(true);
            var result=window.CheckControls(dir);
            if(!window.HasExited)window.Close();
            File.WriteAllText(Path.Combine(dir,"check.txt"),result);
            return 0;
        }
        catch(Exception ex)
        {
            File.WriteAllText(Path.Combine(dir,"check.txt"),ex.ToString());
            return 1;
        }
    }
}

internal partial class MainWindow
{
    private double testNow;
    internal bool HasExited=>exiting;
    // Exercise the packaged UI with synthetic time and fictional foreground samples.
    // No visible windows, public desktop reads, preference writes or actual speaker output.
    public string CheckControls(string dir)
    {
        if(!test)throw new InvalidOperationException();
        var log=new List<string>();
        void Assert(bool check,string tag)
        {
            if(!check)throw new InvalidOperationException(tag);
            log.Add("PASS "+tag);
        }
        var diagnostic=FaultLog.Describe("模拟",new InvalidOperationException(@"测试任务 C:\secret\personal.txt"));
        Assert(diagnostic.Contains("InvalidOperationException") && !diagnostic.Contains("测试任务") &&
            !diagnostic.Contains("personal.txt"),"诊断记录去除异常文本与文件路径");
        var localLog=Path.Combine(dir,"test-diagnostic.log");
        File.WriteAllText(localLog,new string('a',FaultLog.MaxBytes));
        FaultLog.Write(localLog,diagnostic);
        Assert(File.ReadAllText(localLog)==diagnostic && new FileInfo(localLog+".previous").Length==FaultLog.MaxBytes,
            "诊断记录只轮换保留上一份");
        void ImageOf(FrameworkElement target,string name,int width=860,int height=674)
        {
            var size=new Size(width,height);
            target.Measure(size);
            target.Arrange(new Rect(size));target.UpdateLayout();
            int scale=name.StartsWith("3d-") || name.StartsWith("city") || name=="fleet"?2:1;
            var img=new RenderTargetBitmap(width*scale,height*scale,96*scale,96*scale,PixelFormats.Pbgra32);
            var dv=new DrawingVisual();
            using(var dc=dv.RenderOpen())dc.DrawRectangle(Background,null,new Rect(size));
            img.Render(dv);
            img.Render(target);
            var p=new PngBitmapEncoder();
            if(scale==1)p.Frames.Add(BitmapFrame.Create(img));
            else
            {
                // 离屏渲染不走显卡多重采样。用双倍分辨率输出再等比缩小，检查细小零件。
                var visual=new DrawingVisual();
                RenderOptions.SetBitmapScalingMode(visual,BitmapScalingMode.HighQuality);
                using(var dc=visual.RenderOpen())dc.DrawImage(img,new Rect(size));
                var small=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
                small.Render(visual);p.Frames.Add(BitmapFrame.Create(small));
            }
            using var output=File.Create(Path.Combine(dir,name+".png"));p.Save(output);
        }
        var root=(FrameworkElement)Content;
        InstallTray();
        var handle=new System.Windows.Interop.WindowInteropHelper(this).EnsureHandle();
        Assert(handle!=0&&tray?.Icon!=null&&menu?.Items.Count==9,"native window and tray menu");
        Assert(tray!.Icon.Size==System.Windows.Forms.SystemInformation.SmallIconSize && Icon!=null,"托盘加载与系统尺寸匹配的工坊图标");
        Assert(WorkshopMark.Source is BitmapFrame {PixelWidth:256,PixelHeight:256},"侧栏使用机械人偶高清图层");
        foreach(int id in Lines.Words.Keys)
        {
            var audio=Lines.Audio(id);
            Assert(audio.Length>50000 && audio.AsSpan(0,4).SequenceEqual("RIFF"u8),"embedded wav "+id);
        }
        ImageOf(root,"start");
        Assert(timeButtons.Values.Select(b=>b.CommandParameter).SequenceEqual(new object[]{"+19 齿轮","+32 齿轮","+58 齿轮","+78 齿轮"}),
            "开工页四个时长的满分预估");
        GearDifficulty.SelectedIndex=2;
        Assert(GearForecast.Text.Contains("35 枚") && GearBreakdown.Text.Contains("验收另 +5"),"攻坚预估和验收金额独立");
        GearSetupHelp.IsChecked=true;ImageOf(root,"gear-rules",1120,850);
        GearSetupHelp.IsChecked=false;GearDifficulty.SelectedIndex=0;
        Minutes.Text="40";
        Assert(GearForecast.Text.Contains("52 枚"),"自定义时长刷新收益");
        Minutes.Text="25";
        Assert(!planner.Data.Founded && planner.Town.Buildings==0,"开局为等待开工");
        SelectPage(9);ImageOf(root,"valley",1150,810);
        city.TogglePreview();city.SetMode(1);city.TogglePreview();
        Assert(city.CanFound,"预览不会提前建城，退出后可从空地开工");
        Click(city.FoundationButton);
        var canvas=city.World;
        Assert(canvas.Planning && planner.Data.Founded && planner.FundLeft==12,"免费工坊启用铁轨工具与开局补贴");
        var pier=canvas.Screen(0,2*MetroMap.Span);
        var street=canvas.Screen(0,6*MetroMap.Span);
        Assert(canvas.StartDrawing(pier),"从码头拖出铁轨");
        canvas.FinishDrawing(street);
        city.ChooseTool(2);
        var house=canvas.Screen(MetroMap.Span,4*MetroMap.Span);
        Assert(canvas.StartDrawing(house),"在路边选中居住舱用地");
        canvas.FinishDrawing(house);
        Assert(planner.Town.Population==12 && planner.Town.RoadCount==4 && planner.Town.Connections==1 && planner.FundLeft==4,
            "架桥、铺路和首栋居住舱按造价扣减补贴，接通后入住");
        canvas.Magnify(1.62);
        ImageOf(root,"3d-first-road",1150,810);
        ImageOf(root,"3d-minimum",820,566);
        SelectPage(0);ImageOf(root,"3d-started",1120,820);SelectPage(9);
        planner.UndoPlan();planner.UndoPlan();
        Assert(planner.Town.Population==0 && planner.Town.RoadCount==0 && planner.FundLeft==12 && planner.Balance==0,"撤销首街恢复地貌与补贴");
        city.SetMode(0);planner.Commission(1);
        SelectPage(0);
        void Click(Button b)=>b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,b));
        Click(AppsNav);
        Assert(tab==4 && AppList.Items.Count>100 && ReadDomain.IsChecked==true,"catalog visible");
        ImageOf(root,"apps");
        ImageOf(root,"apps-compact",750,510);
        AppSearch.Text="chatgpt.exe";
        Assert(AppList.Items.Cast<AppRule>().Any(r=>r.Name=="Codex"),"search by actual executable");
        AppOverrides.Text="StudyExample | 自用编辑器 | 工作";
        BlockDomains.Text="https://blocked.example/page";
        Click(SaveApps);
        Assert(tab==4 && prefs.Rules.BlockedSites==SitePolicy.DefaultBlocked,"reject full URL in permanent settings");
        BlockDomains.Text=SitePolicy.DefaultBlocked+", blocked.example";
        Click(SaveApps);
        Assert(tab==0 && prefs.Rules.PersonalApps.Contains("StudyExample") && prefs.Rules.BlockedSites.EndsWith("blocked.example"),"save app and domain overrides");
        Click(PlanReport);
        Click(UseBili);
        Assert(PassDomain.Text=="bilibili.com" && tab==5,"quick Bilibili pass");
        PassPurpose.Text="查 Unity 的光照烘焙设置";
        Click(AddPass);
        Assert(session.Passes.Entries.Count==1 && session.Passes.Entries[0].Minutes==10,"pre-session pass");
        noticeUntil=0;FooterText();
        ImageOf(root,"reports");
        Click(HomeNav);
        Click(StartButton);
        Assert(session.Phase==Phase.Ready,"empty goal");
        Click(D45);
        Assert(Clock.Text=="45:00","preset");
        Minutes.Text="0";GoalInput.Text="看完机械原理第三讲，写下齿轮传动比的推导";
        Click(StartButton);
        Assert(session.Phase==Phase.Ready,"invalid time");
        Click(D25);Click(StartButton);
        Assert(session.Phase==Phase.Working,"start");
        Assert(session.Passes.Applies("www.bilibili.com",0) && !session.Passes.Applies("www.bilibili.com",600),"ten minute pass activation");
        Assert(session.Describe(new ActivitySample("StudyExample","",0)).Policy=="work","personal mapping applied");
        var video=new ActivitySample("msedge","抖音推荐",0);
        Candidate? trigger=null;
        for(int i=0;i<=8;i++)
        {
            testNow=i*.25;
            trigger=session.Advance(testNow,()=>video);
        }
        Assert(trigger is { Info.Audible:true, At:2 } && session.Items.Count==1,"feed trigger after two seconds");
        Offer(trigger!);DrawHome();
        Assert(AllowButton.IsEnabled&&voiceId==17,"actionable alert");
        ImageOf(root,"active");
        testNow+=.25;
        session.Advance(testNow,()=>video with{Title="抖音推荐 · 下一条"});
        Assert(session.CanPrompt && session.LastTriggered==null,"continue voice and invalidate old correction on next clip");
        testNow+=2;
        session.Advance(testNow,()=>video with{Title="课程"});
        Assert(!session.CanPrompt,"cancel when returning to course");
        testNow+=2;
        session.Advance(testNow,()=>video);
        var n=new Nudge("回到目标",Lines.Words[2],"标题匹配娱乐推荐流 · 已持续 2 秒",_=>{},true,true,false);
        ImageOf((FrameworkElement)n.Content,"reminder",390,225);
        n.Close();
        Click(AllowButton);testNow+=2;session.Advance(testNow,()=>video);
        Assert(session.Current?.Kind=="study","allow");
        Click(PauseButton);Assert(session.Phase==Phase.Paused,"pause");
        Click(PauseButton);Click(RestButton);Assert(session.Phase==Phase.Break,"break");
        Click(PauseButton);Protect(true);Assert(session.Phase==Phase.Paused&&session.Last==null,"lock pauses");
        Protect(false);Assert(session.Phase==Phase.Paused,"unlock waits for resume");
        Click(PauseButton);Click(SettingsNav);ImageOf(root,"settings");
        Assert(tab==2 && ClosePolicy.SelectedIndex==0 && ClosePolicy.Items.Count==3,"默认直接退出，可选择后台托盘或每次询问");
        ClosePolicy.SelectedIndex=1;
        Assert(GameSec.Text=="2" && FeedSec.Text=="2" && VideoSec.Text=="2" && IdleSec.Text=="180" && Cooldown.Text=="300" && RepeatSec.Text=="20","fast defaults");
        GameSec.Text="1";ApplySettings(this,new RoutedEventArgs());
        Assert(tab==2 && prefs.Rules.GameSeconds==2,"reject too short threshold");
        GameSec.Text="3";ApplySettings(this,new RoutedEventArgs());
        Assert(prefs.CloseAction==CloseBehavior.Tray,"保存托盘关闭选项");
        Assert(tab==0 && prefs.Rules is { GameSeconds:3, FeedSeconds:2, VideoSeconds:2 },"save 2 and 3 second thresholds");
        Assert(prefs.Rules.PersonalApps.Contains("StudyExample") && prefs.Rules.BlockedSites.EndsWith("blocked.example"),"settings preserve mapping");
        Click(LiveReport);
        ((Button)((DockPanel)PassList.Children[0]).Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert(session.Passes.Entries.Count==0,"revoke in progress");
        PassDomain.Text="https://www.bilibili.com/video/example?private=123";
        PassDuration.SelectedIndex=2;Click(AddPass);
        Assert(session.Passes.Entries.Single().Domain=="www.bilibili.com" && PassDomain.Text=="","drop report path and query");
        Click(HomeNav);
        Click(EndButton());
        Assert(session.Passes.Entries.Count==0 && PassList.Children.Count==0,"forget study passes at review");
        Assert(session.Phase==Phase.Review,"end review");
        ImageOf(root,"review");
        Note.Text="复习齿轮的齿数比";
        Click(SaveRoundButton);
        Assert(GoalInput.Text=="复习齿轮的齿数比"&&session.Phase==Phase.Ready,"next round");
        Minutes.Text="1";ModePicker.SelectedIndex=2;Click(StartButton);
        for(int i=1;i<=60;i++)session.Advance(++testNow,()=>video);
        Assert(session.Phase==Phase.Review&&session.Last==null,"timer expired");
        Completed(true);
        SaveSummary.IsChecked=true;
        AddQuickGoal.IsChecked=true;CompleteTask.IsChecked=true;Click(SaveRoundButton);
        Assert(prefs.History.Count==1 && !prefs.Remember, "one-time save keeps opt-in default");
        Assert(session.Phase==Phase.Ready && session.Items.Count==0,"clear");
        Click(ChatNav);
        Assert(tab==3 && WatchChats.IsChecked==true && ReadChatText.IsChecked==false && ChatSec.Text=="2","chat opt-in defaults");
        noticeUntil=0;FooterText();
        ImageOf(root,"chat");
        var oldRules=System.Text.Json.JsonSerializer.Deserialize<Rules>("{ }");
        Assert(oldRules is { WatchChats:true, ReadChatText:false, ChatSeconds:2 },"old config defaults");
        ChatSec.Text="2";ReadChatText.IsChecked=true;
        Click(SaveChat);
        Assert(prefs.Rules.ReadChatText && prefs.Rules.ChatSeconds==2,"chat settings saved");
        ModePicker.SelectedIndex=0;GoalInput.Text="处理项目验收";Minutes.Text="5";
        Click(StartButton);
        var wechat=new ActivitySample("Weixin","微信",0);
        var work=wechat with {Chat=ChatRules.Analyze(["今天下午评审项目方案"],session.Goal,prefs.Rules.WorkTerms)};
        var chat=wechat with {Chat=ChatRules.Analyze(["晚上开黑吗"],session.Goal,prefs.Rules.WorkTerms)};
        Candidate? WaitWith(ActivitySample sample)
        {
            Candidate? candidate=null;
            for(int i=0;i<=8;i++){testNow+=.25;candidate=session.Advance(testNow,()=>sample);}
            return candidate;
        }
        Assert(WaitWith(work)==null && session.Current?.Kind=="study","work exempt");
        var uncertain=WaitWith(wechat);
        Assert(uncertain is {Info.Kind:"chatcheck",Info.Audible:false},"用途不明先确认，不归入强催促");
        Offer(uncertain!);DrawHome();
        Assert(voiceId==43 && RecentChat && (string)AllowButton.Content=="工作沟通","聊天确认关联 43 号语音并保留工作沟通纠正");
        var question=new Nudge("确认聊天用途",Lines.Words[43],"聊天用途待确认 · 2 秒",_=>{},true,true,false,true);
        ImageOf((FrameworkElement)question.Content,"chat-prompt",390,212);
        question.Close();
        Mark(true,uncertain);
        Assert(WaitWith(chat)==null && session.Current?.Kind=="study" && uncertain!.Vote==-1,"manual work mark");
        Click(ClearButton);
        var social=WaitWith(chat);
        Assert(social is {Info.Kind:"chat",Info.Audible:true},"social voice prompt");
        Offer(social!);
        Assert(voiceId==19,"chat voice mapping");
        Click(ChatNav);ReadChatText.IsChecked=false;ChatSec.Text="0";Click(SaveChat);
        Assert(activeChat?.ReadChatText==false,"stop text permission immediately");
        Assert(!prefs.Rules.ReadChatText && prefs.Rules.ChatSeconds==2,"invalid threshold cannot block opt-out");
        Click(EndButton());Click(SaveRoundButton);
        Minutes.Text="1";
        var old=Minutes.Text; Minutes.Text="240"; Assert(Clock.Text=="240:00","long countdown");Minutes.Text=old;
        ImageOf(root,"compact",750,510);
        prefs.Rules.GameSeconds=2;
        Minutes.Text="10";GoalInput.Text="完成 Unity 项目调试";Click(StartButton);
        var launcher=new ActivitySample("HYP","米哈游启动器",0);
        var game=new ActivitySample("YuanShen","",0);
        var bili=new ActivitySample("msedge","Unity 教程_哔哩哔哩_bilibili 和其他 2 个页面 - 个人 - Microsoft Edge",0);
        var editor=new ActivitySample("Code","编辑项目",0);
        var website=new ActivitySample("msedge","文档",0){Domain="docs.unity3d.com"};
        var hits=new List<int>();
        void Simulate(ActivitySample window,int ticks)
        {
            for(int i=0;i<ticks;i++)
            {
                testNow+=.25;
                var item=session.Advance(testNow,()=>window);
                if(item==null)continue;
                Offer(item);hits.Add(voiceId);
            }
        }
        Simulate(launcher,9);Simulate(game,9);Simulate(bili,9);
        Assert(hits.SequenceEqual([21,22,23]),"launcher to Genshin to Bilibili three separate cues");
        Simulate(bili,40);Simulate(bili,40);
        Assert(hits.SequenceEqual([21,22,23,29,30]),"firm repetition in a continuing episode");
        Simulate(editor,12);
        Assert(hits.Count==5,"no praise for quick switch");
        Simulate(editor,1);Simulate(editor,32);
        Assert(hits.Count==6 && hits[^1]==33 && session.Items.Count==5,"one return cue without negative event");
        Simulate(game,9);Simulate(game,79);
        Assert(hits[^1]==22 && session.Current?.NextSeconds==1,"fresh game starts independent interval");
        Simulate(game,1);DrawHome();ImageOf(root,"follow");
        Assert(hits[^1]==26 && session.Current?.NextSeconds==15,"moderate follow up");
        Simulate(game,60);Simulate(game,40);
        Assert(hits[^2]==31 && hits[^1]==32,"firm voice rotation");
        Simulate(website,13);DrawHome();ImageOf(root,"welcome");
        Assert(hits[^1]==34,"return to work website");
        Simulate(launcher,9);Simulate(editor,13);
        Assert(hits[^1]==35,"return to work app");
        Simulate(bili,9);Simulate(website,13);
        Assert(hits[^1]==36,"return cue rotation");
        ModePicker.SelectedIndex=1;Simulate(game,9);
        Assert(lastCue?.Delivery=="仅文字","text-only delivery");
        ModePicker.SelectedIndex=2;Simulate(launcher,9);
        Assert(lastCue?.Delivery=="静默校准","calibration delivery");
        Click(EndButton());Click(SaveRoundButton);
        Assert(!planner.InProgress && planner.Data.Entries.All(e=>!e.Running),"timer phases close all live segments");
        Assert(planner.Data.Tasks.Count==1,"临时目标默认不建任务");
        // 同名任务交替专注。前一日的任务只推进计时，保留原有的子任务勾选。
        var repeatA=new PlanTask{Title="校准主轴",Day=planner.Now.Date.AddDays(-1),Minutes=1,GroupId=planner.Data.Groups[0].Id,
            Steps=[new(){Title="检查转速",Done=true},new(){Title="测量误差"}]};
        var repeatB=new PlanTask{Title=repeatA.Title,Day=planner.Now.Date,Minutes=1,GroupId=repeatA.GroupId};
        planner.Data.Tasks.AddRange([repeatA,repeatB]);planner.Save();
        planner.StartTask(repeatA);session.Advance(testNow+=8,()=>null);Click(EndButton());
        Assert(CompleteTask.Visibility==Visibility.Visible && CompleteTask.IsChecked==false && GearNow().Completion==0 &&
            SaveRoundButton.Content?.ToString()=="保存本轮","结束本轮默认不完成整项任务");
        Note.Text="测量误差";SaveSummary.IsChecked=true;Click(SaveRoundButton);
        Assert(!repeatA.Done && repeatA.CompletedAt==null && selectedTask==repeatA.Id && !prefs.History[0].Done &&
            planner.TaskSeconds(repeatA.Id)==8 && repeatA.Steps.Count(s=>s.Done)==1,"保存本轮保留任务、时长和子任务进度");
        TaskPicker.SelectedIndex=0;Click(UsePrev);
        Assert(selectedTask==repeatA.Id && GoalInput.Text=="测量误差","沿用便签时按原任务编号恢复关联");
        planner.StartTask(repeatB);session.Advance(testNow+=4,()=>null);Click(EndButton());
        var repeatEarned=planner.Earned;
        CompleteTask.IsChecked=true;SaveSummary.IsChecked=true;Click(SaveRoundButton);
        Assert(repeatB.Done && repeatB.CompletedAt!=null && prefs.History[0].Done && planner.Earned==repeatEarned+5 &&
            planner.TaskSeconds(repeatB.Id)==4 && !repeatA.Done,"手动勾选仅完成当前任务并发放一次完成奖励");
        planner.StartTask(repeatA);
        for(int i=1;i<=60;i++)session.Advance(++testNow,()=>null);
        Assert(session.Phase==Phase.Review,"第二轮倒计时已到");Completed(true);
        Assert(CompleteTask.IsChecked==false && GearNow().Completion==0 && GearChoices.Text.Contains("01:08"),
            "倒计时到点显示任务累计时长，不继承上轮的完成选项");
        Click(SaveRoundButton);
        Assert(!repeatA.Done && repeatA.CompletedAt==null && planner.TaskSeconds(repeatA.Id)==68 && selectedTask==repeatA.Id &&
            planner.Data.Entries.Count(e=>e.TaskId==repeatA.Id)==2 && repeatA.Steps.Count(s=>s.Done)==1 &&
            planner.Data.Tasks.Count==3,"再次专注复用原任务，两段记录累计，仍可继续");
        TaskPicker.SelectedIndex=0;
        planner.Data.Entries.Clear();
        Assert(planner.Data.Tasks.Any(t=>t.Done),"ad hoc goal can become a completed task");
        planner.Data.Tasks.Clear();planner.Data.Builds.Clear();planner.Data.Target=1;
        prefs.History.Clear();
        noticeUntil=0;SelectPage(0);
        ImageOf(root,"desk-empty",1120,791);
        Click(CityNav);ImageOf(root,"city-start",1120,791);
        Click(BoardNav);ImageOf(root,"board-empty",1120,791);
        Click(AnalysisNav);ImageOf(root,"analysis-empty",1120,791);
        var day=planner.Now.Date;
        PlanTask TaskFor(string title,int group,int mins,int priority=0,bool done=false)
        {
            var t=new PlanTask {Title=title,GroupId=planner.Data.Groups[group].Id,Minutes=mins,Day=day,Priority=priority,Done=done};
            planner.Data.Tasks.Add(t);
            return t;
        }
        var thesis=TaskFor("梳理综述中的实验设计",0,45,1);
        thesis.Description="对比三个研究的采样和实验条件，整理到表格。";
        thesis.Steps=[new(){Title="整理实验条件",Done=true},new(){Title="核对表格数据"},new(){Title="列出待补文献"}];
        var lit=TaskFor("读完眼动追踪论文",0,40,0,true);
        var code=TaskFor("调试 Unity 交互原型",1,60,2);
        TaskFor("修正场景灯光",1,25);
        var plan=TaskFor("整理本周组会纪要",2,20,0,true);
        TaskFor("备份素材和图纸",2,15);
        void LogFor(PlanTask task,int days,int hour,int minute,int length,bool actual=true)
        {
            var start=day.AddDays(days).AddHours(hour).AddMinutes(minute);
            if(!planner.PutEntry(new(){Title=task.Title,TaskId=task.Id,Start=start,End=start.AddMinutes(length),Focus=actual},out var error))
                throw new Exception(error);
        }
        LogFor(lit,0,13,30,42);LogFor(thesis,0,16,0,21);LogFor(plan,0,18,0,17);
        LogFor(code,0,21,0,60,false);
        for(int i=1;i<7;i++)LogFor(i%2==0?thesis:code,-i,17,i*4,18+i*12);
        LogFor(thesis,1,19,0,45,false);LogFor(plan,2,20,0,55,false);
        planner.Save();
        Assert(planner.Levels[1]==1 && planner.Data.Target==-1 && planner.DailySeconds(day)==4800,"first clock built and plan excluded");
        foreach(int site in new[]{2,3,4,5,0,2,3,4})planner.Commission(site);
        Click(BoardNav);noticeUntil=0;FooterText();ImageOf(root,"board",1120,791);
        Click(NextDay);Assert(planner.Day==day.AddDays(1),"next day");Click(GoToday);
        Click(HomeNav);Click(CountUp);
        TaskPicker.SelectedIndex=1;
        Assert(GoalInput.Text==thesis.Title && selectedTask==thesis.Id && Clock.Text=="00:00","pick task and count up");
        Click(BoardNav);
        thesis.Title="更新后任务";thesis.Minutes=37;planner.Save();Click(HomeNav);
        Assert(GoalInput.Text=="更新后任务" && Minutes.Text=="37","返回首页时清单改名和预计时间同步");
        thesis.Title="梳理综述中的实验设计";thesis.Minutes=45;planner.Save();
        ImageOf(root,"desk",1120,791);
        planner.StartTask(code);
        Assert(session.CountingUp && planner.ActiveTaskId==code.Id && planner.Working,"start from board");
        var liveStart=planner.Data.Entries.Last().Start;
        for(int j=0;j<212;j++)session.Advance(testNow+=10,()=>null);
        Pulse();
        Assert(Clock.Text=="35:20" && planner.TaskSeconds(code.Id,day)==2120 && planner.Data.Entries.Last().End==liveStart.AddSeconds(2120),
            "live timer 35:20 matches calendar and task");
        Click(ScheduleNav);ImageOf(root,"schedule",1120,791);ImageOf(root,"schedule-small",820,566);
        var draft=new PlanEntry{Start=day.AddDays(1).AddHours(17),End=day.AddDays(1).AddHours(18)};
        bool dismissed=false;
        var inline=calendar.BuildQuickEditor(draft,()=>dismissed=true);
        inline.TaskBox.SelectedIndex=1;
        Assert(inline.Draft.TaskId!=null && planner.EntryColor(inline.Draft)==planner.TaskColor(inline.Draft.TaskId) &&
            inline.Draft.Color==null && inline.TitleBox.Text.Length!=0,"浮窗关联任务可带入标题和分组颜色");
        inline.TitleBox.Text="齿轮传动方案评审";Click(inline.Colors[4]);
        Assert(inline.Draft.Color==PlannerHost.Palette[3] && draft.Color==null,"手选颜色只改草稿");
        var top=(Grid)root;
        inline.HorizontalAlignment=HorizontalAlignment.Left;inline.VerticalAlignment=VerticalAlignment.Top;
        inline.Margin=new Thickness(522,233,0,0);
        Grid.SetColumn(inline,1);Panel.SetZIndex(inline,30);top.Children.Add(inline);
        ImageOf(root,"quick-calendar",1340,846);
        top.Children.Remove(inline);
        inline.ToBox.Text="17:00";Click(inline.SaveButton);
        Assert(!dismissed && inline.Error.Visibility==Visibility.Visible,"浮窗拒绝零时长");
        inline.ToBox.Text="18:15:29";Click(inline.SaveButton);
        var changedPlan=planner.Data.Entries.Single(e=>e.Id==draft.Id);
        Assert(dismissed && changedPlan.Seconds==4529 && changedPlan.Color==PlannerHost.Palette[3] &&
            changedPlan.Title=="齿轮传动方案评审","浮窗同步时段、手选色和标题");
        var correct=calendar.BuildQuickEditor(changedPlan,()=>{});
        Click(correct.Colors[0]);Click(correct.SaveButton);
        Assert(planner.Data.Entries.Single(e=>e.Id==draft.Id).Color==null,"编辑后可恢复跟随分组");
        planner.DeleteEntry(draft.Id);planner.SelectDay(day);noticeUntil=0;FooterText();
        ImageOf(root,"calendar-wide",1340,846);
        Click(calendar.ViewButton(0));ImageOf(root,"calendar-day",1180,842);
        Click(calendar.ViewButton(2));ImageOf(root,"calendar-month",1260,820);
        Click(calendar.ViewButton(1));
        Click(AnalysisNav);ImageOf(root,"analysis",1120,791);ImageOf(root,"analysis-small",820,566);
        Click(CityNav);ImageOf(root,"city",1120,791);ImageOf(root,"city-small",820,566);
        city.SetMode(2);ImageOf(root,"fleet",1150,820);
        long oldBalance=planner.Balance;
        city.SetMode(3);city.Select(0);city.Select(4);
        Assert(planner.Data.Layout[0]==0 && city.World.ActiveScene?.Layout[0]==4,"换位草稿独立于实际等级和存档");
        city.ApplyDraft();
        Assert(planner.Data.Layout[0]==4 && planner.Balance==oldBalance,"换位保存不扣费");
        city.Select(4);city.Select(0);city.ApplyDraft();city.Select(1);
        city.SetMode(0);noticeUntil=0;FooterText();
        long savedBalance=planner.Balance;
        city.TogglePreview();
        ImageOf(root,"3d-spires",1390,936);
        var spires=city.World.ActiveScene!;
        Assert(SpirePlan.All.All(i=>spires.Picks.ContainsValue(i+100)) && spires.GroundScene!=null,
            $"高架站台均可拾取，整城 {spires.TriangleCount} 个三角形，{spires.MovingParts} 组运动件");
        city.Slice(2,1);ImageOf(root,"3d-cut",1200,850);
        Assert(city.World.ActiveScene!.GroundScene==spires.GroundScene &&
            SpirePlan.All.All(i=>city.World.ActiveScene.Picks.ContainsValue(i+100)==(i<36)),"截到三层，复用地面且上层不拦截拾取");
        city.Slice(3,2);ImageOf(root,"3d-solo",1120,780);
        Assert(city.World.ActiveScene!.GroundScene==null &&
            SpirePlan.All.All(i=>city.World.ActiveScene.Picks.ContainsValue(i+100)==(i>=36 && i<48)),"单层只保留本层站台、工位与桥");
        foreach(int id in SpirePlan.All.Where(i=>i/SpirePlan.Columns==3))
        {
            var (x,y,z)=SpirePlan.Point(id);
            Assert(city.World.HitSite(city.World.Screen(x,z,y+.3))==100+id,"单层射线命中 "+SpirePlan.Name(id));
        }
        city.Select(136);city.World.InspectEstate(136);ImageOf(root,"3d-garden",1120,810);
        city.Slice(0,0);city.ToggleLight();ImageOf(root,"3d-twilight",1410,940);
        city.ToggleLight();city.SetMode(6);ImageOf(root,"3d-manor",1150,840);
        Assert(Enumerable.Range(400,6).All(i=>city.World.ActiveScene!.Picks.ContainsValue(i)),"六室宅邸均有独立拾取编号");
        city.Select(406);
        ImageOf(root,"3d-dollhouse",1280,900);
        ImageOf(root,"3d-dollhouse-compact",820,566);
        var rooms=city.World.ActiveScene!;
        var cells=city.RoomButtons.Where(b=>b.Visibility==Visibility.Visible).ToArray();
        Assert(cells.Length==6 && cells.Select((b,i)=>city.DropTarget(b.TranslatePoint(new Point(b.ActualWidth/2,b.ActualHeight/2),city))==i).All(ok=>ok),
            "小窗口三行两列的拖动目标与房间面板对应");
        Assert(rooms.Estate.Shared && rooms.Estate.Section==EstateView.Whole &&
            Enumerable.Range(400,6).All(rooms.Picks.ContainsValue) && Enumerable.Range(610,3).All(rooms.Picks.ContainsValue),
            "整栋剖面同时显示六室三层与贯通门厅");
        for(int slot=0;slot<6;slot++)
        {
            var anchor=CityScene.RoomOrigin(slot);
            var point=city.World.Screen(anchor.X,0,anchor.Y+1.4);
            int id=rooms.Estate.AtSlot(slot);
            Assert(city.World.HitSite(point)==400+id,"剖面拾取 "+RoomCatalog.Position(slot)+" "+RoomCatalog.Names[id]);
        }
        city.BeginLayout();city.Select(401);city.Select(400);
        Assert(city.World.ActiveScene!.Estate.AtSlot(0)==0 && city.World.ActiveScene.Estate.AtSlot(4)==1,"可从立面选择两间房跨层调换");
        ImageOf(root,"3d-arrange",1120,810);
        city.FinishLayout(false);
        Assert(city.World.ActiveScene!.Estate.AtSlot(0)==1,"取消排布后恢复原楼层");
        city.BeginLayout();city.SwapRooms(1,0);city.FinishLayout(true);city.HouseView(EstateView.Outside);
        Assert(city.World.ActiveScene!.Estate.AtSlot(0)==0 && planner.Data.Estate.RoomOrder==null,"预览换位同步到外观但不保存");
        city.BeginLayout();city.SwapRooms(0,1);city.FinishLayout(true);
        for(int floor=0;floor<3;floor++)
        {
            city.HouseView(floor);
            ImageOf(root,"3d-landing-"+floor,1130,810);
            Assert(Enumerable.Range(0,6).All(id=>city.World.ActiveScene!.Picks.ContainsValue(400+id)==
                (rooms.Estate.SlotOf(id)/2==floor)) && city.World.ActiveScene!.Picks.ContainsValue(610+floor),
                $"第 {floor+1} 层仅显示本层两间房和公共区域");
        }
        city.HouseView(EstateView.Whole);
        city.ToggleLight();ImageOf(root,"3d-house-evening",1240,855);city.ToggleLight();
        foreach(int room in new[]{0,1,2,3,4,5})
        {
            city.Select(400+room);
            city.Select(700+room);
            city.Select(503);
            Assert(city.World.ActiveScene!.Estate.Room==room && Enumerable.Range(500,6).All(i=>city.World.ActiveScene.Picks.ContainsValue(i)),
                RoomCatalog.Names[room]+"具备六个独立家具位");
            if(room is 0 or 2 or 4)ImageOf(root,"3d-suite-"+room,1130,850);
            city.SetFinish((room+1)%6);
            Assert(city.World.ActiveScene!.Estate.Finish==(room+1)%6 && planner.Data.Estate.Finishes[room]==room,
                "预览装潢不改动 "+RoomCatalog.Names[room]+" 存档");
            if(room==4)ImageOf(root,"3d-suite-mini",820,566);
            city.LeaveRoom();
            Assert(city.World.ActiveScene!.Estate.Shared && city.World.ActiveScene.Estate.Suite(room).Finish==(room+1)%6,
                "退出房间恢复剖面并同步试色");
        }
        Assert(planner.Balance==savedBalance && planner.Data.Estate.Expense==0,"竣工预览、剖切、进入房间不写账本");
        city.SetMode(1);ImageOf(root,"3d-model",1320,912);
        Assert(city.World.ActiveScene!.Picks.ContainsValue(406),"地面城区同样保留独立的河岸私邸");
        city.SetMode(4);ImageOf(root,"3d-avenues",1320,912);
        city.SetLayer(8);ImageOf(root,"3d-coverage",1300,880);
        Assert(city.World.Layer==8 && planner.Town.RoadCount==0,"服务图层不会改变实际规划");
        city.SetLayer(0);
        city.World.SetView(6);ImageOf(root,"3d-valley",1250,900);
        Assert(city.World.View==6 && city.World.ActiveScene!.Estate.Overview &&
            city.World.ActiveScene.Map==spires.Map && SpirePlan.All.All(i=>city.World.ActiveScene.Picks.ContainsValue(i+100)),
            "竣工全图复用高架城区预留的塔基，46 个站台均可拾取");
        Assert(SpirePlan.All.All(id=>{
            var top=SpirePlan.Point(id);
            var p=city.World.Screen(top.x,top.z,top.y+5.7);
            return p.X>20 && p.X<city.World.ActualWidth-20 && p.Y>45 && p.Y<city.World.ActualHeight-45;
        }),"满建全图的六层塔顶和全部站台避开工具栏");
        city.SetMode(0);city.World.SetView(0);
        Assert(city.World.Triangles>25000 && city.World.MechanicalCount>=10,
            $"三维网格 {city.World.Triangles} 个三角形，{city.World.MechanicalCount} 组运动件");
        var originalEye=city.World.Eye;
        city.World.Orbit(2.85,.11);
        ImageOf(root,"3d-back",1260,884);
        Assert((originalEye-city.World.Eye).Length>20,"可绕城观察背面");
        city.Expand(true);city.World.SetView(1);ImageOf(root,"3d-map",1230,902);
        var hitSites=new HashSet<int>();
        var vp=city.World;
        foreach(var plot in CityMap.Plots)
        {
            double x=vp.ActualWidth/2+plot.X*vp.ActualWidth/(.768*vp.Eye.Y);
            double y=vp.ActualHeight/2+plot.Z*vp.ActualWidth/(.768*vp.Eye.Y);
            hitSites.Add(vp.HitSite(new(x,y)));
        }
        Assert(Enumerable.Range(0,6).All(i=>hitSites.Contains(i)),"六座建筑三维射线拾取");
        var travel=vp.Travel;vp.PauseMotion();vp.Step(3);
        Assert(vp.Travel==travel && planner.Working,"停转只控制动画");
        vp.PauseMotion();
        city.World.SetView(2);city.World.Step(.42);
        ImageOf(root,"3d-train",1250,900);
        city.World.SetView(3);ImageOf(root,"3d-zeppelin",1250,900);
        city.World.SetView(5);city.World.Orbit(-.27,-.18);ImageOf(root,"3d-panorama",1480,950);
        city.World.SetView(5);city.ToggleLight();ImageOf(root,"3d-metropolis",1350,930);
        city.World.VisitBench();ImageOf(root,"3d-machine",1260,860);
        city.World.VisitBench();ImageOf(root,"3d-boiler",1260,860);
        Assert(city.World.View==-1 && city.World.ActiveScene?.Map.Buildings>200,"可巡看工位并切换机械");
        city.World.SetView(0);ImageOf(root,"3d-night",1250,900);
        city.World.Inspect(0);ImageOf(root,"3d-workshop",1190,820);
        Assert(planner.Balance==oldBalance && vp.Travel>travel,"预览可运动且不发放奖励");
        city.Expand(false);city.ToggleLight();city.TogglePreview();city.SetMode(0);
        SelectPage(10);ImageOf(root,"album",1120,791);ImageOf(root,"album-small",820,566);
        Click(MiniClock);Click(PauseButton);testNow+=90;Click(PauseButton);
        session.Advance(testNow+=5,()=>null);Click(EndButton());ImageOf(root,"receipt",1120,791);
        Assert(!code.Done && CompleteTask.IsChecked==false && GearNow().Completion==0 &&
            GearChoices.Text.Contains(StatsPage.Time(planner.TaskSeconds(code.Id))),"正计时分段累计，保留任务");
        CompleteTask.IsChecked=true;Click(SaveRoundButton);
        Assert(code.Done && planner.TaskSeconds(code.Id,day)==2125 && planner.ActiveTaskId==null,"review completes linked task with split for pause");
        var correction=planner.Data.Entries.First(e=>e.Start==liveStart).Copy();
        correction.End=correction.Start.AddSeconds(2000);
        var earned=planner.Earned;
        Assert(planner.PutEntry(correction,out _) && planner.TaskSeconds(code.Id,day)==2005 && planner.Earned==earned-2,"calibration updates gears and statistics");
        planner.Save();Click(BoardNav);ImageOf(root,"board-small",820,566);
        Click(HomeNav);TaskPicker.SelectedIndex=0;GoalInput.Text="临时工单";Click(StartButton);
        session.Advance(testNow+=8,()=>null);Click(EndButton());
        AddQuickGoal.IsChecked=true;CompleteTask.IsChecked=true;
        var last=planner.RoundEntries.Single().Copy();last.TaskId=thesis.Id;last.End=last.Start.AddSeconds(3);
        Assert(planner.PutEntry(last,out _),"复盘前可以改关联任务");planner.Save();
        Click(ReviewNav);
        Assert(ReviewedId==thesis.Id && CorrectedSeconds==3 && !CanAddQuickGoal && SummaryLine.Text.Contains("00:03"),"复盘随校准更新");
        Assert(CompleteTask.IsChecked==false && AddQuickGoal.IsChecked==false,"改关联后清除上一个目标的勾选");
        SaveSummary.IsChecked=true;Click(SaveRoundButton);
        Assert(prefs.History[0].Seconds==3 && planner.Data.Tasks.Count==6 && !thesis.Done && thesis.Steps.Count(s=>s.Done)==1,
            "复盘保存校准后的秒数，不能重复建任务或代勾子任务");
        for(int i=0;i<6;i++)
            while(planner.Cost(i)>0) {planner.Data.Builds.Add(i);}
        Click(CityNav);ImageOf(root,"city-full",1120,791);
        Click(HomeNav);
        GoalInput.Text="推导行星齿轮的传动比";GearMode.SelectedIndex=1;GearDifficulty.SelectedIndex=2;
        Click(D15);Click(StartButton);
        Assert(!activityCounter.Available && GearLive.Text.Contains("开工预计"),"验证模式不注册键鼠并保留开工预估");
        var workSample=new ActivitySample("Code","推导与验证",0);
        // 用合成操作数走完整的实时估计和复盘，验证计数不会写到真实设备或真实存档。
        for(int i=1;i<=600;i++)
        {
            session.Advance(++testNow,()=>workSample);
            gearMeter!.Observe(session.Elapsed,"study",0,i%2==0?2:0,i%19==0?1:0,true);
        }
        planner.Sync(600);DrawHome();
        Assert(GearNow() is {Score:100, Keys:600, Clicks:31, Blocks:20,ActiveBlocks:20} &&
            GearEvidence.Text.Contains("600"),"综合时长、前台和分段输入");
        ImageOf(root,"gear-live",1100,805);
        long preview=GearNow().Total;
        Click(EndButton());
        Assert(GearNow().Total==preview && GearNow().Completion==0 && GearScore.Text=="100","预估与结算一致");
        AddQuickGoal.IsChecked=true;CompleteTask.IsChecked=true;
        Assert(GearNow().Completion==5 && GearChoices.Text.Contains("含完成奖励 5"),"手动勾选后才预览完成奖励");
        CompleteTask.IsChecked=false;
        Assert(GearNow().Completion==0 && GearChoices.Text.Contains("保留待办"),"取消勾选立即扣除预览中的完成奖励");
        MissPlus(this,new RoutedEventArgs());
        Assert(GearNow().Score<100,"补记漏报会刷新复盘品质");
        MissMinus(this,new RoutedEventArgs());
        Assert(GearNow().Score==100 && GearNow().Total==preview,"撤销漏报还原金额");
        ImageOf(root,"gear-result",1120,840);
        SaveSummary.IsChecked=true;Click(SaveRoundButton);
        Assert(planner.TaskById(selectedTask) is {Done:false} pending && planner.TaskSeconds(pending.Id)==600 &&
            planner.Data.Tasks.Count==7,"临时目标可以转为待办，继续累计用时");
        Assert(prefs.History[0].Quality==100 && prefs.History[0].SettledGears==preview,"可选复盘存入提交时的品质和收益");
        // 从真实按钮进入施工路径。测试窗口使用独立账本，只在内存中补入施工预算。
        planner.Data.Entries.Add(new(){Title="测试用料",Start=day.AddDays(-10),End=day.AddDays(-8),Focus=true});
        Click(CityNav);city.SetMode(6);
        Assert(city.ProjectAction.IsEnabled && planner.Data.Estate.Rooms==0,"预览后恢复未购买的进度");
        Assert(vp.ActiveScene!.Estate.Shared && Enumerable.Range(800,6).All(vp.ActiveScene.Picks.ContainsValue),
            "首次选址可在三维剖面直接点选全部六个空位");
        var beforeHome=planner.Balance;
        Click(city.RoomButtons.ElementAt(1));Click(city.Designs[4]);
        ImageOf(root,"3d-first-choice",820,566);
        Assert(city.Designs.All(b=>b.IsEnabled) && city.ProjectAction.IsEnabled && planner.Balance==beforeHome,
            "首间可任选六种图纸，选址不扣齿轮");
        Click(city.ProjectAction);
        Assert(planner.Balance==beforeHome-240 && vp.ActiveScene!.Estate.Room==4 && planner.Data.Estate.Layout()[5]==4,
            "从三层东翼茶会厅开工，按所选房型扣款");
        Click(city.ProjectAction);city.SetFinish(2);
        Assert(planner.Data.Estate.Rooms==1 && vp.ActiveScene!.Estate.Items[0]==1 && vp.ActiveScene.Estate.Finish==2,
            "直接为茶会厅安放家具及应用装潢");
        city.LeaveRoom();city.HouseView(EstateView.Whole);
        Assert(vp.ActiveScene!.Estate.Occupied==1 && vp.ActiveScene.Estate.Storeys==3 && vp.ActiveScene.Picks.ContainsValue(404) &&
            !vp.ActiveScene.Picks.ContainsValue(400) && Enumerable.Range(800,5).All(vp.ActiveScene.Picks.ContainsValue) &&
            Enumerable.Range(610,3).All(vp.ActiveScene.Picks.ContainsValue),"顶层先建时保留五个空位及三层升降机");
        ImageOf(root,"3d-high-room",1150,840);
        city.HouseView(0);city.Select(800);
        Assert(vp.ActiveScene!.Estate.Section==0 && vp.ActiveScene.Picks.ContainsValue(801) && !city.Designs[4].IsEnabled,
            "整层留空仍能选择两翼，已购房型不能重复购买");
        city.HouseView(EstateView.Whole);Click(city.RoomStep);city.Select(404);city.Select(800);
        Assert(vp.ActiveScene!.Estate.AtSlot(0)==4 && vp.ActiveScene.Estate.Storeys==1,"仅有一间也可移动到首层空位");
        city.FinishLayout(false);
        Assert(vp.ActiveScene!.Estate.AtSlot(5)==4 && vp.ActiveScene.Estate.Suite(4).Items[0]==1,"取消搬迁后原址与家具保留");
        city.HouseView(EstateView.Outside);ImageOf(root,"3d-cottage",1000,790);
        Click(city.RoomButtons.ElementAt(2));Click(city.Designs[1]);
        var roomBudget=planner.Balance;
        Assert(city.ProjectAction.IsEnabled && city.RoomStep.Visibility==Visibility.Collapsed &&
            planner.Data.Estate.Decks.All(d=>d==0),"没有高架时也可以直接开辟制图工坊");
        ImageOf(root,"3d-expand-home",1150,840);
        Click(city.ProjectAction);
        Assert(planner.Balance==roomBudget-25 && planner.Data.Estate.Rooms==2 && vp.ActiveScene!.Estate.Room==1 &&
            vp.ActiveScene.Estate.AtSlot(5)==4 && vp.ActiveScene.Estate.AtSlot(2)==1,"二层西翼建制图工坊只扣 25 枚，茶会厅保持原位");
        city.SetMode(5);city.Slice(0,1);city.Select(100);
        ImageOf(root,"3d-foundations",820,566);
        var beforeWork=planner.Balance;
        Click(city.ProjectAction);
        Click(city.MapButton);
        Assert(vp.View==6 && vp.ActiveScene!.Estate.Stage(0)==1 && vp.ActiveScene.Picks.ContainsValue(100),
            "只建升降台也直接出现在全图");
        city.Select(100);Click(city.ProjectAction);
        Assert(planner.Balance==beforeWork-26 && planner.Data.Estate.Decks[0]==2 && vp.ActiveScene!.Estate.Stage(0)==2,
            "首层升降台和工位投产后实时更新材料和场景");
        Click(city.MapButton);ImageOf(root,"3d-first-station",1220,860);
        var activeMap=vp.ActiveScene!;
        Assert(vp.View==6 && activeMap.Estate.Overview && !activeMap.Estate.Sky && activeMap.Estate.Stage(0)==2 &&
            activeMap.Picks.ContainsValue(406) && SpirePlan.All.All(i=>activeMap.Picks.ContainsValue(i+100)==(i==0)),
            "全图只显示已投产的 A1 和私邸，不显示其余待建点");
        var tower=SpirePlan.Point(0);
        Assert(vp.HitSite(vp.Screen(tower.x,tower.z,tower.y+.5))==100,"全图射线可选中刚投产的 A1");
        Click(city.DeckLayerButton);
        Assert(vp.ActiveScene==activeMap.GroundScene && !vp.ActiveScene!.Picks.ContainsValue(100),"收起高架复用同一份地面城区");
        Click(city.DeckLayerButton);
        Assert(vp.ActiveScene!.Estate.Stage(0)==2 && vp.View==6,"显示高架保留全图镜头及工位进度");
        city.SetMode(4);city.ChooseTool(1);
        Assert(!vp.ActiveScene!.Estate.HasDecks && vp.Planning,"地面施工收起遮挡的高架");
        Click(city.MapButton);ImageOf(root,"3d-first-station-small",820,566);
        var pin=vp.Screen(tower.x,tower.z,tower.y+.5);
        Assert(vp.HitSite(pin)==100 && !vp.StartDrawing(pin),"城建切回全图时可点站台且不误画铁轨");
        city.Select(vp.HitSite(pin));
        Assert(vp.ActiveScene!.Estate.Sky && vp.ActiveScene.Estate.Floor==0 && city.ProjectAction.IsEnabled,
            "点选已建站台可切回高架并继续施工");
        city.Slice(1,1);Click(city.ProjectAction);
        Assert(planner.Data.Estate.Decks[12]==1 && vp.ActiveScene!.Picks.ContainsValue(112),"上层施工可见");
        city.Slice(0,2);Click(city.MapButton);
        Assert(vp.ActiveScene!.Picks.ContainsValue(112) && vp.ActiveScene.Picks.ContainsValue(100),
            "全图不沿用只看一层的剖切");
        city.TogglePreview();Click(city.MapButton);city.TogglePreview();
        Assert(vp.ActiveScene!.Estate.Stage(0)==2 && vp.ActiveScene.Estate.Stage(12)==1 && !vp.ActiveScene.Picks.ContainsValue(101) &&
            planner.Balance==beforeWork-26-SpirePlan.Cost(12,0),"退出竣工全图恢复两层实际进度与余额");
        city.SetMode(0);
        // Real WPF ticks, fictional foreground only. Measure from just after a window switch.
        var clock=new Session();
        clock.Start("测试短视频响应",1,new Rules(),0);
        var timer=System.Diagnostics.Stopwatch.StartNew();
        var frame=new System.Windows.Threading.DispatcherFrame();
        Candidate? timed=null;
        void Sample(object? sender,EventArgs e)
        {
            var elapsed=timer.Elapsed.TotalSeconds;
            timed=clock.Advance(elapsed,()=>video);
            if(timed!=null || elapsed>5) frame.Continue=false;
        }
        Assert(heartbeat.Interval==TimeSpan.FromSeconds(1),"待机时每秒刷新一次");
        heartbeat.Interval=TimeSpan.FromMilliseconds(250);
        heartbeat.Tick+=Sample;
        heartbeat.Start();
        try { System.Windows.Threading.Dispatcher.PushFrame(frame); }
        finally { heartbeat.Stop();heartbeat.Tick-=Sample;timer.Stop(); }
        Assert(timed is { Info.Kind:"feed", Info.Audible:true } && timer.Elapsed.TotalSeconds is >=2 and <=3,
            $"foreground to reminder with WPF timer {timer.Elapsed.TotalSeconds:F3}s");
        Click(HomeNav);TaskPicker.SelectedIndex=0;GoalInput.Text="退出验证";Click(StartButton);
        Assert(heartbeat.Interval==TimeSpan.FromMilliseconds(250),"开始专注立即恢复 250 毫秒采样");
        // 模拟正常的心跳。一次跳过 13 秒会触发休眠保护，整段不计时。
        for(int i=0;i<52;i++)session.Advance(testNow+=.25,()=>null);
        Click(TrayButton);
        Assert(session.Phase==Phase.Working && !exiting && !IsVisible,"收起到托盘保留本轮计时");
        var ending=planner.Data.Entries.Single(e=>e.Running);
        prefs.CloseAction=CloseBehavior.Tray;
        Close();
        Assert(!exiting && session.Phase==Phase.Working && ending.Running,"关闭设为收起时，点关闭仍保留原计时段");
        menu!.Items[8].PerformClick();
        Assert(exiting && !planner.InProgress && !session.InProgress,"自习中从托盘直接退出会关闭窗口并停止计时");
        Assert(!ending.Running && ending.Title=="退出验证" && ending.Seconds==13 && planner.Data.Entries.Contains(ending),
            "退出时保存完整的 13 秒专注时段");
        return string.Join(Environment.NewLine,log);
        Button EndButton()=>WorkActions.Children.OfType<Button>().First();
    }
}
