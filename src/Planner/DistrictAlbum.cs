using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Atelier;

// 图册与分析共用记录，不另存截图或每日汇总。
// 校准历史记录后，街景也随之更新。
internal sealed class DistrictAlbum:UserControl
{
    private readonly PlannerHost host;
    private readonly Action<DateTime> details;
    private readonly UniformGrid gallery=new(){Columns=4,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(-5,0,-5,0)};
    private readonly ScrollViewer scroll=new(){VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
    private readonly TextBlock summary=Label(14,"#4C6976"),pageName=Label(13,"#506378");
    private readonly Button earlier=new(){Content="更早  ›"},recent=new(){Content="‹  较新"};
    private int page;
    private const int Capacity=12;
    private Action? todayTick;
    private static Brush Ink(string color)=>(Brush)new BrushConverter().ConvertFromString(color)!;
    private static TextBlock Label(int size,string ink)=>new(){Foreground=Ink(ink),FontSize=size,
        TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center};
    public DistrictAlbum(PlannerHost host,Action back,Action<DateTime> details)
    {
        this.host=host;this.details=details;
        HorizontalContentAlignment=HorizontalAlignment.Stretch;VerticalContentAlignment=VerticalAlignment.Stretch;
        var root=new DockPanel();
        var head=new DockPanel{Margin=new Thickness(0,0,0,10)};
        var home=new Button{Content="‹  机械城",Padding=new Thickness(12,4,12,4)};
        home.Click+=(_,_)=>back();
        head.Children.Add(home);
        var title=Label(21,"#203E5B");title.FontWeight=FontWeights.SemiBold;title.Text="街区图册";
        title.Margin=new Thickness(16,0,18,0);head.Children.Add(title);
        earlier.Click+=(_,_)=>{page++;scroll.ScrollToTop();RefreshView();};
        recent.Click+=(_,_)=>{page--;scroll.ScrollToTop();RefreshView();};
        pageName.Margin=new Thickness(12,0,12,0);
        foreach(var item in new FrameworkElement[]{earlier,pageName,recent}){DockPanel.SetDock(item,Dock.Right);head.Children.Add(item);}
        head.Children.Add(summary);
        DockPanel.SetDock(head,Dock.Top);root.Children.Add(head);
        var note=Label(14,"#77532D");note.Text="「你把时间交给我，我就替你把这一天建起来。至于那些灯，是你亲手点亮的。」";
        var letter=new Border{Padding=new Thickness(16,11,16,11),Background=Ink("#F7EDDB"),CornerRadius=new CornerRadius(10),Child=note,Margin=new Thickness(0,0,0,7)};
        DockPanel.SetDock(letter,Dock.Top);root.Children.Add(letter);
        scroll.Content=gallery;root.Children.Add(scroll);Content=root;
        scroll.SizeChanged+=(_,e)=>gallery.Columns=e.NewSize.Width>970?4:e.NewSize.Width>690?3:2;
    }
    public void Tick()=>todayTick?.Invoke();
    public void RefreshView()
    {
        gallery.Children.Clear();todayTick=null;
        var today=host.Now.Date;
        var completed=host.Data.Tasks.Where(t=>t.Done && t.CompletedAt!=null)
            .GroupBy(t=>t.CompletedAt!.Value.Date).ToDictionary(g=>g.Key,g=>g.Count());
        var times=new Dictionary<DateTime,long>();
        foreach(var e in host.Data.Entries.Where(e=>e.Focus && e.Seconds>0))
            for(DateTime d=e.Start.Date;d<e.End;d=d.AddDays(1))times[d]=times.GetValueOrDefault(d)+e.On(d);
        var dates=times.Keys.Union(completed.Keys).Append(today).Distinct().OrderDescending().ToArray();
        int pages=(dates.Length+Capacity-1)/Capacity;
        page=Math.Clamp(page,0,pages-1);
        recent.IsEnabled=page>0;earlier.IsEnabled=page<pages-1;
        pageName.Text=$"{page+1} / {pages}";
        summary.Text=$"已收藏 {times.Keys.Union(completed.Keys).Count()} 天   ·   完成 {completed.Values.Sum()} 项";
        foreach(var day in dates.Skip(page*Capacity).Take(Capacity))
        {
            long seconds=times.GetValueOrDefault(day);
            int done=completed.GetValueOrDefault(day);
            var panel=new StackPanel();
            var art=new Border{Height=108,ClipToBounds=true,Child=new DayDistrict(day,seconds,done)};
            panel.Children.Add(art);
            var row=new DockPanel{Margin=new Thickness(6,8,6,6)};
            var date=Label(14,"#204462");date.FontWeight=FontWeights.SemiBold;
            date.Text=(day==today?"今日  ":"")+day.ToString("M 月 d 日");DockPanel.SetDock(date,Dock.Left);
            var time=Label(13,"#287165");time.TextAlignment=TextAlignment.Right;time.Text=StatsPage.Time(seconds);
            row.Children.Add(date);row.Children.Add(time);panel.Children.Add(row);
            var lower=Label(12,"#786349");lower.Margin=new Thickness(6,0,6,4);
            lower.Text=$"{day:yyyy}   ·   周{"日一二三四五六"[(int)day.DayOfWeek]}    /    验收 {done} 项     ›";panel.Children.Add(lower);
            var button=new Button{Content=panel,Padding=new Thickness(7),Margin=new Thickness(5),Background=Ink("#FFFEFA"),
                HorizontalContentAlignment=HorizontalAlignment.Stretch,ToolTip=$"查看 {day:yyyy 年 M 月 d 日} 的专注明细"};
            button.Click+=(_,_)=>details(day);gallery.Children.Add(button);
            if(day==today)
                todayTick=()=>{
                    if(!host.Working)return;
                    long current=host.DailySeconds(day);
                    if(seconds==0 && current>0){RefreshView();return;}
                    time.Text=StatsPage.Time(current);
                    if(current/60!=seconds/60)art.Child=new DayDistrict(day,current,done);
                    seconds=current;
                };
        }
    }
}
