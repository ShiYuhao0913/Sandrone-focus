using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Atelier;

/// <summary>当天视图与全部待办共享排序，计时期间只更新用时标签。</summary>
internal sealed partial class BoardPage : UserControl
{
    readonly PlannerHost host;
    readonly TextBox search = new();
    readonly ComboBox order = new();
    readonly ScrollViewer viewport = new() {CanContentScroll=false};
    readonly StackPanel groups = new();
    readonly Canvas dragSurface = new() {IsHitTestVisible=false,ClipToBounds=true};
    readonly TextBlock progress = Txt("",14,Navy,true), timeTotal = Txt("",13,Navy), estimate = Txt("",13,Sub);
    readonly ProgressBar completion = new() {Height=5,Maximum=1,Foreground=Ink("#3D826F"),
        BorderThickness=new Thickness(0),Background=Ink("#E4E7E3"),VerticalAlignment=VerticalAlignment.Center};
    readonly List<Button> filters=[],modes=[];
    readonly HashSet<Guid> opened=[];
    readonly Dictionary<Guid,TextBlock> clocks=[];
    readonly Dictionary<Guid,double> offsets=[];
    readonly Dictionary<Guid,string> drafts=[];
    readonly List<Lane> lanes=[];
    readonly Border guide=new(){Background=Ink("#FFFDF8"),CornerRadius=new CornerRadius(10),Padding=new Thickness(14,10,14,10)};
    readonly TextBlock tip=Txt("",12,Sub);
    Guid? adding;
    DateTime lastDay;
    int scope;
    bool list,ready,ignoreChanges;
    static readonly Brush Navy=Ink("#234665"), Dark=Ink("#29303B"), Brass=Ink("#97672D"),
        Sub=Ink("#5C6774"),Muted=Ink("#747D87"), Green=Ink("#28755F");
    static readonly string[] Palette=PlannerHost.Palette;

    static SolidColorBrush Ink(string s,byte alpha=255)
    {
        if(s.Length!=7 || s[0]!='#' || !int.TryParse(s.AsSpan(1),System.Globalization.NumberStyles.HexNumber,null,out int n))
            n=0x446A8E;
        var b=new SolidColorBrush(Color.FromArgb(alpha,(byte)(n>>16),(byte)(n>>8),(byte)n)); b.Freeze();return b;
    }
    static TextBlock Txt(string text,double size=13,Brush? color=null,bool bold=false)=>new(){
        Text=text,FontSize=size,Foreground=color??Dark,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
        TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center
    };
    static StackPanel Row()=>new(){Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
    static Grid GridOf(params double[] w)
    {
        var grid=new Grid();
        foreach(double width in w)grid.ColumnDefinitions.Add(new(){Width=width==0?GridLength.Auto:
            width<0?new GridLength(-width,GridUnitType.Star):new GridLength(width)});
        return grid;
    }
    static T Put<T>(Grid grid,T child,int col=0,int row=0) where T:UIElement
    {Grid.SetColumn(child,col);Grid.SetRow(child,row);grid.Children.Add(child);return child;}
    static Button Btn(string title,Action action,string? help=null,bool primary=false)
    {
        var b=new Button { Content=title,Padding=primary?new Thickness(16,6,16,6):new Thickness(9,4,9,4),
            MinHeight=primary?36:30,FontSize=13,FontWeight=primary?FontWeights.SemiBold:FontWeights.Normal,
            VerticalAlignment=VerticalAlignment.Center,BorderBrush=primary?Navy:Brushes.Transparent,
            Foreground=primary?Brushes.White:Navy,Background=primary?Navy:Brushes.Transparent,ToolTip=help };
        AutomationProperties.SetName(b,help??title);
        b.Click+=(_,e)=>{e.Handled=true;action();};
        return b;
    }
    static void Highlight(Button button,bool selected)
    {
        button.Background=selected?Navy:Brushes.Transparent;
        button.Foreground=selected?Brushes.White:Sub;
        button.FontWeight=selected?FontWeights.SemiBold:FontWeights.Normal;
    }
    static Border Segments(string[] titles,List<Button> buttons,Action<int> select)
    {
        var row=Row();
        foreach(var (title,index) in titles.Select((t,i)=>(t,i)))
        {
            var b=Btn(title,()=>select(index));buttons.Add(b);row.Children.Add(b);
        }
        return new Border {Child=row,VerticalAlignment=VerticalAlignment.Center,CornerRadius=new CornerRadius(11),
            Background=Ink("#EEEDE8"),Padding=new Thickness(2)};
    }

    public BoardPage(PlannerHost host)
    {
        this.host=host;
        HorizontalContentAlignment=HorizontalAlignment.Stretch;
        VerticalContentAlignment=VerticalAlignment.Stretch;
        var root=new Grid {ClipToBounds=true};
        foreach(var row in new[]{GridLength.Auto,GridLength.Auto,new GridLength(1,GridUnitType.Star),GridLength.Auto})
            root.RowDefinitions.Add(new RowDefinition{Height=row});
        var tools=Put(root,GridOf(0,-1,0,0,0));
        Put(tools,Segments(["当日","当日待办","全部待办"],filters,i=>{scope=i;ResetScroll();Rebuild();}));
        var find=Put(tools,new Grid {Margin=new Thickness(10,0,10,0),MaxWidth=376},1);
        search.Padding=new Thickness(30,4,26,4);
        search.MaxLength=160;search.MinHeight=34;search.FontSize=13;
        AutomationProperties.SetName(search,"搜索任务、分组、子任务或说明");
        find.Children.Add(search);
        var glass=new System.Windows.Shapes.Path {Data=Geometry.Parse("M 11.6,6.3 A5.3,5.3 0 1 1 1,6.3 A5.3,5.3 0 1 1 11.6,6.3 M10,10 L15,15"),
            Width=16,Height=16,StrokeThickness=1.5,Stroke=Sub,IsHitTestVisible=false,HorizontalAlignment=HorizontalAlignment.Left,
            VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(10,0,0,0)};
        find.Children.Add(glass);
        var ghost=Txt("搜索任务、说明或分组",12,Muted);
        ghost.Margin=new Thickness(32,0,12,0);ghost.IsHitTestVisible=false;
        find.Children.Add(ghost);
        var clear=Btn("×",()=>search.Clear(),"清空搜索");
        clear.HorizontalAlignment=HorizontalAlignment.Right;clear.Visibility=Visibility.Collapsed;
        find.Children.Add(clear);
        search.TextChanged+=(_,_)=>{
            ghost.Visibility=search.Text.Length==0?Visibility.Visible:Visibility.Collapsed;
            clear.Visibility=search.Text.Length==0?Visibility.Collapsed:Visibility.Visible;
            if(ready&&!ignoreChanges){ResetScroll();Rebuild();}
        };
        search.PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape){search.Clear();e.Handled=true;}};
        foreach(var option in new[]{"手动排序","优先级","预计时长"})order.Items.Add(option);
        order.SelectedIndex=0;order.FontSize=13;order.Width=102;
        AutomationProperties.SetName(order,"任务排序");
        order.SelectionChanged+=(_,_)=>{if(ready){ResetScroll();Rebuild();}};
        Put(tools,order,2);
        var switcher=Put(tools,Segments(["看板","列表"],modes,i=>{list=i==1;ResetScroll();Rebuild();}),3);
        switcher.Margin=new Thickness(10,0,6,0);
        var add=Put(tools,Btn("＋ 分组",()=>EditGroup(null),"新建分组"),4);
        add.Foreground=Brass;add.BorderBrush=Ink("#E0D6C6");add.Background=Ink("#FFFDF8");

        var overview=Put(root,GridOf(0,-1,0,0),0,1);
        overview.Margin=new Thickness(2,14,1,14);
        Put(overview,progress);
        Put(overview,completion,1).Margin=new Thickness(18,0,18,0);
        Put(overview,estimate,2).Margin=new Thickness(0,0,20,0);
        Put(overview,timeTotal,3);
        Put(root,viewport,0,2);
        viewport.Content=groups;
        viewport.SizeChanged+=(_,_)=>ResizeLanes();
        viewport.PreviewMouseWheel+=(_,e)=>{
            if(!list && (Keyboard.Modifiers & ModifierKeys.Shift)!=0)
            {viewport.ScrollToHorizontalOffset(viewport.HorizontalOffset-e.Delta*1.5);e.Handled=true;}
        };
        var foot=GridOf(0,-1,0);
        var ruby=new System.Windows.Shapes.Path{Fill=Brass,Data=Geometry.Parse("M0,5 L5,0 10,5 5,10Z"),Margin=new Thickness(0,0,9,0),
            VerticalAlignment=VerticalAlignment.Center};
        Put(foot,ruby);Put(foot,tip,1);
        var rewards=Put(foot,Row(),2);
        rewards.Margin=new Thickness(10,0,0,0);
        var wheel=new GeometryGroup{FillRule=FillRule.EvenOdd};
        var teeth=new StreamGeometry();
        using(var pen=teeth.Open())
        {
            for(int n=0;n<40;n++)
            {
                var angle=n*Math.PI/20;
                double r=n%5 is 1 or 2 or 3?9:7;
                var p=new Point(9+r*Math.Cos(angle),9+r*Math.Sin(angle));
                if(n==0)pen.BeginFigure(p,true,true);else pen.LineTo(p,true,false);
            }
        }
        wheel.Children.Add(teeth);wheel.Children.Add(new EllipseGeometry(new Point(9,9),3.5,3.5));
        rewards.Children.Add(new System.Windows.Shapes.Path{Fill=Brass,Data=wheel,Margin=new Thickness(0,0,7,0)});
        rewards.Children.Add(Txt("每完成一项  +5 齿轮",12,Brass,true));
        guide.Child=foot;guide.Margin=new Thickness(0,10,0,0);Put(root,guide,0,3);
        Put(root,dragSurface);Grid.SetRowSpan(dragSurface,4);
        Content=root;
        InstallDrag();
        ready=true;
        lastDay=host.Day.Date;
        RefreshView();
    }

    void ResetScroll()
    {
        viewport.ScrollToTop();viewport.ScrollToLeftEnd();
        offsets.Clear();lanes.Clear();adding=null;
    }
    void Reveal(PlanTask task)
    {
        adding=null;
        if(task.Done)scope=0;
        if(task.Day.Date!=host.Day.Date && scope!=2)host.SelectDay(task.Day.Date);
        if(search.Text.Length>0 && !Matching().Contains(task))
        {ignoreChanges=true;search.Clear();ignoreChanges=false;}
        BringIntoViewAfterLayout(task.GroupId,task.Id);
    }

    public void RefreshView()
    {
        if(!ready)return;
        if(lastDay!=host.Day.Date)
        {
            lastDay=host.Day.Date;scope=0;ResetScroll();
        }
        Rebuild();
    }

    IEnumerable<PlanTask> Matching()
    {
        string q=search.Text.Trim();
        bool Found(string s)=>s.Contains(q,StringComparison.CurrentCultureIgnoreCase);
        return host.Data.Tasks.Where(t=>
            (scope==2 || t.Day.Date==host.Day.Date) && (scope==0 || !t.Done) &&
            (q.Length==0 || Found(t.Title) || Found(t.Description) || Found(host.GroupById(t.GroupId)?.Name??"") ||
                t.Steps.Any(s=>Found(s.Title))));
    }
    List<PlanTask> shown=[];
    void Rebuild()
    {
        StopDrag();
        if(!list)foreach(var lane in lanes)
            if(lane.Scroll!=null)offsets[lane.Group.Id]=lane.Scroll.VerticalOffset;
        for(int i=0;i<filters.Count;i++)Highlight(filters[i],scope==i);
        Highlight(modes[0],!list);Highlight(modes[1],list);
        shown=Matching().ToList();
        int done=shown.Count(t=>t.Done);
        progress.Text=scope==0?$"已完成  {done} / {shown.Count}":$"待完成  {shown.Count} 项";
        completion.Value=shown.Count==0?0:(double)done/shown.Count;
        completion.Visibility=scope==0?Visibility.Visible:Visibility.Hidden;
        estimate.Text="预计 "+Duration(shown.Sum(t=>(long)t.Minutes)*60,false);
        tip.Text=order.SelectedIndex>0?"切回「手动排序」即可拖动任务。":
            shown.Count==0 ? (search.Text.Length>0?"未找到匹配任务。试试其他关键词。":"「先挑一件能做完的事。我替你看着怀表。」") :
            done==shown.Count?"「最后一枚齿轮也严丝合缝。今天的手艺，值得我记上一笔。」":
            "拖动任务可换组或排序，拖动组名可调整分组。点击任务写说明、拆分步骤。";
        groups.Children.Clear();lanes.Clear();clocks.Clear();
        groups.Orientation=list?Orientation.Vertical:Orientation.Horizontal;
        viewport.HorizontalScrollBarVisibility=list?ScrollBarVisibility.Disabled:ScrollBarVisibility.Auto;
        viewport.VerticalScrollBarVisibility=list?ScrollBarVisibility.Auto:ScrollBarVisibility.Disabled;
        foreach(var group in host.Data.Groups)
        {
            var tasks=shown.Where(t=>t.GroupId==group.Id);
            if(order.SelectedIndex==1)tasks=tasks.OrderByDescending(t=>t.Priority);
            if(order.SelectedIndex==2)tasks=tasks.OrderByDescending(t=>t.Minutes);
            if(!tasks.Any() && search.Text.Trim().Length>0 && adding!=group.Id)continue;
            var lane=MakeLane(group,tasks.ToList());
            lanes.Add(lane);groups.Children.Add(lane.Shell);
        }
        if(lanes.Count==0)
        {
            var empty=new StackPanel {Margin=new Thickness(30),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
            empty.Children.Add(Txt(search.Text.Trim().Length>0?"没有找到匹配的任务":"从第一个分组开始安排今天吧。",15,Navy,true));
            var a=Btn(search.Text.Trim().Length>0?"清空搜索":"新建分组",()=>{if(search.Text.Length>0)search.Clear();else EditGroup(null);});
            a.Margin=new Thickness(0,12,0,0);empty.Children.Add(a);groups.Children.Add(empty);
        }
        ResizeLanes();
        accumulated=0;
        var seconds=host.Data.Entries.Where(e=>e.Focus && e.TaskId.HasValue).GroupBy(e=>e.TaskId!.Value)
            .ToDictionary(g=>g.Key,g=>g.Sum(e=>scope==2?e.Seconds:e.On(host.Day)));
        foreach(var (id,clock) in clocks)
        {
            long value=seconds.GetValueOrDefault(id);
            if(id!=host.ActiveTaskId)accumulated+=value;
            clock.Text=value>0||host.ActiveTaskId==id?Duration(value,true):"未开始";
        }
        Tick();
    }
    static string Duration(long sec,bool precise)
    {
        sec=Math.Max(0,sec);
        if(precise)return $"{sec/3600:D2}:{sec/60%60:D2}:{sec%60:D2}";
        return sec<3600?$"{sec/60} 分":$"{sec/3600} 小时"+(sec%3600<60?"":$" {sec/60%60} 分");
    }
    long accumulated;
    public void Tick()
    {
        long total=accumulated;
        if(host.ActiveTaskId is {} id && clocks.TryGetValue(id,out var clock))
        {
            var seconds=host.TaskSeconds(id,scope==2?null:host.Day.Date);
            total+=seconds;
            string text=Duration(seconds,true);
            if(clock.Text!=text)clock.Text=text;
        }
        var label=(scope==2?"待办累计专注  ":scope==0 && search.Text.Length==0?"清单当日专注  ":"所选当日专注  ")+Duration(total,true);
        if(timeTotal.Text!=label)timeTotal.Text=label;
    }
    void ResizeLanes()
    {
        double w=viewport.ActualWidth;
        if(w<1||lanes.Count==0)return;
        int columns=Math.Max(1,Math.Min(lanes.Count,Math.Max(3,(int)((w+12)/272))));
        double width=Math.Max(220,Math.Floor((w-12*(columns-1))/columns));
        for(int i=0;i<lanes.Count;i++)
        {
            var shell=lanes[i].Shell;
            shell.Width=list?double.NaN:width;
            shell.Margin=list?new Thickness(0,0,0,10):new Thickness(0,0,i==lanes.Count-1?0:12,0);
        }
    }
    void BringIntoViewAfterLayout(Guid groupId,Guid? taskId=null)
    {
        Dispatcher.InvokeAsync(()=>{
            var lane=lanes.FirstOrDefault(x=>x.Group.Id==groupId);
            if(lane==null)return;
            var card=lane.Cards.FirstOrDefault(c=>c.Task.Id==taskId).Visual;
            if(card!=null)card.BringIntoView();
            else if(lane.Input!=null)
            {
                lane.Input.BringIntoView();lane.Input.Focus();lane.Input.CaretIndex=lane.Input.Text.Length;
            }
            else lane.Header.BringIntoView();
        },System.Windows.Threading.DispatcherPriority.Loaded);
    }
    public void NewTask()=>ShowTask(null,host.Data.Groups.FirstOrDefault());
    public void EditTask(PlanTask task)=>ShowTask(task,host.GroupById(task.GroupId));
}
