using System.Windows;
using System.Windows.Media.Imaging;

namespace Atelier;

internal static class WorkshopIcon
{
    private static readonly Uri Asset=new("pack://application:,,,/Assets/Workshop.ico");

    // 侧栏、提醒与退出面板共用高清图层。托盘按系统尺寸取单独绘制的小图层。
    internal static readonly BitmapFrame Portrait=new IconBitmapDecoder(Asset,
        BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad).Frames.MaxBy(frame=>frame.PixelWidth)!;

    internal static System.Drawing.Icon ForTray()
    {
        using var stream=Application.GetResourceStream(Asset).Stream;
        using var icon=new System.Drawing.Icon(stream,System.Windows.Forms.SystemInformation.SmallIconSize);
        return (System.Drawing.Icon)icon.Clone();
    }
}
