using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Atelier;

internal sealed class StatsPage:UserControl
{
    private readonly PlannerHost host;
    private readonly Action<PlanEntry> edit;
    private readonly Action tasks;
    private readonly ScrollViewer scroll=new(){VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
    private readonly StackPanel layout=new();
    private readonly List<Action> tickers=[];
    private readonly Dictionary<DateTime,long> week=[];
    private DateTime rendered;
    private static readonly string[] Palette=["#2C5476","#348D83","#C68F46","#947298","#B46856","#769FC3","#87994C","#866247","#5C73A5","#44796B"];
    private static Brush B(string color)=>(Brush)new BrushConverter().ConvertFromString(color)!;
    public static string Time(long seconds)=>seconds>=3600?$"{seconds/3600:00}:{seconds/60%60:00}:{seconds%60:00}":$"{seconds/60:00}:{seconds%60:00}";
    private static TextBlock Text(string value,double size=13,string color="#344C63",bool bold=false)=>new(){
        Text=value,FontSize=size,Foreground=B(color),VerticalAlignment=VerticalAlignment.Center,
        FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextTrimming=TextTrimming.CharacterEllipsis
    };
    private static Border Card(UIElement child,int padding=16)=>new(){Background=B("#FFFEFB"),BorderBrush=B("#E4DED4"),
        BorderThickness=new Thickness(1),Padding=new Thickness(padding),CornerRadius=new CornerRadius(13),Margin=new Thickness(5),Child=child};
    private static Button Link(object title,Action click)
    {
        var b=new Button{Content=title,Padding=new Thickness(5,4,5,4),MinHeight=29,FontSize=13,HorizontalContentAlignment=HorizontalAlignment.Stretch};
        b.SetResourceReference(StyleProperty,"Link");
        b.Click+=(_,_)=>click();return b;
    }
    public StatsPage(PlannerHost host,Action<PlanEntry> edit,Action tasks)
    {
        this.host=host;this.edit=edit;this.tasks=tasks;
        HorizontalContentAlignment=HorizontalAlignment.Stretch;VerticalContentAlignment=VerticalAlignment.Stretch;
        layout.Margin=new Thickness(-5,-5,-5,0);scroll.Content=layout;Content=scroll;
    }

    private sealed record Slice(string Title,PlanEntry[] Entries,string Color)
    {
        public long Seconds(DateTime day)=>Entries.Sum(e=>e.On(day));
    }
    private PlanEntry[] DayEntries()=>host.Data.Entries.Where(e=>e.Focus && (e.On(host.Day)>0 ||
        e.Running && e.Start<host.Day.AddDays(1) && e.End>=host.Day)).OrderByDescending(e=>e.Start).ToArray();
    private PlanEntry[] entries=[];
    private long total;
    public void Tick()
    {
        if(!host.Working)return;
        if(entries.Length!=DayEntries().Length){RefreshView();return;}
        DrawNumbers();
    }
    private void DrawNumbers()
    {
        total=entries.Sum(e=>e.On(host.Day));
        for(int j=0;j<7;j++)
        {
            var day=host.Day.AddDays(-j);
            week[day]=j==0?total:host.DailySeconds(day);
        }
        foreach(var refresh in tickers)refresh();
    }
    public void RefreshView()
    {
        if(rendered!=host.Day)scroll.ScrollToTop();
        rendered=host.Day;
        layout.Children.Clear();tickers.Clear();week.Clear();
        var day=host.Day;
        entries=DayEntries();
        var scheduled=host.Data.Tasks.Where(t=>t.Day.Date==day).ToArray();
        int done=scheduled.Count(t=>t.Done);
        var groups=entries.GroupBy(e=>e.TaskId?.ToString()??"goal/"+host.TaskTitle(e))
            .OrderByDescending(g=>g.Sum(e=>e.On(day)))
            .Select((g,i)=>new Slice(host.TaskById(g.First().TaskId)?.Title??host.TaskTitle(g.First()),g.ToArray(),Palette[i%Palette.Length])).ToArray();
        var overview=new UniformGrid{Rows=1,Columns=4};
        void Metric(string name,Func<string> value,Func<string> sub,string color)
        {
            var container=new StackPanel();
            container.Children.Add(Text(name,13,"#626D78"));
            var amount=Text("",26,color,true);amount.Margin=new Thickness(0,5,0,4);
            var detail=Text("",12,"#677481");
            container.Children.Add(amount);container.Children.Add(detail);
            overview.Children.Add(Card(container,14));
            tickers.Add(()=>{amount.Text=value();detail.Text=sub();});
        }
        Metric("实际专注",()=>Time(total),()=>{
            long difference=total-week[day.AddDays(-1)];
            return "较前一日  "+(difference>=0?"+":"−")+Time(Math.Abs(difference));
        },"#244868");
        Metric("任务完成",()=>$"{done} / {scheduled.Length}",()=>"当日清单   ·   预计 "+scheduled.Sum(t=>t.Minutes)+" 分钟","#2B796B");
        Metric("最长连续专注",()=>Time(entries.Select(e=>e.On(day)).DefaultIfEmpty().Max()),
            ()=>$"共 {entries.Length} 段   ·   均值 {Time(total/Math.Max(1,entries.Length))}","#916128");
        Metric("近七日专注",()=>Time(week.Values.Sum()),()=>$"日均 {Time(week.Values.Sum()/7)}   ·   {week.Values.Count(t=>t>0)} 天有记录","#565579");
        layout.Children.Add(overview);
        var center=new Grid();
        center.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1.48,GridUnitType.Star)});
        center.ColumnDefinitions.Add(new ColumnDefinition());
        var chart=new DockPanel();
        var heading=Text("任务用时占比",16,"#293F56",true);
        DockPanel.SetDock(heading,Dock.Top);chart.Children.Add(heading);
        var ring=new Ring();
        var ringContainer=new Grid{Width=178,Height=178,Margin=new Thickness(0,4,12,0),VerticalAlignment=VerticalAlignment.Center};
        ringContainer.Children.Add(ring);
        var number=Text("",19,"#2B4962",true);
        var caption=Text(groups.Length+" 项专注",12,"#7A7165");
        var content=new StackPanel{VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
        number.HorizontalAlignment=caption.HorizontalAlignment=HorizontalAlignment.Center;
        content.Children.Add(number);content.Children.Add(caption);ringContainer.Children.Add(content);
        DockPanel.SetDock(ringContainer,Dock.Left);chart.Children.Add(ringContainer);
        tickers.Add(()=>{number.Text=Time(total);ring.Slices=groups.Select(g=>(g.Seconds(day),g.Color)).ToArray();ring.InvalidateVisual();});
        var legend=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        foreach(var g in groups)
        {
            var line=new DockPanel{Margin=new Thickness(0,6,0,6)};
            var swatch=new Border{Width=10,Height=10,Background=B(g.Color),CornerRadius=new CornerRadius(5),Margin=new Thickness(0,0,8,0)};
            var amount=Text("",13,"#254564",true);var share=Text("",13,"#5B6B79");
            share.Width=59;share.TextAlignment=TextAlignment.Right;
            DockPanel.SetDock(share,Dock.Right);DockPanel.SetDock(amount,Dock.Right);
            line.Children.Add(swatch);line.Children.Add(share);line.Children.Add(amount);
            var title=Text(g.Title);title.Margin=new Thickness(0,0,6,0);line.Children.Add(title);
            legend.Children.Add(line);
            tickers.Add(()=>{
                var s=g.Seconds(day);amount.Text=Time(s);
                share.Text=(total==0?0d:100d*s/total).ToString("0.#")+"%";
                line.ToolTip=$"{g.Title}   ·   {g.Entries.Length} 段   ·   {Time(s)}   {share.Text}";
            });
        }
        if(groups.Length==0)
        {
            var hint=Text("还没有实际专注记录。\n从清单选一项任务开始吧。",13,"#657489");hint.TextWrapping=TextWrapping.Wrap;hint.LineHeight=22;
            legend.Children.Add(hint);legend.Children.Add(Link("去任务清单  ›",tasks));
        }
        chart.Children.Add(new ScrollViewer{Content=legend,MaxHeight=193,VerticalContentAlignment=VerticalAlignment.Center,
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
        center.Children.Add(Card(chart));
        var history=new DockPanel();
        var timeHeader=Text("七日趋势   /   分钟",16,"#293F56",true);
        DockPanel.SetDock(timeHeader,Dock.Top);history.Children.Add(timeHeader);
        var bars=new UniformGrid{Rows=1,Columns=7,Height=180,VerticalAlignment=VerticalAlignment.Bottom};
        for(int col=0;col<7;col++)
        {
            var d=day.AddDays(col-6);
            var stack=new StackPanel{VerticalAlignment=VerticalAlignment.Bottom};
            var n=Text("",11,"#4A657B");n.TextAlignment=TextAlignment.Center;
            var bar=new Border{CornerRadius=new CornerRadius(5,5,2,2),Background=B(d==day?"#B57E3B":"#6A9C9B"),Width=21,Margin=new Thickness(0,6,0,10)};
            var date=Text(d==host.Now.Date?"今日":d.ToString("M/d"),11,d==day?"#865825":"#607080",d==day);date.TextAlignment=TextAlignment.Center;
            stack.Children.Add(n);stack.Children.Add(bar);stack.Children.Add(date);
            var button=Link(stack,()=>host.SelectDay(d));
            button.VerticalContentAlignment=VerticalAlignment.Bottom;button.Padding=new Thickness(0,1,0,1);
            bars.Children.Add(button);
            tickers.Add(()=>{
                long seconds=week[d];bar.Height=Math.Max(3,115.0*seconds/Math.Max(week.Values.Max(),60));
                n.Text=seconds is >0 and <60?"<1":(seconds/60).ToString();
                button.ToolTip=$"{d:M 月 d 日}    {Time(seconds)}";
            });
        }
        history.Children.Add(bars);
        var trend=Card(history);Grid.SetColumn(trend,1);center.Children.Add(trend);layout.Children.Add(center);
        var records=new StackPanel();
        var rowTitle=Text("专注明细   /   点击校准",16,"#293F56",true);rowTitle.Margin=new Thickness(0,0,0,10);records.Children.Add(rowTitle);
        if(entries.Length==0)records.Children.Add(Text("已排期的计划不会计入专注。漏计的时间可以在日程中补记。",13,"#636B77"));
        foreach(var e in entries)
        {
            var row=new Grid();
            foreach(var len in new[]{74,200,-1,88,88,74})row.ColumnDefinitions.Add(new ColumnDefinition{
                Width=len<0?new GridLength(1,GridUnitType.Star):new GridLength(len)});
            TextBlock Cell(int index,string s,string color="#375069")
            {
                var label=Text(s,13,color);Grid.SetColumn(label,index);row.Children.Add(label);return label;
            }
            Cell(0,e.Running?"● 计时中":e.Automatic?"自动":"补记",e.Automatic?"#217466":"#956831");
            var range=Cell(1,"");var title=Cell(2,host.TaskTitle(e));
            title.ToolTip=title.Text;
            var task=host.TaskById(e.TaskId);
            Cell(3,task!=null?$"估 {task.Minutes} 分":"—","#747B87");
            var amount=Cell(4,"");
            Cell(5,e.Running?"进行中":"校准  ›","#8B5C27").TextAlignment=TextAlignment.Right;
            var button=Link(row,()=>{if(e.Running)host.Notify("暂停或结束本轮后，即可校准这条记录。");else edit(e);});
            button.MinHeight=40;
            tickers.Add(()=>{
                range.Text=(e.Start.Date<day?"前日":e.Start.ToString("HH:mm:ss"))+"   —   "+(e.End.Date>day?"24:00:00":e.End.ToString("HH:mm:ss"));
                amount.Text=Time(e.On(day));
                button.ToolTip=$"{e.Start:M/d HH:mm:ss} → {e.End:M/d HH:mm:ss}    {host.TaskTitle(e)}";
            });
            records.Children.Add(new Border{Height=1,Background=B("#ECE8E0")});
            records.Children.Add(button);
        }
        layout.Children.Add(Card(records));DrawNumbers();
    }

    private sealed class Ring:FrameworkElement
    {
        public (long Seconds,string Color)[] Slices=[];
        protected override void OnRender(DrawingContext dc)
        {
            var center=new Point(ActualWidth/2,ActualHeight/2);
            double r=Math.Min(ActualWidth,ActualHeight)/2-16;
            if(r<=0)return;
            dc.DrawEllipse(null,new Pen(B("#EEE9DF"),23),center,r,r);
            long total=Slices.Sum(s=>s.Seconds);
            if(total==0)return;
            double angle=-Math.PI/2;
            Point At(double a)=>new(center.X+r*Math.Cos(a),center.Y+r*Math.Sin(a));
            foreach(var slice in Slices.Where(s=>s.Seconds>0))
            {
                var pen=new Pen(B(slice.Color),23);
                if(slice.Seconds==total){dc.DrawEllipse(null,pen,center,r,r);break;}
                double span=2*Math.PI*slice.Seconds/total;
                double gap=Math.Min(span*.09,.016);
                var path=new StreamGeometry();
                using(var g=path.Open())
                {
                    g.BeginFigure(At(angle+gap),false,false);
                    g.ArcTo(At(angle+span-gap),new Size(r,r),0,span-2*gap>Math.PI,SweepDirection.Clockwise,true,false);
                }
                dc.DrawGeometry(null,pen,path);angle+=span;
            }
        }
    }
}
