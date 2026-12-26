using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Atelier;

// The test never calls GetForegroundWindow. Only the launcher's synthetic HWND crosses the process boundary.
internal static partial class Foreground
{
    private static void Require(bool passed, string message)
    {
        if (!passed) throw new InvalidOperationException(message);
    }

    private static void Main(string[] args)
    {
        if (args is ["--test-window", var handle, var pid])
        {
            nint hwnd = nint.Parse(handle);
            Require(GetWindowThreadProcessId(hwnd, out var owner) != 0 && owner == uint.Parse(pid), "Unexpected owner");
            using var parent = Process.GetProcessById((int)owner);
            using var current = Process.GetCurrentProcess();
            Require(parent.ProcessName == current.ProcessName && owner != Environment.ProcessId, "Expected test launcher");
            var sample = ReadWindow(hwnd);
            Require(sample is { IdleSeconds: >= 0 } && sample.Process == current.ProcessName, "Unknown process");
            Require(sample?.Title == "齿轮课 " + new string('齿', CaptionLimit - Prefix.Length), "Cross-process caption filtering or length");
            return;
        }

        Require(ReadWindow(0) == null, "Unavailable window");
        Require(IgnoredProcesses.Contains("credentialuibroker") && IgnoredClasses.Contains("Shell_TrayWnd"), "Ignore list");
        Require(CleanCaption("课程\t https://sample.invalid/a?q=3#s \u200e 教程") == "课程 教程", "HTTPS redaction");
        Require(CleanCaption("www.sample.invalid/a test.invalid/?q=1 file:///a") == "", "Link redaction");
        Require(CleanCaption("a.pdf – 课件") == "a.pdf – 课件", "Ordinary title");
        Require(BrowserCaption("www.bilibili.com - Microsoft Edge")=="www.bilibili.com","Preserve browser host");
        Require(BrowserCaption("https://www.bilibili.com/video/secret?private=abc - Google Chrome")=="www.bilibili.com","Remove browser path and query");
        Require(CleanCaption("A\ud800") == "A", "Truncated character");
        Require(IdleSeconds(100, 1999) == 1 && IdleSeconds(101, 100) == 0, "Idle timestamp");
        Require(IdleSeconds(uint.MaxValue - 1499, 500) == 2, "32-bit wrap");

        // An offscreen, unpainted layered window with no activation, taskbar icon, or input.
        const uint exStyle = 0x08000000 | 0x00080000 | 0x00000080 | 0x00000020;
        const uint style = 0x80000000 | 0x10000000;
        nint dummy = CreateWindowExW(exStyle, "STATIC", Prefix + new string('齿', 512),
            style, -32000, -32000, 1, 1, 0, 0, 0, 0);
        if (dummy == 0) throw new Win32Exception(Marshal.GetLastPInvokeError());
        try
        {
            Require(IsWindowVisible(dummy) && ReadWindow(dummy) == null, "Own process must be ignored");
            var start = new ProcessStartInfo(Environment.ProcessPath!)
            {
                CreateNoWindow = true,
                UseShellExecute = false,
            };
            if (Path.GetFileNameWithoutExtension(start.FileName).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
                start.ArgumentList.Add(typeof(Foreground).Assembly.Location);
            start.ArgumentList.Add("--test-window");
            start.ArgumentList.Add(dummy.ToString());
            start.ArgumentList.Add(Environment.ProcessId.ToString());
            using var reader = Process.Start(start)!;
            Require(reader.WaitForExit(10000) && reader.ExitCode == 0, "Reader failed");
        }
        finally { DestroyWindow(dummy); }
        Require(ReadWindow(dummy) == null, "Stale handle");
        Console.WriteLine("PASS: controlled cross-process window, self/stale/ignored handles, title filter and idle clock");
    }

    private const string Prefix = "齿轮课 https://sample.invalid/private?id=42 ";
    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern nint CreateWindowExW(uint exStyle, string windowClass, string caption,
        uint style, int x, int y, int width, int height, nint parent, nint menu, nint instance, nint data);
    [DllImport("user32.dll")] private static extern bool DestroyWindow(nint window);
}
