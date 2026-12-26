using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Atelier;

internal sealed partial class CalendarPage
{
    // 只给日程保存手选色。自动色每次从当前任务分组读取，改组后即可同步。
    private sealed class EntryPalette : DockPanel
    {
        private readonly PlannerHost host;
        private readonly PlanEntry entry;
        private readonly Ellipse automaticDot=new(){Width=9,Height=9,Margin=new Thickness(0,0,5,0)};
        private readonly List<Border> rings=[];
        private static readonly string[] names=["湖蓝","松绿","琥珀","藤紫","蔷薇","橄榄","海青","桃粉"];
        public Button[] Choices {get;}
        public event Action? Changed;

        public EntryPalette(PlannerHost host,PlanEntry entry)
        {
            this.host=host;this.entry=entry;
            Height=30;MaxWidth=320;HorizontalAlignment=HorizontalAlignment.Stretch;
            Choices=new Button[PlannerHost.Palette.Length+1];
            var auto=ButtonOf("",()=>Select(null),"自动配色，关联任务后跟随清单分组");
            auto.Width=63;auto.Padding=new Thickness(0);auto.MinHeight=27;auto.Height=27;
            auto.Margin=new Thickness(0,0,6,0);auto.VerticalAlignment=VerticalAlignment.Center;
            var legend=new StackPanel {Orientation=Orientation.Horizontal};
            legend.Children.Add(automaticDot);
            legend.Children.Add(Text("自动",12,Navy,true));
            auto.Content=legend;Choices[0]=auto;
            Dock(this,auto,System.Windows.Controls.Dock.Left);
            var colors=new System.Windows.Controls.Primitives.UniformGrid{Rows=1,Columns=PlannerHost.Palette.Length};
            for(int i=0;i<PlannerHost.Palette.Length;i++)
            {
                string value=PlannerHost.Palette[i];
                var ring=new Border{CornerRadius=new CornerRadius(14),Width=24,Height=24,
                    Padding=new Thickness(2),BorderThickness=new Thickness(1.5),
                    Child=new Ellipse{Fill=BrushOf(value)}};
                rings.Add(ring);
                var button=ButtonOf("",()=>Select(value),$"手动配色 · {(i<names.Length?names[i]:value)}");
                button.Content=ring;button.Padding=new Thickness(0);button.MinHeight=26;
                button.Background=Brushes.Transparent;button.BorderThickness=new Thickness(1);button.BorderBrush=Brushes.Transparent;
                Choices[i+1]=button;colors.Children.Add(button);
            }
            Children.Add(colors);
            Refresh();
        }
        private void Select(string? color)
        {
            entry.Color=color;Refresh();Changed?.Invoke();
        }
        public void Refresh()
        {
            var autoEntry=entry.Copy();autoEntry.Color=null;
            automaticDot.Fill=BrushOf(host.EntryColor(autoEntry));
            bool isAuto=string.IsNullOrEmpty(entry.Color);
            Choices[0].Background=BrushOf(isAuto?"#E9F0F6":"#F7F8FA");
            Choices[0].BorderBrush=BrushOf(isAuto?"#94ACC1":"#EDF0F2");
            AutomationProperties.SetItemStatus(Choices[0],isAuto?"已选中":"");
            for(int i=0;i<rings.Count;i++)
            {
                bool selected=string.Equals(PlannerHost.Palette[i],entry.Color,StringComparison.OrdinalIgnoreCase);
                rings[i].BorderBrush=selected?BrushOf(PlannerHost.Palette[i]):Brushes.Transparent;
                AutomationProperties.SetItemStatus(Choices[i+1],selected?"已选中":"");
            }
        }
    }
}
