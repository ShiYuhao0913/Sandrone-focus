using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Atelier;

/// <summary>日、周、月视图与计时器共用同一组时间记录。</summary>
internal sealed partial class CalendarPage : UserControl
{
    private enum Scale { Day, Week, Month }
    private readonly PlannerHost host;
    private Scale scale=Scale.Week;
    private readonly Grid body=new();
    private readonly TextBlock range=Text("",15,Navy,true), summary=Text("",13,Navy,true);
    private readonly TextBlock tip=Text("",12,Slate);
    private readonly StackPanel jumps=new() {Orientation=Orientation.Horizontal};
    private readonly Button[] views=new Button[3];
    internal Button ViewButton(int i)=>views[i];
    private readonly Button plans=ButtonOf("计划",null), actuals=ButtonOf("专注",null);
    private readonly Button live=ButtonOf("",null,"转到正在进行的专注");
    private readonly TextBlock liveName=Text("",12,Teal,true),liveClock=Text("",13,Teal,true);
    private bool showPlans=true,showActuals=true;
    private CalendarCanvas? surface;
    private ScrollViewer? scroller;
    private DateTime renderedDate,renderedToday;
    private Scale renderedScale;
    private DateTime? bringIntoView;
    private readonly Dictionary<Guid,List<TextBlock>> liveLabels=[];
    private readonly Dictionary<DateTime,TextBlock> headerTimes=[];
    private const string Navy="#244E6B", Ink="#193146", Brass="#906127", Teal="#146F64",
        Slate="#64778B", Paper="#FFFFFF", Line="#DDE5ED", Mint="#E0F2EB", Honey="#FCF0D8";
    private static readonly string[] Weekdays=["一","二","三","四","五","六","日"];
    private DateTime Day=>host.Day.Date;
    private DateTime First=>StartOfRange(Day,scale);
    private int Columns=>scale==Scale.Week?7:1;
    private static DateTime StartOfRange(DateTime day,Scale selected)
    {
        var first=selected==Scale.Month?new DateTime(day.Year,day.Month,1):day.Date;
        return selected==Scale.Day?first:first.AddDays(-(((int)first.DayOfWeek+6)%7));
    }
    private static SolidColorBrush BrushOf(string value)
    {
        var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(value));b.Freeze();return b;
    }
    private static TextBlock Text(string s,double size=13,string color=Ink,bool bold=false)=>new()
    {
        Text=s,FontSize=size,Foreground=BrushOf(color),VerticalAlignment=VerticalAlignment.Center,
        FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextTrimming=TextTrimming.CharacterEllipsis
    };
    private static Button ButtonOf(string title,Action? action,string? hint=null)
    {
        var b=new Button { Content=title,Padding=new Thickness(11,4,11,4),MinHeight=32,
            FontSize=13,Cursor=Cursors.Hand,ToolTip=hint };
        AutomationProperties.SetName(b,hint??title);
        if(action!=null)b.Click+=(_,_)=>action();
        return b;
    }
    private static Border Frame(UIElement child,int radius=13)=>new()
    {
        CornerRadius=new CornerRadius(radius),Child=child,BorderThickness=new Thickness(1),
        Background=BrushOf(Paper),BorderBrush=BrushOf(Line),SnapsToDevicePixels=true
    };
    private static void Add(Grid grid,UIElement child,int row=0,int col=0)
    {
        Grid.SetColumn(child,col);Grid.SetRow(child,row);grid.Children.Add(child);
    }
    private static T Dock<T>(DockPanel parent,T child,Dock where) where T:UIElement
    {
        DockPanel.SetDock(child,where);parent.Children.Add(child);return child;
    }

    public CalendarPage(PlannerHost host)
    {
        this.host=host;
        HorizontalContentAlignment=HorizontalAlignment.Stretch;
        VerticalContentAlignment=VerticalAlignment.Stretch;
        var root=new Grid();
        root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        root.RowDefinitions.Add(new RowDefinition());
        root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        var tools=new DockPanel {Margin=new Thickness(0,0,0,15),Height=38};
        Header(tools);
        var modes=new StackPanel {Orientation=Orientation.Horizontal};
        for(int i=0;i<3;++i)
        {
            var choice=(Scale)i;
            var button=ButtonOf(new[]{"日","周","月"}[i],()=>ChangeView(choice),new[]{"日视图","周视图","月视图"}[i]);
            button.MinWidth=43;
            button.BorderThickness=new Thickness(0);
            button.MinHeight=30;
            modes.Children.Add(views[i]=button);
        }
        Dock(tools,new Border {Child=modes,CornerRadius=new CornerRadius(10),Padding=new Thickness(3),
            Background=BrushOf("#E5EBF1"),Margin=new Thickness(10,0,0,0)},System.Windows.Controls.Dock.Right);
        var add=Dock(tools,ButtonOf("补记专注",()=>CreateEntry(null,true), "补录已经发生的专注时间"),System.Windows.Controls.Dock.Right);
        add.Foreground=BrushOf(Teal);add.VerticalAlignment=VerticalAlignment.Center;
        var now=new DockPanel();
        liveClock.Margin=new Thickness(8,0,0,0);liveClock.FontFamily=new FontFamily("Segoe UI Semibold");
        Dock(now,liveClock,System.Windows.Controls.Dock.Right);now.Children.Add(liveName);
        live.Content=now;live.HorizontalContentAlignment=HorizontalAlignment.Stretch;
        live.MaxWidth=190;live.Padding=new Thickness(10,4,10,4);live.Visibility=Visibility.Collapsed;
        live.VerticalAlignment=VerticalAlignment.Center;live.Background=BrushOf(Mint);
        live.BorderBrush=BrushOf("#BBDDD2");live.Margin=new Thickness(0,0,9,0);
        live.Click+=(_,_)=>{bringIntoView=host.Now;showActuals=true;OpenDay(host.Now.Date);};
        Dock(tools,live,System.Windows.Controls.Dock.Right);
        RangeButton(tools);
        Add(root,tools);
        MainArea(root);
        var foot=new DockPanel{Margin=new Thickness(0,11,0,14)};
        plans.Click+=(_,_)=>ToggleFilter(false);actuals.Click+=(_,_)=>ToggleFilter(true);
        foreach(var chip in new[]{plans,actuals})
        {
            chip.FontSize=12;chip.MinHeight=26;chip.Padding=new Thickness(9,2,9,2);chip.Margin=new Thickness(0,0,5,0);
            Dock(foot,chip,System.Windows.Controls.Dock.Left);
        }
        summary.Margin=new Thickness(8,0,15,0);
        Dock(foot,groupMenu,System.Windows.Controls.Dock.Left);
        Dock(foot,summary,System.Windows.Controls.Dock.Left);
        tip.TextAlignment=TextAlignment.Right;
        foot.Children.Add(tip);
        Add(root,foot,2);
        Content=root;
    }
    private void ToggleFilter(bool focus)
    {
        if(focus) showActuals=!showActuals;else showPlans=!showPlans;
        if(!showPlans && !showActuals){showPlans=focus;showActuals=!focus;}
        RefreshView();
    }
    private void ChangeView(Scale next)
    {
        scale=next;
        RefreshView();
    }
    private void Step(int offset)
    {
        try{host.SelectDay(scale==Scale.Month?Day.AddMonths(offset):Day.AddDays(offset*Columns));}
        catch(ArgumentOutOfRangeException){host.Notify("已经到达可查看的日期边界。");}
    }
    private void OpenDay(DateTime date)
    {
        scale=Scale.Day;
        if(date.Date==Day)RefreshView();else host.SelectDay(date.Date);
    }
    private static string Clock(long seconds)=>
        $"{seconds/3600:00}:{seconds/60%60:00}:{seconds%60:00}";
    private static string ShortSpan(long seconds)=>seconds>=3600?
        $"{seconds/3600}时"+(seconds/60%60==0?"":$"{seconds/60%60}分"):seconds>=60?$"{seconds/60}分":$"{seconds}秒";
    private static string Interval(PlanEntry e)=>e.Start.Date==e.End.Date?
        $"{e.Start:HH:mm:ss} – {e.End:HH:mm:ss}":$"{e.Start:M/d HH:mm:ss} – {e.End:M/d HH:mm:ss}";
    private static string Source(PlanEntry e)=>e.Running?"专注中":e.Focus?(e.Automatic?"自动记录":"手动专注"):"计划";
    private long DayTotal(DateTime day)=>host.DailySeconds(day);
    private IEnumerable<PlanEntry> OnDay(DateTime day)=>host.Data.Entries
        .Where(e=>!hidden.Contains(GroupOf(e)) && (e.Focus?showActuals:showPlans)&&e.Start<day.AddDays(1)&&(e.End>day || e.Running&&e.Start.Date==day))
        .OrderBy(e=>e.Start).ThenBy(e=>e.Focus);
    private string NameOf(PlanEntry e)
    {
        var name=host.TaskTitle(e);
        return string.IsNullOrWhiteSpace(name)?(e.Focus?"未分类专注":"未命名日程"):name;
    }
    private string Detail(PlanEntry e)=>
        $"{NameOf(e)}\n{Source(e)}　{Interval(e)}\n时长　{Clock(e.Seconds)}"+
        (e.Notes.Length>0?"\n"+e.Notes:"")+
        (e.Running?"\n暂停或结束后可校准。":"\n点击查看详情或编辑。");

    public void RefreshView()
    {
        if(surface?.Dragging==true)return;
        var earlier=scroller;
        var retain=renderedScale==scale && renderedDate==Day && earlier is {ViewportHeight:>0};
        var previous=retain?earlier?.VerticalOffset:null;
        renderedDate=Day;renderedScale=scale;renderedToday=host.Now.Date;
        scroller=null;surface=null;headerTimes.Clear();liveLabels.Clear();
        body.Children.Clear();body.ColumnDefinitions.Clear();
        for(int i=0;i<3;i++)
        {
            bool active=i==(int)scale;
            views[i].Background=BrushOf(active?Navy:"#E5EBF1");
            views[i].Foreground=BrushOf(active?"#FFFFFF":Slate);
        }
        foreach(var (chip,visible,fill,ink,label) in new[]{(plans,showPlans,"#E3EBF5",Navy,"计划"),(actuals,showActuals,Mint,Teal,"专注")})
        {
            chip.Content=(visible?"✓  ":"○  ")+label;
            chip.Background=BrushOf(visible?fill:Paper);
            chip.Foreground=BrushOf(visible?ink:Slate);
            chip.BorderBrush=BrushOf(visible?fill:Line);
            chip.ToolTip=(visible?"隐藏":"显示")+label;
        }
        RefreshRail();
        range.Text=scale switch
        {
            Scale.Month=>$"{Day:yyyy 年 M 月}",
            Scale.Day=>$"{Day:yyyy 年 M 月 d 日}",
            _=>First.Year==First.AddDays(6).Year?$"{First:M 月 d 日} — {First.AddDays(6):M 月 d 日}":
                $"{First:yyyy.M.d} — {First.AddDays(6):yyyy.M.d}"
        };
        tip.Text=scale==Scale.Month?"点日期查看当天明细，点条目编辑":"框选新建  ·  拖动调整  ·  点击改色";
        if(scale==Scale.Month)BuildMonth();else BuildTimeGrid(previous);
        bringIntoView=null;
        UpdateTotals();
    }

    public void Tick()
    {
        if(surface?.Dragging==true)return;
        if(renderedToday!=host.Now.Date || Day!=renderedDate){RefreshView();return;}
        UpdateTotals();
        surface?.InvalidateVisual();
        foreach(var e in host.Data.Entries.Where(x=>x.Running))
            if(liveLabels.TryGetValue(e.Id,out var texts))
                foreach(var label in texts)label.Text=LiveTime(e);
    }
    private void UpdateTotals()
    {
        var current=host.Data.Entries.FirstOrDefault(e=>e.Running);
        live.Visibility=current==null || ActualWidth<970?Visibility.Collapsed:Visibility.Visible;
        if(current!=null)
        {
            liveName.Text="●  "+NameOf(current);
            liveClock.Text=LiveTime(current);
        }
        var total=DayTotal(Day);
        summary.Text=$"{(Day==host.Now.Date?"今日":Day.ToString("M/d",CultureInfo.InvariantCulture))}专注  {Clock(total)}";
        foreach(var (day,label) in headerTimes)
        {
            var span=DayTotal(day);
            label.Text=span>0?(scale==Scale.Month?"":"专注 ")+ShortSpan(span):"";
        }
    }
    private void BuildTimeGrid(double? existing)
    {
        body.ColumnDefinitions.Add(new ColumnDefinition());
        if(scale==Scale.Day)body.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(258)});
        var grid=new Grid{Margin=new Thickness(0,4,3,7)};
        grid.RowDefinitions.Add(new RowDefinition{Height=new GridLength(scale==Scale.Day?40:61)});
        grid.RowDefinitions.Add(new RowDefinition());
        var header=new Grid { Margin=new Thickness(0,0,11,0)};
        header.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(CalendarCanvas.Gutter)});
        var hour=ButtonOf("现在",JumpToNow,"回到当前日期和时刻");
        hour.Background=Brushes.Transparent;hour.BorderThickness=new Thickness(0);hour.FontSize=12;
        hour.Margin=new Thickness(4,0,4,0);hour.Padding=new Thickness(3,2,3,2);
        Add(header,hour);
        var first=First;
        for(int i=0;i<Columns;i++)
        {
            var day=first.AddDays(i);
            header.ColumnDefinitions.Add(new ColumnDefinition());
            var content=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            var line=new StackPanel { Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center };
            line.Children.Add(Text("周"+Weekdays[((int)day.DayOfWeek+6)%7],12,day==Day?Navy:Slate,day==Day));
            var number=Text(day.Day.ToString(),14,day==host.Now.Date?"#FFFFFF":day==Day?Brass:Navy,true);
            number.HorizontalAlignment=HorizontalAlignment.Center;
            line.Children.Add(new Border {Child=number,Width=27,Height=27,CornerRadius=new CornerRadius(14),
                Background=day==host.Now.Date?BrushOf(Navy):day==Day?BrushOf(Honey):Brushes.Transparent,
                Margin=new Thickness(5,0,0,0)});
            content.Children.Add(line);
            if(scale==Scale.Week)
            {
                var label=Text("",11,Teal);label.HorizontalAlignment=HorizontalAlignment.Center;label.MinHeight=16;
                content.Children.Add(label);headerTimes[day]=label;
            }
            var dayButton=ButtonOf("",()=>OpenDay(day),$"打开 {day:M 月 d 日} 明细");
            dayButton.Content=content; dayButton.Padding=new Thickness(0); dayButton.BorderThickness=new Thickness(0);
            dayButton.Background=day==Day?BrushOf("#E9F1F7"):Brushes.Transparent;
            dayButton.Margin=new Thickness(1,1,1,2);
            Add(header,dayButton,0,i+1);
        }
        Add(grid,header);
        var canvas=new CalendarCanvas(this,first,Columns);
        surface=canvas;
        var holder=new ScrollViewer {HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility=ScrollBarVisibility.Visible,CanContentScroll=false,Content=canvas};
        scroller=holder;
        Add(grid,holder,1);
        Add(body,Frame(grid));
        if(scale==Scale.Day)Add(body,BuildAgenda(),0,1);
        var target=bringIntoView;
        var records=OnDay(Day).ToArray();
        if(target==null && existing==null)
        {
            var priority=records.FirstOrDefault(e=>e.Running);
            if(priority!=null)target=host.Now;
            else if(records.Length>0)
            {
                var firstEvent=Day==host.Now.Date?records.OrderBy(e=>Math.Abs((e.Start-host.Now).TotalSeconds)).First():records[0];
                target=firstEvent.Start<Day?Day:firstEvent.Start;
            }
            else target=Day==host.Now.Date?host.Now:Day.AddHours(8);
        }
        var offset=target!=null?Math.Max(0,target.Value.TimeOfDay.TotalHours*CalendarCanvas.Hour-92):existing??0;
        holder.ScrollToVerticalOffset(offset);
        holder.Loaded+=(_,_)=>holder.ScrollToVerticalOffset(offset);
    }
    private void JumpToNow()
    {
        if(Day!=host.Now.Date) {bringIntoView=host.Now;host.SelectDay(host.Now.Date);return;}
        scroller?.ScrollToVerticalOffset(Math.Max(0,host.Now.TimeOfDay.TotalHours*CalendarCanvas.Hour-92));
    }
    private Border BuildAgenda()
    {
        var grid=new DockPanel {Margin=new Thickness(14,14,14,12)};
        var items=OnDay(Day).OrderByDescending(item=>item.Running).ToArray();
        var caption=Text("日程明细",15,Navy,true);caption.Margin=new Thickness(2,1,0,10);
        Dock(grid,caption,System.Windows.Controls.Dock.Top);
        var list=new StackPanel();
        if(items.Length==0)
        {
            var empty=Text(host.Data.Entries.Any(e=>e.Start<Day.AddDays(1) && e.End>Day)?
                "日程已被筛选隐藏，点击下方图例可恢复。":"「图纸还是空的。先给今天标个刻度吧。」",13,Slate);
            empty.TextWrapping=TextWrapping.Wrap;
            empty.Margin=new Thickness(2,14,0,15);list.Children.Add(empty);
            list.Children.Add(ButtonOf("新建日程",NewEntry));
        }
        foreach(var item in items)
        {
            var row=new StackPanel();
            var top=new DockPanel();
            var category=Text(Source(item),12,Tint(host.EntryColor(item),.7,true),true);
            Dock(top,category,System.Windows.Controls.Dock.Left);
            var duration=Text(item.Running?LiveTime(item):Clock(item.Seconds),12,Slate);
            duration.TextAlignment=TextAlignment.Right;top.Children.Add(duration);
            if(item.Running) (liveLabels[item.Id]=[]).Add(duration);
            row.Children.Add(top);
            var title=Text(NameOf(item),14,Ink,true);
            title.TextWrapping=TextWrapping.Wrap;title.MaxHeight=48;title.Margin=new Thickness(0,7,0,4);row.Children.Add(title);
            var interval=Text(item.Running?$"{item.Start:M/d HH:mm:ss} 至今":Interval(item),12,Slate);
            interval.TextWrapping=TextWrapping.Wrap;
            row.Children.Add(interval);
            if(!item.Focus && item.TaskId is {} id && host.TaskById(id) is {Done:false} task && !host.InProgress)
            {
                var start=ButtonOf("开始专注",()=>host.StartTask(task));
                start.MinHeight=26;start.Padding=new Thickness(7,2,7,2);start.HorizontalAlignment=HorizontalAlignment.Right;
                start.Margin=new Thickness(0,8,0,0);start.FontSize=12;
                start.Click+=(_,e)=>e.Handled=true;row.Children.Add(start);
            }
            var card=ButtonOf("",null,Detail(item));
            card.Click+=(_,ev)=>{if(ReferenceEquals(ev.OriginalSource,card))QuickEdit(item,card,new Point(card.ActualWidth,0));};
            card.Padding=new Thickness(10,10,10,10);card.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            card.Content=row;card.Margin=new Thickness(0,0,3,8);
            card.Background=BrushOf(Tint(host.EntryColor(item),.09));
            card.BorderBrush=BrushOf(Tint(host.EntryColor(item),.26));
            list.Children.Add(card);
        }
        grid.Children.Add(new ScrollViewer {Content=list,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        var result=Frame(grid);result.Margin=new Thickness(10,0,0,0);return result;
    }
    private static string LiveTime(PlanEntry e)=>Clock(Math.Max(0,e.Seconds));
    private void BuildMonth()
    {
        var layout=new DockPanel { Margin=new Thickness(9,7,9,9) };
        var heads=new UniformGrid {Rows=1,Columns=7,Height=27, Margin=new Thickness(0,0,11,1)};
        foreach(var day in Weekdays)
        {
            var lab=Text("周"+day,12,Slate);lab.TextAlignment=TextAlignment.Center;heads.Children.Add(lab);
        }
        Dock(layout,heads,System.Windows.Controls.Dock.Top);
        int days=(int)(new DateTime(Day.Year,Day.Month,1).AddMonths(1)-First).TotalDays;
        int weeks=(days+6)/7;
        var month=new UniformGrid {Rows=weeks,Columns=7,MinHeight=weeks*86};
        for(int n=0;n<weeks*7;n++)
        {
            var date=First.AddDays(n);
            var entries=OnDay(date).OrderByDescending(item=>item.Running).ToList();
            var stack=new StackPanel {Margin=new Thickness(4,3,4,3)};
            var open=ButtonOf("",()=>OpenDay(date),$"查看 {date:M 月 d 日} 详情");
            open.Padding=new Thickness(4,1,4,1);open.MinHeight=22;open.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            open.BorderThickness=new Thickness(0);open.Background=Brushes.Transparent;
            var line=new DockPanel();
            var num=Text(date.Day.ToString(),13,date==host.Now.Date?Brass:date.Month==Day.Month?Navy:"#989FA7",true);
            Dock(line,num,System.Windows.Controls.Dock.Left);
            var total=Text("",11,Teal); total.TextAlignment=TextAlignment.Right;headerTimes[date]=total;
            line.Children.Add(total);
            open.Content=line;stack.Children.Add(open);
            int count=entries.Count>2?1:entries.Count;
            for(int k=0;k<count;k++)
            {
                var item=entries[k];
                var card=ButtonOf("",null,Detail(item));
                card.Click+=(_,ev)=>{if(ReferenceEquals(ev.OriginalSource,card))QuickEdit(item,card,new Point(card.ActualWidth,0));};
                var title=Text((item.Running?"● ":item.Focus?"✓ ":"")+NameOf(item),12,Tint(host.EntryColor(item),.71,true));
                card.Content=title;card.Background=BrushOf(Tint(host.EntryColor(item),item.Focus?.19:.11));card.MinHeight=21;
                card.Padding=new Thickness(5,1,5,1);card.Margin=new Thickness(0,3,0,0);
                card.HorizontalContentAlignment=HorizontalAlignment.Stretch;
                card.BorderThickness=new Thickness(0);
                stack.Children.Add(card);
            }
            if(entries.Count>2)
            {
                var more=ButtonOf($"另 {entries.Count-1} 项",()=>OpenDay(date));
                more.Padding=new Thickness(1);more.BorderThickness=new Thickness(0);
                more.FontSize=12;more.Background=Brushes.Transparent;more.MinHeight=22;
                stack.Children.Add(more);
            }
            var cell=Frame(stack,8);cell.Margin=new Thickness(2);
            cell.Background=BrushOf(date==Day?"#FEF8E9":date.Month==Day.Month?Paper:"#F3F3F0");
            if(date==Day || date==host.Now.Date)cell.BorderBrush=BrushOf(date==Day?"#B28444":"#7591A6");
            cell.Cursor=Cursors.Hand;
            cell.MouseLeftButtonUp+=(_,e)=>{if(e.Handled)return;e.Handled=true;OpenDay(date);};
            month.Children.Add(cell);
        }
        layout.Children.Add(new ScrollViewer {Content=month,VerticalScrollBarVisibility=ScrollBarVisibility.Visible,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
        body.Children.Add(Frame(layout));
    }
}
