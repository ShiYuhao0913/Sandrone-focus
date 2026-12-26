using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;

namespace Atelier;

internal static partial class Verification
{
    internal static int RunTray(string dir)
    {
        Directory.CreateDirectory(dir);
        string path=Path.Combine(dir,"tray.txt");
        try
        {
            // 用独立托盘标识和空白测试存档，在当前桌面短暂注册图标，不打扰正在自习的进程。
            var window=new MainWindow(true)
            {
                ShowActivated=false,ShowInTaskbar=false,Opacity=0,
                WindowStartupLocation=WindowStartupLocation.Manual,Left=-32000,Top=-32000
            };
            var log=window.CheckTrayIntegration();
            File.WriteAllLines(path,log);
            return log.Any(line=>line.StartsWith("FAIL ",StringComparison.Ordinal))?1:0;
        }
        catch(Exception ex)
        {
            File.WriteAllText(path,ex.ToString());
            return 1;
        }
    }
}

internal partial class MainWindow
{
    [DllImport("user32.dll",ExactSpelling=true)]
    private static extern nint SendMessageW(nint handle,int message,nint wParam,nint lParam);

    internal List<string> CheckTrayIntegration()
    {
        if(!test)throw new InvalidOperationException();
        try { return ProbeTray(); }
        finally { if(!exiting)ExitWorkshop(); }
    }

    private List<string> ProbeTray()
    {
        var log=new List<string>();
        void Assert(bool ok,string text)
        {
            if(!ok)throw new InvalidOperationException(text);
            log.Add("PASS "+text);
        }
        void Drain()=>Dispatcher.Invoke(()=>{},DispatcherPriority.ContextIdle);
        void HideButton()=>TrayButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,TrayButton));

        InstallTray();
        SourceInitialized+=InstallHotKey;
        StateChanged+=WindowStateChanged;
        Show();
        Drain();
        var handle=new WindowInteropHelper(this).Handle;
        var icon=tray!;
        bool available=handle!=0 && CheckTray() && icon.Present;
        if(!available)
        {
            log.Add("FAIL Windows 通知区未确认图标 · "+icon.LastFailure);
            HideButton();
            Drain();
            Assert(IsVisible && WindowState==WindowState.Minimized && trayFallback,"系统拒绝注册后仍可从任务栏找回");
            Restore();
            Drain();
            Assert(IsVisible && WindowState==WindowState.Normal && !trayFallback,"普通最小化后可恢复");
            return log;
        }
        Assert(icon.Present,"Windows 通知区已登记测试图标并返回位置");
        HideButton();
        Assert(!IsVisible && icon.Present,"收起后图标仍在通知区");
        // 消息只发送给测试窗口，不重启系统任务栏，也不移动用户的鼠标。
        SendMessageW(handle,TrayIcon.Callback,0,0x0202);
        Drain();
        Assert(IsVisible && WindowState!=WindowState.Minimized,"单击图标的回调恢复窗口");
        WindowState=WindowState.Minimized;
        Drain();
        Assert(!IsVisible && icon.Present,"标题栏最小化保留托盘入口");
        icon.Remove();
        Assert(!icon.Present && TrayIcon.TaskbarCreated!=0,"图标移除后可准确识别");
        SendMessageW(handle,TrayIcon.TaskbarCreated,0,0);
        Drain();
        Assert(icon.Present && !IsVisible,"模拟任务栏重建，自动重新注册且保持后台");
        SendMessageW(handle,TrayIcon.Callback,0,0x0401);
        Drain();
        Assert(IsVisible && WindowState==WindowState.Normal,"键盘激活图标可恢复最小化窗口");
        prefs.CloseAction=CloseBehavior.Tray;
        Close();
        Drain();
        Assert(!IsVisible && icon.Present && !exiting,"关闭策略为收起时保留图标");
        menu!.Items[0].PerformClick();
        Drain();
        Assert(IsVisible,"托盘菜单可重新打开主窗口");
        HideButton();
        icon.Dispose();
        for(int i=0;i<3;i++)CheckTray();
        Drain();
        Assert(IsVisible && WindowState==WindowState.Minimized && trayFallback,"托盘失效后恢复到普通最小化状态");
        Restore();
        HideButton();
        Assert(IsVisible && WindowState==WindowState.Minimized && trayFallback,"注册失败时不会隐藏主窗口");
        ExitWorkshop();
        Assert(exiting && !trayCheck.IsEnabled && !icon.Present,"退出停止核验且清除图标");
        return log;
    }
}
