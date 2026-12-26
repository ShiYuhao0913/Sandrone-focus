using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace Atelier;

// 直接检查系统通知区域，避免把「请求显示」误当作「图标已经可用」。
internal sealed class TrayIcon : IDisposable
{
    internal const int Callback=0x8000+371;
    internal static readonly int TaskbarCreated=RegisterWindowMessageW("TaskbarCreated");
    private const uint Add=0, Modify=1, Delete=2, SetVersion=4;
    private const uint MessageFlag=1, IconFlag=2, TipFlag=4, InfoFlag=16, GuidFlag=32, ShowTip=128;
    private readonly Guid identity;
    private nint window;
    private bool registered, disposed;
    private string text;
    internal string LastFailure {get;private set;}="";
    internal System.Drawing.Icon Icon {get;private set;}

    internal TrayIcon(bool probe=false)
    {
        Icon=WorkshopIcon.ForTray();
        text=probe?"工坊自习室 · 托盘自检":"工坊自习室";
        // Windows 把 GUID 与可执行文件路径绑定，独立版与 dotnet 宿主不能共用同一个 GUID。
        var path=Path.GetFullPath(Environment.ProcessPath??AppContext.BaseDirectory).ToUpperInvariant();
        var key=(probe?"SandroneFocus.TrayProbe/":"SandroneFocus.Tray/")+path;
        identity=new Guid(SHA256.HashData(Encoding.UTF8.GetBytes(key)).AsSpan(0,16));
    }

    internal string Text
    {
        get=>text;
        set
        {
            if(value==text)return;
            text=value;
            if(!registered)return;
            var data=Data(TipFlag|ShowTip);
            if(!Shell_NotifyIconW(Modify,ref data))registered=false;
        }
    }

    internal bool Present
    {
        get
        {
            if(window==0)return false;
            var id=new Identifier {Size=(uint)Marshal.SizeOf<Identifier>(),Window=window,Guid=identity};
            int result=Shell_NotifyIconGetRect(ref id,out var rect);
            if(result==0 && rect.Right>rect.Left && rect.Bottom>rect.Top)return true;
            LastFailure=$"Shell_NotifyIconGetRect 0x{result:X8}";
            return false;
        }
    }

    internal bool Ensure(nint hwnd,bool refresh=false)
    {
        if(disposed || hwnd==0)return false;
        window=hwnd;
        if(registered && !refresh && Present)return true;
        if(refresh && Icon.Size!=System.Windows.Forms.SystemInformation.SmallIconSize)
        {
            var previous=Icon;
            Icon=WorkshopIcon.ForTray();
            previous.Dispose();
        }
        var data=Data(MessageFlag|IconFlag|TipFlag|ShowTip);
        data.Callback=Callback;
        data.Icon=Icon.Handle;
        // 资源管理器重启后旧条目可能已失效。先更新已有条目，避免重复注册或打乱用户排序。
        registered=Shell_NotifyIconW(Modify,ref data) || Shell_NotifyIconW(Add,ref data);
        if(!registered){LastFailure="NIM_ADD "+Marshal.GetLastPInvokeError();return false;}
        data=Data(0);
        data.Version=4;
        registered=Shell_NotifyIconW(SetVersion,ref data);
        if(!registered){LastFailure="NIM_SETVERSION "+Marshal.GetLastPInvokeError();return false;}
        return Present;
    }

    internal void Notify(string title,string message)
    {
        if(!registered)return;
        var data=Data(InfoFlag);
        data.Title=title;
        data.Info=message;
        data.InfoFlags=0x10|0x80; // 安静通知，并遵守系统的免打扰时段。
        Shell_NotifyIconW(Modify,ref data);
    }

    internal void Remove()
    {
        if(window==0)return;
        var data=Data(0);
        Shell_NotifyIconW(Delete,ref data);
        registered=false;
    }

    public void Dispose()
    {
        if(disposed)return;
        disposed=true;
        Remove();
        Icon.Dispose();
    }

    private IconData Data(uint flags)=>new()
    {
        Size=(uint)Marshal.SizeOf<IconData>(),Window=window,Flags=flags|GuidFlag,Guid=identity,Tip=text
    };

    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    private struct IconData
    {
        public uint Size;
        public nint Window;
        public uint Id,Flags,Callback;
        public nint Icon;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)]public string Tip;
        public uint State,StateMask;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=256)]public string Info;
        public uint Version;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=64)]public string Title;
        public uint InfoFlags;
        public Guid Guid;
        public nint BalloonIcon;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct Identifier { public uint Size; public nint Window; public uint Id; public Guid Guid; }
    [StructLayout(LayoutKind.Sequential)]
    private struct Rect { public int Left,Top,Right,Bottom; }
    [DllImport("shell32.dll",ExactSpelling=true,SetLastError=true)]
    private static extern bool Shell_NotifyIconW(uint action,ref IconData data);
    [DllImport("shell32.dll",ExactSpelling=true)]
    private static extern int Shell_NotifyIconGetRect(ref Identifier id,out Rect rect);
    [DllImport("user32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    private static extern int RegisterWindowMessageW(string name);
}
