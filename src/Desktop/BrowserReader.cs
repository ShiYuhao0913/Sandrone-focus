using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Automation;

namespace Atelier;

/// <summary>Foreground-only browser toolbar lookup. Only a host crosses the worker boundary.</summary>
internal sealed class BrowserReader
{
    private readonly Func<nint,string,CancellationToken,string> inspect;
    private Task<string>? pending;
    private CancellationTokenSource? request;
    private nint window;
    private string process="", caption="", host="";
    private double started=double.NegativeInfinity, expires;

    public BrowserReader(Func<nint,string,CancellationToken,string>? inspector=null) =>
        inspect=inspector??Inspect;

    public void Clear()
    {
        request?.Cancel();
        request?.Dispose();
        request=null;
        window=0;
        process=caption=host="";
        started=double.NegativeInfinity;
        expires=0;
        // Keep the outstanding task until it exits. A stuck provider cannot cause
        // an ever-growing number of workers, even when switching windows.
    }

    public string Read(nint hwnd,string process,string title,double now)
    {
        var client=Client(process);
        if(hwnd==0 || client.Length==0) { Clear(); return ""; }
        if(hwnd!=window || caption!=title || this.process!=client || now<started)
        {
            Clear();
            window=hwnd;
            caption=title;
            this.process=client;
        }
        if(pending is { IsCompleted:true })
        {
            // A cleared request cannot publish a result, even if the same tab was restored.
            if(request!=null && now-started<1.25)
            {
                host=pending.IsCompletedSuccessfully ? pending.Result : "";
                expires=started+1.25;
            }
            request?.Dispose();
            request=null;
            pending=null;
        }
        if(now>=expires) host="";
        if(pending==null && now-started>=.5)
        {
            started=now;
            request=new CancellationTokenSource();
            var token=request.Token;
            pending=Task.Run(()=>
            {
                try
                {
                    if(token.IsCancellationRequested) return "";
                    using var deadline=CancellationTokenSource.CreateLinkedTokenSource(token);
                    deadline.CancelAfter(900);
                    var result=inspect(hwnd,client,deadline.Token);
                    return deadline.IsCancellationRequested ? "" : result;
                }
                catch(Exception) { return ""; } // No provider error logs or URL data.
            });
        }
        return host;
    }

    internal static string Client(string process)
    {
        var name=(process??"").Trim().ToLowerInvariant();
        if(name.EndsWith(".exe",StringComparison.Ordinal)) name=name[..^4];
        return name switch {
            "chrome" or "msedge" or "brave" or "chromium" or "vivaldi" or "opera" or
            "360chrome" or "360chromex" or "slbrowser" or "360se" or "qqbrowser" or "sogouexplorer" or "maxthon" or "quark" or "arc" or
            "firefox" or "waterfox" or "librewolf" or "floorp" or "zen" => name,
            _=>""
        };
    }

    internal static string HostOnly(string value)
    {
        // Browsers may omit the scheme. Cut away path/query/fragment before parsing.
        var text=value.AsSpan().Trim();
        if(text.StartsWith("https://",StringComparison.OrdinalIgnoreCase)) text=text[8..];
        else if(text.StartsWith("http://",StringComparison.OrdinalIgnoreCase)) text=text[7..];
        int stop=text.IndexOfAny('/','?','#');
        if(stop>=0) text=text[..stop];
        if(text.Length is 0 or >300 || text[^1]==':' || text.ContainsAny('@','\\','%')) return "";
        return SitePolicy.NormalizeHost("https://"+text.ToString());
    }

    internal static bool IsAddress(string client,string id,string cls) =>
        Client(client).Length!=0 && (IsGecko(client) ? id=="urlbar-input" :
            cls is "OmniboxViewViews" or "OmniboxView" ||
            id is "addressEditBox" or "view_omnibox" or "omnibox");

    // Some Chromium builds expose no stable class or id. Match a fixed accessible
    // label only on the toolbar edit itself, without retrieving its actual name.
    private static bool HasAddressLabel(AutomationElement edit) =>
        edit.FindFirst(TreeScope.Element,new OrCondition(
            new PropertyCondition(AutomationElement.NameProperty,"地址和搜索栏"),
            new PropertyCondition(AutomationElement.NameProperty,"地址栏和搜索栏"),
            new PropertyCondition(AutomationElement.NameProperty,"Address and search bar"),
            new PropertyCondition(AutomationElement.NameProperty,"Address and Search Bar")))!=null;

    private static bool IsGecko(string client) =>
        client is "firefox" or "waterfox" or "librewolf" or "floorp" or "zen";

    private static string Inspect(nint hwnd,string client,CancellationToken token)
    {
        if(token.IsCancellationRequested || GetForegroundWindow()!=hwnd ||
            GetWindowThreadProcessId(hwnd,out uint pid)==0 || pid==0 || pid>int.MaxValue) return "";
        using var owner=Process.GetProcessById((int)pid);
        if(Client(owner.ProcessName)!=client) return "";
        var cls=new StringBuilder(128);
        if(GetClassNameW(hwnd,cls,cls.Capacity)==0 ||
            cls.ToString()!=(IsGecko(client)?"MozillaWindowClass":"Chrome_WidgetWin_1")) return "";
        bool Active()=>!token.IsCancellationRequested && GetForegroundWindow()==hwnd &&
            !IsIconic(hwnd) && IsWindowVisible(hwnd) &&
            GetWindowThreadProcessId(hwnd,out var current)!=0 && current==pid;
        if(!Active()) return "";
        var root=AutomationElement.FromHandle(hwnd);
        var window=root.Current.BoundingRectangle;
        if(root.Current.ProcessId!=pid || window.IsEmpty || window.Width<160 || window.Height<100) return "";
        var maxY=window.Top+144*Math.Clamp(GetDpiForWindow(hwnd)/96.0,1,5);
        var bar=FindAddress(root,pid,client,maxY,Active);
        if(bar==null || !Active()) return "";

        bool Ready()
        {
            var current=bar.Current;
            return current.ProcessId==pid && !current.IsOffscreen && !current.IsPassword &&
                current.IsEnabled && !current.HasKeyboardFocus && Active();
        }
        var box=bar.Current.BoundingRectangle;
        if(box.IsEmpty || !window.IntersectsWith(box) || box.Width<40 || box.Top>=maxY ||
            !Ready() || !bar.TryGetCurrentPattern(ValuePattern.Pattern,out var pattern) ||
            pattern is not ValuePattern address || !Ready()) return "";
        var result=HostOnly(address.Current.Value);
        return Ready() && !owner.HasExited ? result : "";
    }

    private static AutomationElement? FindAddress(AutomationElement root,uint pid,string client,
        double maxY,Func<bool> active)
    {
        // Raw chrome hierarchy only. Never ask for document descendants, selected
        // text or a page edit value. Limit external calls even on unusual browser trees.
        var walker=TreeWalker.RawViewWalker;
        var cache=new CacheRequest();
        cache.Add(AutomationElement.ProcessIdProperty);
        cache.Add(AutomationElement.ControlTypeProperty);
        cache.Add(AutomationElement.ClassNameProperty);
        cache.Add(AutomationElement.AutomationIdProperty);
        cache.Add(AutomationElement.BoundingRectangleProperty);
        cache.Add(AutomationElement.IsOffscreenProperty);
        int remaining=96;
        AutomationElement? Visit(AutomationElement parent,int depth,bool toolbar)
        {
            if(!active() || depth>13 || remaining<=0) return null;
            var child=walker.GetFirstChild(parent,cache);
            while(child!=null && active() && remaining-- > 0)
            {
                var info=child.Cached;
                var type=info.ControlType;
                var cls=info.ClassName;
                var box=info.BoundingRectangle;
                if(info.ProcessId==pid && (box.IsEmpty || box.Top<maxY))
                {
                    if(toolbar && type==ControlType.Edit && !info.IsOffscreen &&
                        (IsAddress(client,info.AutomationId,cls) ||
                         (!IsGecko(client) && HasAddressLabel(child)))) return child;
                    bool top=type==ControlType.ToolBar || cls is "ToolbarView" or "BrowserToolbar" ||
                        info.AutomationId=="nav-bar";
                    if((top || type==ControlType.Pane || type==ControlType.Group ||
                        type==ControlType.Custom || type==ControlType.ComboBox || type==ControlType.TitleBar) &&
                        type!=ControlType.Document && !SkipBranch(cls))
                    {
                        var found=Visit(child,depth+1,toolbar||top);
                        if(found!=null) return found;
                    }
                }
                if(!active() || remaining<=0) break;
                child=walker.GetNextSibling(child,cache);
            }
            return null;
        }
        return Visit(root,0,false);
    }

    private static bool SkipBranch(string cls) =>
        cls.Contains("WebView",StringComparison.OrdinalIgnoreCase) ||
        cls.Contains("RenderWidget",StringComparison.OrdinalIgnoreCase) ||
        cls.Contains("TabStrip",StringComparison.OrdinalIgnoreCase) ||
        cls.Contains("Bookmark",StringComparison.OrdinalIgnoreCase) ||
        cls.Contains("SidePanel",StringComparison.OrdinalIgnoreCase) ||
        cls.Contains("Popup",StringComparison.OrdinalIgnoreCase);

    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint hwnd,out uint pid);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32.dll")] private static extern bool IsIconic(nint hwnd);
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(nint hwnd);
    [DllImport("user32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    private static extern int GetClassNameW(nint hwnd,StringBuilder buffer,int capacity);
}
