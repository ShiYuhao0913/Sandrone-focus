using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Atelier;

internal partial class MainWindow
{
    // 只在用户选择“每次询问”后显示。取消或关闭对话框都保留当前窗口。
    private CloseBehavior? ChooseWindowAction()
    {
        var dialog=new Window
        {
            Owner=this,Icon=Icon,Title="工坊自习室",ShowInTaskbar=false,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,ResizeMode=ResizeMode.NoResize,
            SizeToContent=SizeToContent.Height,Width=454,Background=BrushOf("#F7F9FC"),
            FontFamily=FontFamily,FontSize=14
        };
        dialog.Resources.MergedDictionaries.Add(new ResourceDictionary{Source=new Uri("pack://application:,,,/Theme.xaml")});
        var body=new StackPanel{Margin=new Thickness(21)};
        var heading=new DockPanel();
        heading.Children.Add(new Image{Source=WorkshopIcon.Portrait,Width=35,Height=35,Margin=new(0,0,12,0)});
        heading.Children.Add(new TextBlock{Text="要让工坊在后台运行吗？",FontSize=18,
            FontWeight=FontWeights.SemiBold,Foreground=BrushOf("#1B3952")});
        body.Children.Add(heading);
        body.Children.Add(new TextBlock{TextWrapping=TextWrapping.Wrap,LineHeight=22,Margin=new(0,14,0,19),
            Foreground=BrushOf("#476177"),Text=session.InProgress?
                "最小化会保留本轮计时。退出会结束本轮并保存专注时段，未复盘的提醒明细会清除。":
                session.Phase==Phase.Review?"最小化可稍后继续复盘。退出会清除未提交的复盘明细，已记入日程的时段会保留。":
                "最小化后，单击右下角的机械人偶图标可以恢复窗口。退出后，程序将停止运行。"});
        var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
        CloseBehavior? result=null;
        foreach(var (name,value) in new[]{("取消",CloseBehavior.Ask),("退出程序",CloseBehavior.Exit),("最小化到托盘",CloseBehavior.Tray)})
        {
            var button=new Button{Content=name,Margin=new(7,0,0,0),Padding=new(14,7,14,7),MinHeight=36};
            if(value==CloseBehavior.Ask)button.IsCancel=true;
            else
            {
                if(value==CloseBehavior.Tray){button.SetResourceReference(StyleProperty,"Primary");button.IsDefault=true;}
                button.Click+=(_,_)=>{result=value;dialog.Close();};
            }
            buttons.Children.Add(button);
        }
        body.Children.Add(buttons);dialog.Content=body;dialog.ShowDialog();
        return result;
    }
}
