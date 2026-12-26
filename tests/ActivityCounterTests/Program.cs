using System.Windows;
using Atelier;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        int passed=0;
        void Check(bool condition,string label)
        {
            if(!condition)throw new InvalidOperationException(label);
            passed++;
        }

        // 只构造标志位，不显示窗口、注册设备或模拟实际输入。
        using var meter=new ActivityCounter();
        var window=new Window();
        Check(!meter.Available && !meter.Start(window),"尚无窗口句柄时不注册");
        Check(!meter.Start(window) && !meter.Available,"重复启动失败不残留状态");
        Span<byte> key=stackalloc byte[16];
        key.Clear();
        for(int repeat=0;repeat<100;repeat++)meter.AddFlags(1,key);
        Check(meter.Drain()==(0,0),"长按重复消息不能刷次数");
        key[2]=1;
        meter.AddFlags(1,key);
        key[2]=3;
        meter.AddFlags(1,key);
        key[2]=4;
        meter.AddFlags(1,key);
        Check(meter.Drain()==(2,0),"普通键与扩展键仅在松开计数");
        Check(meter.Drain()==(0,0),"读取批次时清零");
        Span<byte> mouse=stackalloc byte[24];
        mouse.Clear();
        meter.AddFlags(0,mouse);
        mouse[4]=0xaa;
        mouse[5]=0x0e;
        meter.AddFlags(0,mouse);
        Check(meter.Drain()==(0,0),"移动、按钮释放和滚轮不计数");
        mouse[4]=0x55;
        mouse[5]=1;
        meter.AddFlags(0,mouse);
        meter.AddFlags(2,mouse);
        Check(meter.Drain()==(0,5),"五键同时按下，非键鼠输入忽略");
        Check(!meter.AddFlags(1,key[..3]) && !meter.AddFlags(0,mouse[..5]),"拒绝截断的标志");
        mouse[4]=1;
        mouse[5]=0;
        meter.AddFlags(0,mouse);
        meter.Stop();
        meter.Stop();
        Check(!meter.Available && meter.Drain()==(0,0),"暂停不跨批次继承输入");
        meter.Dispose();
        Check(!meter.Start(window),"释放后不能重新启动");
        window.Close();
        Console.WriteLine($"键鼠聚合计数通过 {passed} 项模拟测试");
    }
}
