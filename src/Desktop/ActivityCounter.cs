using System.Buffers.Binary;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Atelier;

/// <summary>只在专注期间由窗口线程启用，批次间只保留两项总数。</summary>
internal sealed class ActivityCounter : IDisposable
{
    private const int WmInput=0x00FF;
    private const uint InputSink=0x0100, Remove=1, ReadInput=0x10000003, ReadHeader=0x10000005;
    private const ushort MouseUsage=2, KeyboardUsage=6;
    private static readonly int HeaderBytes=8+IntPtr.Size*2;
    private static readonly uint DeviceBytes=(uint)Marshal.SizeOf<Device>();
    private HwndSource? source;
    private nint target;
    private int keys, clicks;
    private bool disposed;
    public bool Available {get;private set;}

    public bool Start(Window window)
    {
        if(disposed || !window.Dispatcher.CheckAccess())return false;
        var handle=new WindowInteropHelper(window).Handle;
        if(Available && target==handle)return true;
        Stop();
        if(handle==0 || HwndSource.FromHwnd(handle) is not {IsDisposed:false} host)return false;

        // Windows 每个进程每类设备只允许一个接收窗口，不抢占其他组件的注册。
        var registered=Registrations();
        if(registered==null || registered.Any(d=>d.Page==1 && d.Usage is 0 or MouseUsage or KeyboardUsage))
            return false;
        try
        {
            source=host;
            target=handle;
            host.Disposed+=WindowDisposed;
            host.AddHook(WindowMessage);
            Device[] devices=[new(MouseUsage,InputSink,handle),new(KeyboardUsage,InputSink,handle)];
            Available=RegisterRawInputDevices(devices,(uint)devices.Length,DeviceBytes);
        }
        catch(Exception e) when(e is InvalidOperationException or UnauthorizedAccessException)
        {
            Available=false;
        }
        if(!Available)Stop();
        return Available;
    }

    public (int Keys,int Clicks) Drain()
    {
        var totals=(keys,clicks);
        keys=clicks=0;
        return totals;
    }

    public void Stop()
    {
        Available=false;
        keys=clicks=0;
        if(source is not {} host)return;
        source=null;
        host.Disposed-=WindowDisposed;
        if(!host.IsDisposed)host.RemoveHook(WindowMessage);
        // 释放时不影响其他窗口后来注册的设备。移除注册必须传空窗口句柄。
        var active=Registrations();
        foreach(ushort usage in new[]{MouseUsage,KeyboardUsage})
        {
            if(active!=null && !active.Any(d=>d.Page==1 && d.Usage==usage && d.Target==target))continue;
            RegisterRawInputDevices([new(usage,Remove,0)],1,DeviceBytes);
        }
        target=0;
    }

    public void Dispose()
    {
        disposed=true;
        Stop();
    }

    private void WindowDisposed(object? sender,EventArgs args)=>Stop();

    private nint WindowMessage(nint hwnd,int message,nint wParam,nint lParam,ref bool handled)
    {
        if(Available && message==WmInput && hwnd==target && !CountInput(lParam))Stop();
        // 不设置 handled，让普通输入、热键和系统对前台消息的清理照常进行。
        return 0;
    }

    private bool CountInput(nint input)
    {
        // 原始输入接口以整包返回数据。只检查类别和标志，缓冲区在返回前清空。
        Span<byte> packet=stackalloc byte[48];
        try
        {
            uint capacity=(uint)packet.Length;
            ref byte first=ref MemoryMarshal.GetReference(packet);
            if(GetRawInputData(input,ReadHeader,ref first,ref capacity,(uint)HeaderBytes)!=HeaderBytes)return false;
            var kind=BinaryPrimitives.ReadUInt32LittleEndian(packet);
            if(kind>1)return true;
            capacity=(uint)packet.Length;
            uint length=GetRawInputData(input,ReadInput,ref first,ref capacity,(uint)HeaderBytes);
            if(length>packet.Length || length<HeaderBytes)return false;
            return AddFlags(kind,packet[HeaderBytes..(int)length]);
        }
        finally {packet.Clear();}
    }

    internal bool AddFlags(uint kind,ReadOnlySpan<byte> body)
    {
        if(kind==1)
        {
            if(body.Length<4)return false;
            // 仅计松键，长按产生的自动重复不增加次数。
            if((body[2]&1)!=0 && keys<int.MaxValue)keys++;
        }
        else if(kind==0)
        {
            if(body.Length<6)return false;
            // 鼠标前五个按钮的按下标志可同时出现。排除松开、移动、滚轮。
            uint down=BinaryPrimitives.ReadUInt16LittleEndian(body[4..])&0x155u;
            clicks=(int)Math.Min(int.MaxValue,(long)clicks+BitOperations.PopCount(down));
        }
        return true;
    }

    private static Device[]? Registrations()
    {
        uint capacity=16;
        Device[] items=new Device[capacity];
        uint count=GetRegisteredRawInputDevices(items,ref capacity,DeviceBytes);
        if(count==uint.MaxValue && capacity>items.Length && capacity<=4096)
        {
            items=new Device[capacity];
            count=GetRegisteredRawInputDevices(items,ref capacity,DeviceBytes);
        }
        return count<=items.Length ? items[..(int)count] : null;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Device(ushort usage,uint flags,nint target)
    {
        public ushort Page=1,Usage=usage;
        public uint Flags=flags;
        public nint Target=target;
    }

    [DllImport("user32.dll")]
    private static extern bool RegisterRawInputDevices([In] Device[] devices,uint count,uint size);
    [DllImport("user32.dll")]
    private static extern uint GetRegisteredRawInputDevices([Out] Device[] devices,ref uint count,uint size);
    [DllImport("user32.dll")]
    private static extern uint GetRawInputData(nint input,uint command,ref byte data,ref uint size,uint headerSize);
}
