using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Win32;
using Forms=System.Windows.Forms;

namespace Atelier;

internal partial class MainWindow
{
    private Nudge? popup;
    private Candidate? popupFor;
    private double popupUntil;
    private TrayIcon? tray;
    private Forms.ContextMenuStrip? menu;
    private readonly System.Windows.Threading.DispatcherTimer trayCheck=new();
    private bool trayFallback, trayHintShown, choosingClose, sessionEnding;
    private int trayFailures;
    private bool hotKey;
    private VoiceAlerts? alerts;
    private Candidate? lastCue;
    private int praiseIndex,moderateIndex,firmIndex,gameIndex,otherIndex;
    private const int PauseId=7311;

    private void StopAll() { StopVoice(); ClosePopup(); }
    private void StopVoice()
    {
        alerts?.Cancel();
        player.Stop();
    }

    private AlertState PlaybackState()
    {
        if(player.IsPlaying)return player.Started?AlertState.Playing:AlertState.Starting;
        return player.Started&&!player.Failed?AlertState.Finished:AlertState.Failed;
    }

    private bool StartAlert(int clip)
    {
        // 每次重新查找选中的端点，不能因耳机断开就切到扬声器。
        bool accepted=player.Play(Lines.Audio(clip),prefs.Device,prefs.Volume);
        outputLost=!accepted && !VoicePlayer.IsAvailable(prefs.Device);
        return accepted;
    }

    private int SelectCue(Decision d,ActivitySample? sample)
    {
        // 用途尚未确认时只询问，不触发强催促或回归计数。
        if(!d.Audible)return d.Kind switch {"chatcheck"=>43,"video"=>44,_=>45};
        if(d.Encouragement)return 33+praiseIndex++%4;
        if(d.FollowThrough || d.Strike>1)
            return d.EpisodeCount>=3 ? 29+firmIndex++%4 : 26+moderateIndex++%3;
        string process=Applications.Key(sample?.Process);
        if(process=="hyp" || (process=="launcher" && sample?.Product=="米哈游启动器"))return 21;
        if(process is "yuanshen" or "genshinimpact")return 22;
        if(sample!=null && (SitePolicy.IsMatch(sample.Site,"bilibili.com") ||
            SitePolicy.IsMatch(sample.Site,"bilibili.tv") || sample.Site=="b23.tv"))return 23;
        if(d.Kind=="game")return gameIndex++%2==0?14:24;
        if(d.Kind=="chat")return 19;
        if(d.Reason=="标题匹配娱乐推荐流")return otherIndex++%2==0?2:13;
        return otherIndex++%2==0?17:25;
    }
    private void ClosePopup()
    {
        popupFor=null;
        var previous=popup; popup=null;
        previous?.Close();
    }

    private void Offer(Candidate hit)
    {
        lastCue=hit;
        if(prefs.Mode==Feedback.Calibrate)
        {
            hit.Delivery="静默校准";
            if(tab==1) DrawReview();
            return;
        }
        var d=hit.Info;
        var title=d.Kind switch { "game"=>"游戏提醒","feed"=>"回到目标","video"=>"确认用途","chat"=>"闲聊提醒","chatcheck"=>"确认聊天用途",_=>"还在自习吗" };
        int clip=SelectCue(d,session.Last);
        hit.CueName=clip switch {21=>"米哈游启动器",22=>"原神",23=>"哔哩哔哩",_=>""};
        if(d.Encouragement)title="回到工作";
        else if(d.FollowThrough || d.Strike>1)title="继续催促";
        string detail=d.Encouragement?"已回到任务，停止催促":d.Audible?
            $"{hit.Summary} · 第 {d.EpisodeCount} 次":$"{d.Reason} · {d.Dwell} 秒";
        Alert(title,clip,detail,hit);
    }

    // 所有监督弹窗只经过这个入口。弹窗文字、声音和复盘状态共用一条请求。
    private void Alert(string title,int clip,string detail,Candidate? candidate=null,bool resume=false)
    {
        if(protectedDesktop || exiting || prefs.Mode==Feedback.Calibrate)return;
        bool Valid()=>candidate==null || candidate==session.LastTriggered;
        Nudge? card=null;
        void ShowCard()
        {
            Line(clip);
            if(!test)card=Popup(title,clip,detail,candidate,resume);
        }
        void Update(string message,bool stop=false,bool retry=false)
        {
            if(candidate!=null)
            {
                candidate.Delivery=message;
                if(tab==1)DrawReview();
            }
            if(card!=null && card==popup)
            {
                card.Speech(message,stop,retry);
                if(retry)popupUntil=Math.Max(popupUntil,Now+8);
            }
        }
        if(prefs.Mode==Feedback.Text || prefs.Volume==0 || test)
        {
            ShowCard();
            Update(prefs.Mode==Feedback.Text?"仅文字":prefs.Volume==0?"音量为零，请在设置中调整":"模拟语音");
            return;
        }
        alerts??=new(StartAlert,PlaybackState,player.Stop);
        alerts.Enqueue(clip,Now,Valid,ShowCard,state=>
        {
            switch(state)
            {
                case AlertState.Waiting:Update("等待上一条播完");break;
                case AlertState.Starting:Update("准备播放",true);break;
                case AlertState.Playing:Update("正在播放",true);break;
                case AlertState.Finished:Update("播放完毕");break;
                case AlertState.Retrying:Update("正在重试原输出设备",true);break;
                case AlertState.Expired:Update("场景已变化或超时，已跳过");break;
                case AlertState.Cancelled:Update("播放已停止");break;
                case AlertState.Failed:
                    var reason=outputLost?"选定输出不可用":"设备播放失败";
                    Update(reason,retry:true);
                    Notify(reason+"，请检查音频设备或点击弹窗中的「重试」。",8);
                    break;
            }
        });
    }

    private Nudge Popup(string title,int clip,string detail,Candidate? candidate,bool resume)
    {
        ClosePopup();
        popupUntil=Now+(candidate?.Info.Encouragement==true?5:12);
        popupFor=candidate;
        popup=new Nudge(title,Lines.Words[clip],detail,action=>
        {
            bool valid=candidate==null || candidate==session.LastTriggered;
            if(action=="stop"){StopVoice();return;}
            ClosePopup();
            if(!valid) return;
            switch(action)
            {
                case "retry":Alert(title,clip,detail,candidate,resume);break;
                case "allow": Mark(true,candidate);break;
                case "social": Mark(false,candidate);break;
                case "rest": Rest();break;
                case "resume": if(session.Phase==Phase.Paused) PauseOrResume();break;
                case "open": Restore();break;
            }
        },candidate is {Info.Encouragement:false},candidate is {Info.Encouragement:false},resume,
            candidate?.Info.Kind is "chat" or "chatcheck");
        popup.Show();
        return popup;
    }

    private void InstallTray()
    {
        menu=new Forms.ContextMenuStrip();
        Forms.ToolStripItem Item(string text,Action action)=>menu.Items.Add(text,null,(_,_)=>{
            // 等菜单的本机回调退出后，再操作主窗口和释放菜单。
            void Invoke(){if(!exiting && !choosingClose && !protectedDesktop)action();}
            if(test)Invoke();else Dispatcher.InvokeAsync(Invoke);
        });
        var show=Item("打开工坊自习室",Restore);
        var toggle=Item("暂停自习",()=>PauseOrResume());
        var rest=Item("休息 5 分钟",()=>Rest());
        var allow=Item("将最近窗口设为资料",()=>MarkStudy());
        var flag=Item("将最近窗口标为分心",()=>MarkDistraction());
        var mute=Item("仅文字",()=>ModePicker.SelectedIndex=prefs.Mode==Feedback.Voice?1:0);
        var end=Item("结束本轮并复盘",()=> {EndStudy();Restore();});
        menu.Items.Add(new Forms.ToolStripSeparator());
        Item("退出自习室",ExitWorkshop);
        menu.Opening+=(_,_)=>{
            show.Text=session.InProgress?"工坊自习室 · "+TimerText():"打开工坊自习室";
            toggle.Enabled=end.Enabled=session.InProgress;
            toggle.Text=session.Phase==Phase.Working?"暂停自习":"继续自习";
            rest.Enabled=session.Phase is Phase.Working or Phase.Paused;
            allow.Enabled=flag.Enabled=session.Phase==Phase.Working&&session.Last!=null;
            allow.Text=RecentChat?"工作沟通 · 暂停提醒 5 分钟":"报备最近一页为学习资料";
            flag.Text=RecentChat?"将最近聊天标为闲聊":"将最近窗口标为分心";
            mute.Text=prefs.Mode==Feedback.Voice?"切换为仅文字":"开启语音提醒";
        };
        tray=new TrayIcon(test);
        trayCheck.Tick+=(_,_)=>CheckTray();
    }

    private bool CheckTray(bool refresh=false)
    {
        if(exiting || tray==null)return false;
        bool available=tray.Ensure(new WindowInteropHelper(this).Handle,refresh);
        trayFailures=available?0:trayFailures+1;
        // 正常情况下低频核验。任务栏重启时给 Explorer 几秒钟重建通知区。
        trayCheck.Interval=TimeSpan.FromSeconds(trayFailures is >0 and <5?1:15);
        if(!trayCheck.IsEnabled)trayCheck.Start();
        if(trayFailures>=3 && !IsVisible && !protectedDesktop)KeepInTaskbar();
        return available;
    }

    private void KeepInTaskbar()
    {
        trayFallback=true;
        if(WindowState!=WindowState.Minimized)WindowState=WindowState.Minimized;
        if(!IsVisible)
        {
            var activate=ShowActivated;
            ShowActivated=false;
            try { Show(); }
            finally { ShowActivated=activate; }
        }
    }

    private WindowState restoreState=WindowState.Normal;
    private void WindowStateChanged(object? sender,EventArgs e)
    {
        if(WindowState==WindowState.Minimized)
        {
            if(!trayFallback)MinimizeToTray();
            return;
        }
        restoreState=WindowState;
        if(trayFallback)
        {
            trayFallback=false;
            RefreshAfterTray();
            Notify("系统未确认托盘图标，已保留任务栏入口。若反复出现，请退出后从桌面「工坊自习室」快捷方式启动。",12);
        }
    }
    private void ToTray(object sender,RoutedEventArgs e)=>MinimizeToTray();
    private void MinimizeToTray()
    {
        if(exiting || choosingClose || !IsVisible)return;
        if(!CheckTray(true)){KeepInTaskbar();return;}
        Hide();
        if(!trayHintShown && !test && prefs.Mode!=Feedback.Calibrate)
        {
            trayHintShown=true;
            tray?.Notify("工坊自习室已在后台","点右下角的机械人偶图标即可恢复。图标可能在 ∧ 中，也可再次打开自习室。");
        }
    }
    private void ExitWorkshop()
    {
        if(exiting || choosingClose)return;
        exiting=true;Close();
    }
    private void OnSessionEnding(object sender,SessionEndingCancelEventArgs e)
    {
        // 注销可能被其他应用取消。仅跳过本次关机的关闭确认，不冻结计时或恢复入口。
        sessionEnding=true;
        Dispatcher.InvokeAsync(()=>sessionEnding=false);
    }

    public void Restore()
    {
        if(exiting || protectedDesktop || choosingClose)return;
        bool background=!trayFallback && (!IsVisible || WindowState==WindowState.Minimized);
        if(WindowState==WindowState.Minimized)WindowState=restoreState;
        if(!IsVisible)Show();
        if(background)RefreshAfterTray();
        if(!test)Activate();
        if(session.Phase==Phase.Review && tab!=1) SelectPage(1);
    }

    private void RefreshAfterTray()
    {
        if(session.InProgress)UpdatePasses();
        DrawHome();
    }

    private void InstallHotKey(object? sender,EventArgs e)
    {
        var hwnd=new WindowInteropHelper(this).Handle;
        HwndSource.FromHwnd(hwnd)?.AddHook(WindowMessage);
        CheckTray(true);
    }
    private void BindPause(bool enable)
    {
        if(test || enable==hotKey) return;
        var hwnd=new WindowInteropHelper(this).Handle;
        if(enable) hotKey=RegisterHotKey(hwnd,PauseId,0x4003,0x77);
        else { UnregisterHotKey(hwnd,PauseId); hotKey=false; }
    }
    private nint WindowMessage(nint hwnd,int message,nint wParam,nint lParam,ref bool handled)
    {
        if(exiting)return 0;
        if((message==TrayIcon.TaskbarCreated && message!=0) || message==0x02E0 || message==0x007E)
        {
            // 任务栏重建或 DPI、显示配置变化。等待 WPF 处理完本次窗口消息再更新图标。
            Dispatcher.InvokeAsync(()=>CheckTray(true));
        }
        if(message==TrayIcon.Callback)
        {
            const int select=0x0400,keySelect=0x0401,balloonClick=0x0405,context=0x007B,leftUp=0x0202,rightUp=0x0205;
            int action=(int)(lParam & 0xffff);
            if(action is select or keySelect or balloonClick or leftUp)Dispatcher.InvokeAsync(Restore);
            if(action is context or rightUp)
            {
                var point=new System.Drawing.Point((short)(long)wParam,(short)((long)wParam>>16));
                Dispatcher.InvokeAsync(()=>{
                    if(exiting || protectedDesktop || choosingClose || menu==null || menu.Visible)return;
                    SetForegroundWindow(hwnd);
                    menu.Show(action==rightUp || (point.X==-1 && point.Y==-1)?Forms.Cursor.Position:point);
                });
            }
            handled=true;
            return 0;
        }
        if(message==0x0312&&wParam==PauseId&&session.InProgress&&!protectedDesktop)
        {
            PauseOrResume();handled=true;
            if(!IsVisible && prefs.Mode!=Feedback.Calibrate)
                Alert(PhaseLabel.Text,session.Phase==Phase.Working?47:46,
                    session.Phase==Phase.Working?"重新开始计时。":"已暂停计时和监督。",resume:session.Phase==Phase.Paused);
        }
        return 0;
    }
    [DllImport("user32.dll")] static extern bool RegisterHotKey(nint h,int id,uint modifiers,uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(nint h,int id);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(nint h);

    private void OnSessionSwitch(object sender,SessionSwitchEventArgs e)
    {
        if(e.Reason is SessionSwitchReason.SessionLock or SessionSwitchReason.RemoteDisconnect or SessionSwitchReason.ConsoleDisconnect)
            Dispatcher.InvokeAsync(()=>Protect(true));
        if(e.Reason is SessionSwitchReason.SessionUnlock or SessionSwitchReason.RemoteConnect or SessionSwitchReason.ConsoleConnect)
            Dispatcher.InvokeAsync(()=>Protect(false));
    }
    private void OnPower(object sender,PowerModeChangedEventArgs e)
    {
        if(e.Mode==PowerModes.Suspend) Dispatcher.InvokeAsync(()=>Protect(true,true));
        if(e.Mode==PowerModes.Resume) Dispatcher.InvokeAsync(()=>Protect(false,true));
    }
    private bool locked, suspended;
    private void Protect(bool enter,bool sleep=false)
    {
        if(sleep)suspended=enter;else locked=enter;
        protectedDesktop=locked||suspended;
        RefreshSceneClocks();
        if(!enter||exiting)return;
        ClearReaders();
        StopAll();
        if(session.InProgress)
        {
            session.Pause(Now);
            SuspendCounting();
            planner.Pause((long)session.Elapsed);
            Say("怀表停好了。回来以后，按继续自习。");
            DrawHome();
        }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if(!exiting && !sessionEnding)
        {
            if(choosingClose){e.Cancel=true;return;}
            var action=(CloseBehavior?)prefs.CloseAction;
            if(action==CloseBehavior.Ask)
            {
                choosingClose=true;
                try { action=ChooseWindowAction(); }
                finally { choosingClose=false; }
            }
            e.Cancel=action!=CloseBehavior.Exit;
            // WPF 完成取消关闭之后才能安全隐藏同一个窗口。
            if(action==CloseBehavior.Tray)Dispatcher.InvokeAsync(MinimizeToTray);
        }
        base.OnClosing(e);
    }
    protected override void OnClosed(EventArgs e)
    {
        exiting=true;heartbeat.Stop();trayCheck.Stop();
        if(planner.InProgress)
        {
            session.End(Now);
            SuspendCounting();
            planner.Finish((long)session.Elapsed);
        }
        activityCounter.Dispose();
        if(!test)
        {
            Application.Current.SessionEnding-=OnSessionEnding;
            SystemEvents.SessionSwitch-=OnSessionSwitch;
            SystemEvents.PowerModeChanged-=OnPower;
            BindPause(false);
        }
        ClearReaders();StopAll();player.Dispose();
        tray?.Dispose();
        menu?.Dispose();
        base.OnClosed(e);
    }
}
