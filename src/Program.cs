using System.Windows;
using System.Reflection;

namespace Atelier;

internal static class Program
{
    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    private static extern bool FreeConsole();

    [STAThread]
    static int Main(string[] args)
    {
        // 兼容旧版由 dotnet 启动的桌面入口。
        if(args is ["--desktop",..])
        {
            FreeConsole();
            args=args[1..];
        }
        if(args is ["--workshop-root",var root,..])
        {
            ResidentFile.UseProjectRoot(root);
            args=args[2..];
        }
        if(args is ["--verify" or "--verify-visits" or "--verify-tray",var output])
        {
            _=new Application { ShutdownMode=ShutdownMode.OnMainWindowClose };
            return args[0] switch
            {
                "--verify-visits"=>Verification.RunVisits(output),
                "--verify-tray"=>Verification.RunTray(output),
                _=>Verification.Run(output)
            };
        }
        AppDomain.CurrentDomain.UnhandledException+=(_,e)=>{
            if(e.ExceptionObject is Exception error)FaultLog.Record("线程",error);
        };
        try
        {
            var app=new Application { ShutdownMode=ShutdownMode.OnMainWindowClose };
            // 保留未处理异常的正常终止语义，避免带着错误状态继续写入计时和存档。
            app.DispatcherUnhandledException+=(_,e)=>FaultLog.Record("界面",e.Exception);
            return Run(app);
        }
        catch(Exception error)
        {
            bool saved=FaultLog.Record("运行",error);
            MessageBox.Show("自习室未能继续运行。"+Environment.NewLine+error.GetBaseException().Message+
                (saved?Environment.NewLine+"本机诊断记录已保存到 "+FaultLog.FileName:""),
                "工坊自习室",MessageBoxButton.OK,MessageBoxImage.Error);
            return 1;
        }
    }

    private static int Run(Application app)
    {
        using var mutex=new Mutex(true,@"Local\SandroneStudyWindowA1",out bool primary);
        using var signal=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\SandroneStudyShowA1");
        if (!primary)
        {
            signal.Set();
            if(!Mutex.TryOpenExisting(@"Local\SandroneStudyPlannerV37",out var active))
                MessageBox.Show("旧版自习室仍在运行。请先结束当前计时并右键托盘图标选择「退出自习室」，再打开 3.7 版。",
                    "工坊自习室 · 版本切换",MessageBoxButton.OK,MessageBoxImage.Information);
            active?.Dispose();
            return 0;
        }
        using var version=new Mutex(false,@"Local\SandroneStudyPlannerV37");
        var w=new MainWindow(false);
        app.MainWindow=w;
        var notify=ThreadPool.RegisterWaitForSingleObject(signal,(_,_)=>app.Dispatcher.InvokeAsync(w.Restore),null,-1,false);
        try { return app.Run(w); }
        finally { notify.Unregister(null); }
    }
}

internal static class Lines
{
    public static readonly Dictionary<int,string> Words=new()
    {
        [1]="怀表我来上弦。说吧，今天打算做完哪一步？",
        [2]="还看下一条？这套推荐机关，倒是把你研究得很透。",
        [3]="先把两个齿轮的齿数写下来。剩下的，有那么难吗？",
        [4]="哼，算对了。茶给你留着呢，别碰那块草莓蛋糕。",
        [5]="你倒有空再开一局。那道题，打算交给我的人偶做吗？",
        [7]="原来是参考资料。嗯，这回该调校的是我的人偶。",
        [8]="目标记下了。你来动手，我来计时。",
        [9]="卡住了？把这一步拆小些，先挑最简单的做。",
        [10]="怀表响了。让我瞧瞧，做到哪一步了？",
        [11]="茶歇结束。回来吧，接着做刚才那一步。",
        [12]="第二次了。现在就停下，回去做正事。",
        [13]="别等下一条了。把视频关掉，回来。",
        [14]="游戏先放一放。我的怀表可没暂停。",
        [15]="做完了？不错。这块蛋糕归你了。",
        [16]="把下一步写下来。下次就从这里开始。",
        [17]="偏得有点远了。回来，先做完手头这一步。",
        [18]="怀表可没停。把这一页收起来，继续吧。",
        [19]="这段闲聊，留到茶歇吧。先把手头的事做完。",
        [20]="人偶都回工位了。你呢，还要再聊一会儿？",
        [21]="米哈游启动器？哼，工坊今天可没安排试玩。",
        [22]="旅行者，先从提瓦特回来。这里还有你的工作。",
        [23]="哔哩哔哩？看课程就报备，闲逛就回来。",
        [24]="又开游戏？先把今天的任务交给我。",
        [25]="手里的事还没做完。别走神了。",
        [26]="听见怀表的声音了吗？你可答应过我，要专心的。",
        [27]="连人偶都知道该开工了。你还在等什么？",
        [28]="我的图纸都改完了。你的进度呢？回来让我看看。",
        [29]="就到这里。现在，切回刚才的工作。",
        [30]="别再跟我说等一会儿。回来，先做完眼前这一步。",
        [31]="怀表还在走，我也还在等。立刻回到工位。",
        [32]="把无关的窗口收起来。现在就动手，我看着呢。",
        [33]="嗯，回来了。就这样，接着刚才的思路。",
        [34]="哼，知道自己回来。还算让人省心。",
        [35]="很好，齿轮又咬合上了。保持这个节奏。",
        [36]="这才像样。好好做，茶我会替你温着。",
        [37]="这道工序合格了。剩下的，交给我的人偶。",
        [38]="做得不错。这张图纸上，准你签个名。",
        [39]="齿轮咬合得正好。来，陪我试试这台机器。",
        [40]="看，灯亮了。这座城，也有你的一份功劳。",
        [41]="我把图纸留在这儿了。下一座，想造什么？",
        [42]="听，钟楼走起来了。连一秒的误差也没有。",
        [43]="这段交谈，是在核对工作吗？给我个准信。",
        [44]="这段影像，是今天要用的资料吗？记得报备。",
        [45]="怀表还在走。你是在推演，还是该歇一会儿了？",
        [46]="怀表停好了。别让我等得太久。",
        [47]="发条已经上好。继续刚才的工序吧。",
    };
    public static byte[] Audio(int key)
    {
        var a=Assembly.GetExecutingAssembly();
        var name=a.GetManifestResourceNames().Single(x=>x.StartsWith($"voice.{key:00}-",StringComparison.Ordinal));
        using var s=a.GetManifestResourceStream(name)!;
        var wav=new byte[s.Length];
        s.ReadExactly(wav);
        return wav;
    }
}
