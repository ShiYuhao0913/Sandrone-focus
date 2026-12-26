using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace Atelier;

/// <summary>Non-activating reminder. The session host owns the timeout and closes the window.</summary>
internal sealed class Nudge : Window
{
    private static readonly Brush Navy = Paint(0x24, 0x47, 0x68);
    private static readonly Brush Brass = Paint(0x8B, 0x5C, 0x27);
    private static readonly Brush Ink = Paint(0x26, 0x2D, 0x3A);
    private static readonly Brush Sub = Paint(0x5C, 0x65, 0x72);
    private static readonly Brush Hairline = Paint(0xE2, 0xD9, 0xC9);
    private static readonly Brush Paper = Paint(0xFF, 0xFD, 0xF8);
    private readonly DockPanel delivery=new() { Visibility=Visibility.Collapsed, Margin=new Thickness(1,5,0,0) };
    private readonly TextBlock state=Label("",12,Navy,FontWeights.Medium);
    private readonly Button stopSpeech,retrySpeech;

    internal void Speech(string status,bool stop,bool retry)
    {
        delivery.Visibility=Visibility.Visible;
        state.Text=status;
        state.Foreground=retry?Brass:Navy;
        stopSpeech.Visibility=stop?Visibility.Visible:Visibility.Collapsed;
        retrySpeech.Visibility=retry?Visibility.Visible:Visibility.Collapsed;
    }

    public Nudge(string heading, string line, string detail, Action<string> onAction,
        bool canCorrect, bool offerBreak, bool offerResume, bool chat=false)
    {
        Title = "工坊自习室 · " + heading;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = ShowActivated = Focusable = false;
        AllowsTransparency = Topmost = UseLayoutRounding = true;
        Background = Brushes.Transparent;
        FontFamily = new FontFamily("Microsoft YaHei UI, Microsoft YaHei");
        FontSize = 13;
        WindowStartupLocation = WindowStartupLocation.Manual;
        SizeToContent = SizeToContent.Height;
        Width = Math.Min(390, SystemParameters.WorkArea.Width - 12);
        SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            const int exStyle = -20, noActivate = 0x08000000, toolWindow = 0x80;
            SetWindowLong(hwnd, exStyle, GetWindowLong(hwnd, exStyle) | noActivate | toolWindow);
            HwndSource.FromHwnd(hwnd)?.AddHook(PreventActivation);
        };
        SizeChanged += (_, _) => Place();
        DpiChanged += (_, _) => Dispatcher.InvokeAsync(Place);
        Place();

        var header = new DockPanel();
        var close = ActionButton("×", "dismiss", onAction);
        AutomationProperties.SetName(close, "收起提醒");
        DockPanel.SetDock(close, Dock.Right);
        header.Children.Add(close);
        header.Children.Add(new Image {
            Source = WorkshopIcon.Portrait, Height = 29, Width = 29, Margin = new Thickness(0, 0, 8, 0)
        });
        var name = Label("桑多涅", 14, Navy, FontWeights.SemiBold);
        name.Margin = new Thickness(0, 0, 12, 0);
        header.Children.Add(name);
        header.Children.Add(Label(heading, 13, Brass, FontWeights.Medium));

        var content = new StackPanel();
        content.Children.Add(header);
        var speech = Label(line, 16, Ink, FontWeights.SemiBold);
        speech.Margin = new Thickness(1, 9, 1, 0);
        content.Children.Add(speech);
        if (!string.IsNullOrWhiteSpace(detail))
        {
            var reason = Label(detail, 13, Sub, FontWeights.Normal);
            reason.Margin = new Thickness(1, 6, 1, 0);
            content.Children.Add(reason);
        }
        stopSpeech=ActionButton("停止语音","stop",onAction);
        retrySpeech=ActionButton("重试","retry",onAction);
        DockPanel.SetDock(stopSpeech,Dock.Right);
        DockPanel.SetDock(retrySpeech,Dock.Right);
        delivery.Children.Add(stopSpeech);
        delivery.Children.Add(retrySpeech);
        delivery.Children.Add(state);
        content.Children.Add(delivery);
        var actions = new WrapPanel {
            HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(-7, 9, 0, 0)
        };
        if (canCorrect) actions.Children.Add(ActionButton(chat?"工作沟通":"报备此页", "allow", onAction));
        if (chat) actions.Children.Add(ActionButton("是闲聊", "social", onAction));
        else if (offerBreak) actions.Children.Add(ActionButton("休息 5 分钟", "rest", onAction));
        if (offerResume) actions.Children.Add(ActionButton("继续自习", "resume", onAction, true));
        actions.Children.Add(ActionButton("打开自习室", "open", onAction, !offerResume));
        content.Children.Add(actions);

        Content = new Border {
            Child = content, CornerRadius = new CornerRadius(16), Background = Paper,
            BorderBrush = Hairline, BorderThickness = new Thickness(1), Padding = new Thickness(17, 12, 17, 16),
            Margin = new Thickness(9), Effect = new DropShadowEffect {
                Color = Color.FromRgb(0x24, 0x31, 0x42), Opacity = .18, BlurRadius = 10, ShadowDepth = 2
            }
        };
    }

    private void Place()
    {
        // WPF reports the primary working area in logical units, excluding the taskbar.
        Rect area = SystemParameters.WorkArea;
        Left = Math.Max(area.Left, area.Right - Width - 6);
        Top = Math.Max(area.Top, area.Bottom - (ActualHeight > 0 ? ActualHeight : 240) - 6);
    }

    private static TextBlock Label(string text, double size, Brush color, FontWeight weight) => new()
    {
        Style = null, Text = text, FontSize = size, Foreground = color, FontWeight = weight,
        VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap,
        LineHeight = Math.Ceiling(size * 1.5)
    };

    private static Button ActionButton(string text, string key, Action<string> handler, bool primary = false)
    {
        bool dismiss = key == "dismiss";
        var surface = new Border {
            Background = primary ? Navy : dismiss ? Brushes.Transparent : Brushes.White,
            BorderBrush = primary ? Navy : dismiss ? Brushes.Transparent : Hairline,
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8),
            Padding = dismiss ? new Thickness(0) : new Thickness(12, 6, 12, 6),
            MinWidth = 32, MinHeight = dismiss ? 32 : 36,
            Child = new TextBlock {
                Style = null, Text = text, FontSize = dismiss ? 20 : 13,
                FontWeight = primary ? FontWeights.SemiBold : FontWeights.Normal,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                Foreground = primary ? Brushes.White : dismiss ? Sub : Navy
            }
        };
        var button = new Button {
            Style = null, Focusable = false, IsTabStop = false, Cursor = Cursors.Hand, Content = surface,
            Margin = dismiss ? new Thickness(6, 0, -5, 0) : new Thickness(7, 6, 0, 0),
            Template = new ControlTemplate(typeof(Button)) {
                VisualTree = new FrameworkElementFactory(typeof(ContentPresenter))
            }
        };
        AutomationProperties.SetName(button, text);
        button.MouseEnter += (_, _) => surface.BorderBrush = Brass;
        button.MouseLeave += (_, _) => surface.BorderBrush = primary ? Navy : dismiss ? Brushes.Transparent : Hairline;
        button.PreviewMouseLeftButtonDown += (_, _) => surface.Opacity = .72;
        button.PreviewMouseLeftButtonUp += (_, _) => surface.Opacity = 1;
        button.LostMouseCapture += (_, _) => surface.Opacity = 1;
        button.Click += (_, _) => handler(key);
        return button;
    }

    private static Brush Paint(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }

    private static nint PreventActivation(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        const int wmMouseActivate = 0x21, maNoActivate = 3;
        if (message != wmMouseActivate) return 0;
        handled = true;
        return maNoActivate; // Keep the click while leaving the other app focused.
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(nint hwnd, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static extern int SetWindowLong(nint hwnd, int index, int value);
}
