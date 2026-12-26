using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Atelier;

internal sealed partial class CalendarPage
{
    private readonly StackPanel side=new();
    private readonly Grid calendarGrid=new();
    private readonly ContentControl miniMonth=new();
    private readonly StackPanel groupFilters=new();
    private readonly Button groupMenu=ButtonOf("分组 ▾",null,"按任务分组显示日程");
    private readonly HashSet<Guid> hidden=[];
    private readonly TextBlock heading=Text("日程",23,Ink,true);
    private readonly Popup datePopup=new(){AllowsTransparency=true,StaysOpen=false,Placement=PlacementMode.Bottom,VerticalOffset=5};
    private readonly Button newPlan=ButtonOf("＋  新建日程",null);
    private readonly TextBlock dateArrow=Text("▾",13,Slate);
    private static string Tint(string hex,double weight,bool dark=false)
    {
        var c=(Color)ColorConverter.ConvertFromString(hex);
        int Mix(int channel,int ground)=> (int)Math.Round(channel*weight+(dark?ground:255)*(1-weight));
        return $"#{Mix(c.R,16):X2}{Mix(c.G,34):X2}{Mix(c.B,56):X2}";
    }
    private Guid GroupOf(PlanEntry e)=>host.TaskById(e.TaskId)?.GroupId??Guid.Empty;
    private void Header(DockPanel bar)
    {
        newPlan.SetResourceReference(StyleProperty,"Primary");
        newPlan.Padding=new Thickness(15,5,15,5);newPlan.MinHeight=36;newPlan.Margin=new(10,0,0,0);
        newPlan.Click+=(_,_)=>NewEntry();
        Dock(bar,newPlan,System.Windows.Controls.Dock.Right);
        heading.Margin=new Thickness(0,0,20,0);
        Dock(bar,heading,System.Windows.Controls.Dock.Left);
        var today=ButtonOf("今天",()=>{if(Day!=host.Now.Date)host.SelectDay(host.Now.Date);else JumpToNow();});
        today.Margin=new Thickness(0,0,8,0);today.VerticalAlignment=VerticalAlignment.Center;
        Dock(bar,today,System.Windows.Controls.Dock.Left);
    }
    private static Button Arrow(int delta,Action click,string tip)
    {
        var b=ButtonOf("",click,tip);
        b.Content=new System.Windows.Shapes.Path{Data=Geometry.Parse(delta<0?"M8,0 L2,6 8,12":"M2,0 L8,6 2,12"),Stroke=BrushOf(Navy),
            StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeThickness=1.7};
        b.Padding=new Thickness(0);b.Width=29;b.MinHeight=28;b.BorderThickness=new Thickness(0);
        b.Background=Brushes.Transparent;b.VerticalAlignment=VerticalAlignment.Center;
        return b;
    }
    private void RangeButton(DockPanel bar)
    {
        jumps.Children.Add(Arrow(-1,()=>Step(-1),"上一页"));
        jumps.Children.Add(Arrow(1,()=>Step(1),"下一页"));
        Dock(bar,jumps,System.Windows.Controls.Dock.Left);
        var caption=new DockPanel();
        dateArrow.Margin=new(5,0,0,0);
        Dock(caption,dateArrow,System.Windows.Controls.Dock.Right);
        caption.Children.Add(range);
        var b=ButtonOf("",null,"跳到指定日期");
        b.Content=caption;b.Background=Brushes.Transparent;b.BorderThickness=new Thickness(0);
        b.Padding=new Thickness(6,1,6,1);b.HorizontalAlignment=HorizontalAlignment.Left;
        b.Click+=(_,_)=>{
            datePopup.PlacementTarget=b;datePopup.Child=MonthSelector(Day,true);datePopup.IsOpen=true;
        };
        bar.Children.Add(b);
    }
    private void MainArea(Grid root)
    {
        calendarGrid.ColumnDefinitions.Add(new(){Width=GridLength.Auto});
        calendarGrid.ColumnDefinitions.Add(new());
        side.Width=213;side.Margin=new Thickness(0,0,14,0);
        miniMonth.HorizontalContentAlignment=HorizontalAlignment.Stretch;
        side.Children.Add(miniMonth);
        var filterBox=Frame(groupFilters);
        groupMenu.Padding=new(9,2,9,2);groupMenu.MinHeight=26;groupMenu.FontSize=12;
        groupMenu.Click+=(_,_)=>{
            var menu=new ContextMenu{PlacementTarget=groupMenu,Placement=PlacementMode.Top};
            var all=new MenuItem{Header="全部分组"};
            all.Click+=(_,_)=>{hidden.Clear();RefreshView();};
            menu.Items.Add(all);
            foreach(var (id,name) in host.Data.Groups.Select(g=>(g.Id,g.Name)).Append((Guid.Empty,"未关联任务")))
            {
                var choice=new MenuItem{Header=name,IsCheckable=true,IsChecked=!hidden.Contains(id)};
                choice.Click+=(_,_)=>{if(!hidden.Add(id))hidden.Remove(id);RefreshView();};
                menu.Items.Add(choice);
            }
            menu.IsOpen=true;
        };
        filterBox.Margin=new Thickness(0,12,0,0);
        groupFilters.Margin=new Thickness(13,11,13,11);
        side.Children.Add(filterBox);
        Add(calendarGrid,new ScrollViewer{Content=side,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
        Add(calendarGrid,body,0,1);
        Add(root,calendarGrid,1);
        SizeChanged+=(_,_)=>Responsive();
        Unloaded+=(_,_)=>datePopup.IsOpen=false;
    }
    private void Responsive()
    {
        bool small=ActualWidth<835;
        heading.Visibility=small?Visibility.Collapsed:Visibility.Visible;
        live.Visibility=host.Working && ActualWidth>=970?Visibility.Visible:Visibility.Collapsed;
        side.Visibility=ActualWidth>=987 && scale==Scale.Week?Visibility.Visible:Visibility.Collapsed;
        groupMenu.Visibility=side.Visibility==Visibility.Visible?Visibility.Collapsed:Visibility.Visible;
        groupMenu.Content=hidden.Count>0?"已筛选 ▾":"分组 ▾";
        tip.Visibility=ActualWidth>=760?Visibility.Visible:Visibility.Collapsed;
    }
    private Border MonthSelector(DateTime month,bool popup)
    {
        var pad=new StackPanel{Margin=new Thickness(12,12,12,10)};
        var row=new DockPanel();
        void Browse(int dir)
        {
            if(month.Year<=2 && dir<0 || month.Year>=9998 && dir>0)return;
            var next=MonthSelector(month.AddMonths(dir),popup);
            if(popup)datePopup.Child=next;else miniMonth.Content=next;
        }
        Dock(row,Arrow(1,()=>Browse(1),"下月"),System.Windows.Controls.Dock.Right);
        Dock(row,Arrow(-1,()=>Browse(-1),"上月"),System.Windows.Controls.Dock.Right);
        var cap=Text($"{month:yyyy 年 M 月}",14,Ink,true);cap.Margin=new(4,0,0,0);row.Children.Add(cap);pad.Children.Add(row);
        var m=new UniformGrid{Columns=7,Rows=7,Margin=new Thickness(0,5,0,0),Height=popup?220:182};
        foreach(var label in Weekdays){var text=Text(label,11,Slate);text.TextAlignment=TextAlignment.Center;m.Children.Add(text);}
        var start=StartOfRange(month,Scale.Month);
        for(int n=0;n<42;n++)
        {
            var date=start.AddDays(n);
            bool active=date==Day,today=date==host.Now.Date;
            bool inWeek=scale==Scale.Week && date>=First && date<First.AddDays(7);
            var b=ButtonOf(date.Day.ToString(),()=>{
                datePopup.IsOpen=false;
                host.SelectDay(date);
            },$"{date:M 月 d 日}");
            b.FontSize=12;b.Padding=new Thickness(0);b.MinHeight=0;b.Margin=new Thickness(1);
            b.Background=BrushOf(active?Navy:inWeek?"#E6EFF6":"#FFFFFF");
            b.Foreground=BrushOf(active?"#FFFFFF":today?Brass:date.Month==month.Month?Ink:"#A5B3BF");
            b.FontWeight=today || active?FontWeights.SemiBold:FontWeights.Normal;
            b.BorderBrush=BrushOf("#CB994C");b.BorderThickness=new Thickness(today&&!active?1:0);
            m.Children.Add(b);
        }
        pad.Children.Add(m);
        var result=Frame(pad);if(popup)result.Width=264;
        return result;
    }
    private void RefreshRail()
    {
        hidden.RemoveWhere(id=>id!=Guid.Empty && host.GroupById(id)==null);
        miniMonth.Content=MonthSelector(Day,false);
        groupFilters.Children.Clear();
        var row=new DockPanel {Margin=new Thickness(3,0,0,7)};
        var all=ButtonOf("全选",()=>{hidden.Clear();RefreshView();},"显示所有分组");
        all.SetResourceReference(StyleProperty,"Link");all.FontSize=12;all.Padding=new Thickness(7,0,7,0);all.MinHeight=26;
        Dock(row,all,System.Windows.Controls.Dock.Right);row.Children.Add(Text("任务分组",14,Ink,true));
        groupFilters.Children.Add(row);
        foreach(var (id,name,color) in host.Data.Groups.Select(g=>(g.Id,g.Name,g.Color)).Append((Guid.Empty,"未关联任务","#72879C")))
        {
            var b=ButtonOf("",()=>{if(!hidden.Add(id))hidden.Remove(id);RefreshView();},"显示或隐藏"+name);
            b.Background=Brushes.Transparent;b.Padding=new Thickness(4,3,4,3);b.MinHeight=30;
            b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.BorderThickness=new Thickness(0);
            var line=new DockPanel();
            var mark=new Border{Width=15,Height=15,CornerRadius=new(5),Margin=new(0,0,10,0),BorderThickness=new(1),
                Background=hidden.Contains(id)?Brushes.White:BrushOf(color),BorderBrush=BrushOf(color)};
            if(!hidden.Contains(id))mark.Child=new System.Windows.Shapes.Path{Data=Geometry.Parse("M0,4 L3,7 9,0"),Stroke=Brushes.White,
                StrokeLineJoin=PenLineJoin.Round,StrokeThickness=1.6,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
            Dock(line,mark,System.Windows.Controls.Dock.Left);
            line.Children.Add(Text(name,13,hidden.Contains(id)?Slate:Ink));
            b.Content=line;groupFilters.Children.Add(b);
        }
        Responsive();
    }
}
