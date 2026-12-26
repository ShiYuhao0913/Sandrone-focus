using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace Atelier;

/// <summary>一次性采样，仅由正在自习的会话调用。不安装钩子，不缓存标题。</summary>
internal static partial class Foreground
{
    private const int CaptionLimit = 256;
    private static readonly HashSet<string> IgnoredClasses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "NotifyIconOverflowWindow",
        "TopLevelWindowForOverflowXamlIsland", "TaskSwitcherWnd", "MultitaskingViewFrame",
        "XamlExplorerHostIslandWindow", "Windows.UI.ActionCenter.ActionCenterWindow",
        "Credential Dialog Xaml Host", "Credential Dialog", "#32770", "#32768"
    };
    private static readonly HashSet<string> IgnoredProcesses = new(StringComparer.OrdinalIgnoreCase)
    {
        "StartMenuExperienceHost", "ShellExperienceHost", "ShellHost", "SearchHost", "SearchApp",
        "TextInputHost", "LockApp", "LogonUI", "CredentialUIBroker", "Winlogon", "Consent",
        "SecurityHealthSystray", "CredentialEnrollmentManager", "AuthHost", "AccountsControlHost"
    };

    public static ActivitySample? Read() => Read(out _);

    public static ActivitySample? Read(out nint hwnd)
    {
        hwnd = GetForegroundWindow();
        var sample = ReadWindow(hwnd);
        return sample is not null && GetForegroundWindow() == hwnd ? sample : null;
    }

    private static ActivitySample? ReadWindow(nint hwnd)
    {
        if (hwnd == 0 || !IsWindowVisible(hwnd) || IsIconic(hwnd) ||
            GetWindowThreadProcessId(hwnd, out var pid) == 0 || pid == 0 ||
            pid > int.MaxValue || pid == Environment.ProcessId) return null;

        var buffer = new StringBuilder(CaptionLimit + 1);
        if (GetClassNameW(hwnd, buffer, buffer.Capacity) == 0 || IgnoredClasses.Contains(buffer.ToString()))
            return null;

        string name,product="";
        uint appPid=pid;
        // 某些商店应用由系统代管外框。只有唯一、可见的 CoreWindow 才归给子应用。
        if(buffer.ToString()=="ApplicationFrameWindow")
        {
            uint childOwner=0;
            bool ambiguous=false;
            EnumChildWindows(hwnd,(child,_)=>{
                var cls=new StringBuilder(80);
                if(IsWindowVisible(child) && GetClassNameW(child,cls,cls.Capacity)>0 &&
                    cls.ToString()=="Windows.UI.Core.CoreWindow" &&
                    GetWindowThreadProcessId(child,out uint childPid)!=0 && childPid!=pid && childPid>0)
                {
                    if(childOwner!=0 && childOwner!=childPid)ambiguous=true;
                    childOwner=childPid;
                }
                return !ambiguous;
            },0);
            if(!ambiguous && childOwner is >0 and <=int.MaxValue)appPid=childOwner;
        }
        try
        {
            using var process = Process.GetProcessById((int)appPid);
            name = process.ProcessName;
            if(appPid!=cachedPid || name!=cachedName || hwnd!=cachedWindow)
            {
                cachedProduct="";cachedWuthering=false;
                cachedPid=appPid;cachedName=name;cachedWindow=hwnd;
                if(Applications.Find(name)==null || Applications.Key(name) is "chatgpt" or "launcher" or "electron" or "codex" or "client-win64-shipping" or "autoupdate")
                {
                    try
                    {
                        string? path=process.MainModule?.FileName;
                        if(path is { Length:>2 } && path[1]==':' && new DriveInfo(path[..1]).DriveType==DriveType.Fixed)
                        {
                            cachedWuthering=path.EndsWith(@"\Wuthering Waves Game\Client\Binaries\Win64\Client-Win64-Shipping.exe",StringComparison.OrdinalIgnoreCase);
                            var file=FileVersionInfo.GetVersionInfo(path);
                            string display=(file.ProductName??file.FileDescription??"").Trim();
                            if(display.Length is >0 and <=64 && !display.Any(char.IsControl) &&
                                display.IndexOfAny(['/', '\\',':'])<0)cachedProduct=display;
                        }
                    }
                    catch(Exception) { /* 元数据不可用时保留进程名。 */ }
                }
            }
            product=cachedProduct;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or
                                    Win32Exception or UnauthorizedAccessException or NotSupportedException)
        {
            return null; // The window exited or the process was protected.
        }
        if (string.IsNullOrWhiteSpace(name) || IgnoredProcesses.Contains(name)) return null;

        buffer.Clear();
        int count = GetWindowTextW(hwnd, buffer, buffer.Capacity);
        // 全屏游戏或启动器可能拒绝提供标题。只对已收录的娱乐进程允许用进程名判断。
        if (count == 0 && Marshal.GetLastPInvokeError() != 0 &&
            Applications.Find(name)?.Policy is not ("game" or "leisure")) return null;
        var input = new LastInput { Size = (uint)Marshal.SizeOf<LastInput>() };
        if (!GetLastInputInfo(ref input) || GetWindowThreadProcessId(hwnd, out var owner) == 0 || owner != pid)
            return null;
        string caption=buffer.ToString();
        return new ActivitySample(name, Applications.Browser(name)?BrowserCaption(caption):CleanCaption(caption),
            IdleSeconds(input.Time, unchecked((uint)Environment.TickCount))) {Product=product,IsWutheringClient=cachedWuthering};
    }

    private static uint cachedPid;
    private static bool cachedWuthering;
    private static nint cachedWindow;
    private static string cachedName="",cachedProduct="";
    private delegate bool EnumChildProc(nint hwnd,nint data);
    [DllImport("user32.dll")] private static extern bool EnumChildWindows(nint parent,EnumChildProc callback,nint data);

    // Windows timestamps are 32-bit millisecond tick counts, including across rollover.
    private static int IdleSeconds(uint last, uint now)
    {
        uint elapsed = unchecked(now - last);
        return elapsed > int.MaxValue ? 0 : (int)(elapsed / 1000);
    }

    private static readonly Regex Links = new(
        @"(?:[a-z][a-z0-9+.-]*://|www\.|(?:[\w-]+\.)+[a-z]{2,}[/#?]|data:|mailto:)\S*",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    private static string BrowserCaption(string caption)
    {
        // 仅标题开头是网址或完整主机时，先保留站名用于匹配。参数和路径仍会剔除。
        var first=caption.Split(" - ",2)[0].Trim();
        if(!first.Any(char.IsWhiteSpace) && (first.StartsWith("www.",StringComparison.OrdinalIgnoreCase) ||
            first.StartsWith("https://",StringComparison.OrdinalIgnoreCase) || first.StartsWith("http://",StringComparison.OrdinalIgnoreCase)))
        {
            var host=SitePolicy.NormalizeHost(first);
            if(host.Length>0)return host;
        }
        return CleanCaption(caption);
    }

    private static string CleanCaption(string caption)
    {
        if (caption.Length > 0 && char.IsHighSurrogate(caption[^1])) caption = caption[..^1];
        return Regex.Replace(Links.Replace(caption, ""), @"[\s\p{Cc}\p{Cf}]+", " ").Trim();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct LastInput { public uint Size, Time; }

    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32.dll")] private static extern bool IsIconic(nint hwnd);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint hwnd, out uint processId);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int GetClassNameW(nint hwnd, StringBuilder name, int capacity);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern int GetWindowTextW(nint hwnd, StringBuilder text, int capacity);
    [DllImport("user32.dll")] private static extern bool GetLastInputInfo(ref LastInput input);
}
