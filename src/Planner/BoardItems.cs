using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Atelier;

internal sealed partial class BoardPage
{
    sealed class Lane(PlanGroup group)
    {
        public readonly PlanGroup Group=group;
        public readonly Border Shell=new();
        public readonly Grid Header=GridOf(0,-1,0,0,0);
        public readonly StackPanel Stack=new();
        public readonly List<(PlanTask Task,Border Visual)> Cards=[];
        public ScrollViewer? Scroll;
        public TextBox? Input;
    }

    Lane MakeLane(PlanGroup group,List<PlanTask> tasks)
    {
        var lane=new Lane(group);
        var shell=lane.Shell;
        shell.Background=Ink(group.Color,15);shell.BorderThickness=new Thickness(1);
        shell.BorderBrush=Ink(group.Color,38);shell.CornerRadius=new CornerRadius(14);shell.Padding=new Thickness(9,8,9,8);
        var main=new Grid();shell.Child=main;
        main.RowDefinitions.Add(new(){Height=GridLength.Auto});
        main.RowDefinitions.Add(new(){Height=list?GridLength.Auto:new GridLength(1,GridUnitType.Star)});
        var header=Put(main,lane.Header);
        header.Background=Brushes.Transparent;header.Margin=new Thickness(4,0,0,7);
        header.ToolTip=group.Name+"  ·  拖动组名调整顺序";
        header.Cursor=Cursors.SizeAll;
        Put(header,new Ellipse{Width=9,Height=9,Fill=Ink(group.Color),Margin=new Thickness(1,0,8,0)});
        Put(header,Txt(group.Name,15,Dark,true),1);
        var count=Put(header,new Border{Background=Ink(group.Color,24),Padding=new Thickness(7,2,7,2),
            CornerRadius=new CornerRadius(8),VerticalAlignment=VerticalAlignment.Center,Child=Txt(tasks.Count.ToString(),12,Navy,true)},2);
        count.Margin=new Thickness(4,0,3,0);
        var plus=Put(header,Btn("＋",()=>ShowTask(null,group),"在「"+group.Name+"」新建任务"),3);
        plus.Padding=new Thickness(5,2,5,2);plus.FontSize=16;
        var menu=Put(header,Btn("···",()=>EditGroup(group),"重命名、改颜色或删除分组"),4);
        menu.Padding=new Thickness(6,2,6,2);menu.FontSize=15;menu.FontWeight=FontWeights.Bold;
        WireDrag(header,lane,null);
        var stack=lane.Stack;
        if(list)Put(main,stack,0,1);
        else
        {
            if(tasks.Count==0 && adding!=group.Id)
                Put(main,Blueprint(group.Color,host.Data.Groups.IndexOf(group)),0,1);
            var sc=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,
                CanContentScroll=false,Content=stack};
            lane.Scroll=Put(main,sc,0,1);
            if(offsets.TryGetValue(group.Id,out double offset))sc.ScrollToVerticalOffset(offset);
        }
        foreach(var task in tasks)
        {
            var card=MakeCard(lane,task);
            stack.Children.Add(card);lane.Cards.Add((task,card));
        }
        if(adding==group.Id)QuickEntry(lane);
        else
        {
            bool empty=tasks.Count==0 && !list;
            var quick=Btn(empty?"＋  添加第一项任务":"＋  快速添加",()=>{
                adding=group.Id;Rebuild();BringIntoViewAfterLayout(group.Id);
            },"快速添加任务，按回车继续录入");
            quick.Foreground=Ink(group.Color);
            quick.MinHeight=empty?52:30;
            quick.Background=empty?Ink("#FFFFFF",166):Brushes.Transparent;
            quick.BorderBrush=empty?Ink(group.Color,48):Brushes.Transparent;
            quick.HorizontalAlignment=empty?HorizontalAlignment.Stretch:HorizontalAlignment.Left;
            stack.Children.Add(quick);
        }
        return lane;
    }

    static Viewbox Blueprint(string color,int index)
    {
        var panel=new Canvas{Width=152,Height=152};
        void Line(Geometry shape,double weight,byte opacity)
        {
            panel.Children.Add(new System.Windows.Shapes.Path{Data=shape,Stroke=Ink(color,opacity),
                StrokeThickness=weight,StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round});
        }
        var center=new Point(76,76);
        Line(new EllipseGeometry(center,63,63),1,56);
        Line(new EllipseGeometry(center,50,50),1,56);
        Line(Geometry.Parse("M1,76 H33 M119,76 H151 M76,1 V33 M76,119 V151"),1,64);
        var marks=new GeometryGroup();
        for(int i=0;i<60;i++)
        {
            double angle=i*Math.PI/30;
            var r=new Vector(Math.Cos(angle),Math.Sin(angle));
            marks.Children.Add(new LineGeometry(center+r*(i%5==0?52:57),center+r*60));
        }
        Line(marks,1,75);
        string glyph=(index%3) switch
        {
            0=>"M76,98 Q64,90 49,93 V56 Q64,53 76,61 Q88,53 103,56 V93 Q88,90 76,98 V61 M56,66 Q63,65 69,69 M56,75 Q63,74 69,78 M83,69 Q90,65 96,66 M83,78 Q90,74 96,75",
            1=>"M76,46 V53 M76,53 A6,6 0 1 1 75.9,53 M72,64 L55,99 L66,90 L76,69 L86,90 L97,99 L80,64 M49,72 Q76,102 103,72 M76,79 V95",
            _=>"M76,54 A24,24 0 1 1 75.9,54 M76,54 V46 M69,46 H83 M93,61 L99,55 M76,63 V78 L87,85 M76,75 A3,3 0 1 1 75.9,75"
        };
        Line(Geometry.Parse(glyph),2.1,94);
        return new Viewbox{Child=panel,MaxHeight=155,MaxWidth=155,IsHitTestVisible=false,
            Margin=new Thickness(20,74,20,22),VerticalAlignment=VerticalAlignment.Center};
    }

    void QuickEntry(Lane lane)
    {
        var group=lane.Group;
        var surface=new Border{CornerRadius=new CornerRadius(9),Background=Brushes.White,Padding=new Thickness(8),
            BorderBrush=Ink(group.Color,130),BorderThickness=new Thickness(1)};
        lane.Stack.Children.Add(surface);
        var area=new StackPanel();surface.Child=area;
        var input=new TextBox{Text=drafts.GetValueOrDefault(group.Id,""),MaxLength=100,FontSize=13,MinHeight=34};
        AutomationProperties.SetName(input,"快速输入任务名");
        lane.Input=input;
        input.TextChanged+=(_,_)=>{drafts[group.Id]=input.Text;};
        area.Children.Add(input);
        var hint=Txt("回车保存并继续，Esc 收起",11,Muted);
        hint.Margin=new Thickness(2,6,0,6);
        area.Children.Add(hint);
        void SaveFast()
        {
            string title=input.Text.Trim();
            if(title.Length==0){input.Focus();host.Notify("写下任务名再添加。");return;}
            var task=new PlanTask {Title=title,GroupId=group.Id,Day=host.Day.Date,Minutes=25};
            host.Data.Tasks.Add(task);
            drafts.Remove(group.Id);
            ignoreChanges=true;search.Clear();ignoreChanges=false;
            host.Save("已添加任务。");
            BringIntoViewAfterLayout(group.Id);
        }
        void Close(){adding=null;Rebuild();}
        input.PreviewKeyDown+=(_,e)=>{
            if(e.Key==Key.Enter && !e.IsRepeat){e.Handled=true;SaveFast();}
            else if(e.Key==Key.Escape){e.Handled=true;Close();}
        };
        var actions=GridOf(0,-1,0);
        var details=Put(actions,Btn("详细",()=>ShowTask(null,group,input.Text.Trim()),"补充任务详情"));
        details.Padding=new Thickness(5,3,5,3);
        var dismiss=Put(actions,Btn("收起",Close),1);
        dismiss.HorizontalAlignment=HorizontalAlignment.Right;
        dismiss.Padding=new Thickness(5,3,5,3);
        var confirm=Put(actions,Btn("添加",SaveFast,"快速保存任务",true),2);
        confirm.Padding=new Thickness(11,4,11,4);confirm.MinHeight=30;confirm.Margin=new Thickness(4,0,0,0);
        area.Children.Add(actions);
    }

    static Button StatusButton(bool done,Action action,string title)
    {
        var b=Btn("",action,(done?"重新打开「":"完成「")+title+"」");
        b.Padding=new Thickness(2);
        b.Width=b.Height=24;b.MinHeight=24;b.VerticalAlignment=VerticalAlignment.Top;
        var dot=new Grid{Width=17,Height=17};
        dot.Children.Add(new Ellipse{Stroke=done?Green:Ink("#9FABB4"),StrokeThickness=1.35,Fill=done?Green:Brushes.White});
        if(done)dot.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse("M4,8.5 L7,11.5 L13,5.5"),Stroke=Brushes.White,
            StrokeThickness=1.8,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round});
        b.Content=dot;return b;
    }
    void Toggle(PlanTask task)
    {
        if(host.ActiveTaskId==task.Id)
        {host.Notify("这项任务正在专注中。请先结束本轮，再标记完成。");return;}
        if(!task.Done && task.Steps.Any(x=>!x.Done))
        {
            var decision=MessageBox.Show(Window.GetWindow(this),"还有子任务未完成。要一起勾选并完成整项任务吗？",
                "完成任务",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No);
            if(decision!=MessageBoxResult.Yes)return;
            foreach(var s in task.Steps)s.Done=true;
        }
        task.Done=!task.Done;
        host.Save(task.Done?"任务完成。":"已恢复为待办。");
    }
    void Remove(PlanTask task)
    {
        if(host.ActiveTaskId==task.Id){host.Notify("计时中的任务不能删除。请先结束本轮。");return;}
        if(MessageBox.Show(Window.GetWindow(this),$"确定删除「{task.Title}」和它的子任务吗？已记录的专注时段会保留。",
               "删除任务",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
        host.Data.Tasks.Remove(task);opened.Remove(task.Id);host.Save("已删除任务，保留已有专注时段。");
    }
    void More(PlanTask task,Button sender)
    {
        var menu=new ContextMenu{MinWidth=155};
        MenuItem Item(string name,Action action)
        {
            var mi=new MenuItem{Header=name,Padding=new Thickness(7,5,7,5)};
            mi.Click+=(_,_)=>action();menu.Items.Add(mi);return mi;
        }
        Item("编辑任务",()=>EditTask(task));
        Item("安排日程",()=>host.PlanFor(task));
        if(task.Day.Date!=host.Now.Date)Item("移到今天",()=>ChangeDate(task,host.Now.Date));
        Item("移到明天",()=>ChangeDate(task,host.Now.Date.AddDays(1)));
        if(host.Data.Groups.Count>1)
        {
            var move=new MenuItem{Header="移到分组",Padding=new Thickness(7,5,7,5)};
            foreach(var g in host.Data.Groups.Where(g=>g.Id!=task.GroupId))
            {
                var mi=new MenuItem{Header=g.Name};
                mi.Click+=(_,_)=>MoveTask(task,g,null);
                move.Items.Add(mi);
            }
            menu.Items.Add(move);
        }
        menu.Items.Add(new Separator());
        Item("删除任务",()=>Remove(task)).IsEnabled=host.ActiveTaskId!=task.Id;
        menu.PlacementTarget=sender;
        menu.Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom;
        menu.IsOpen=true;
    }
    void ChangeDate(PlanTask task,DateTime day)
    {
        task.Day=day.Date;
        host.Save($"任务已移至 {day:M 月 d 日}。");
    }

    Border MakeCard(Lane lane,PlanTask task)
    {
        var active=host.ActiveTaskId==task.Id;
        var color=lane.Group.Color;
        var tile=new Border{Margin=new Thickness(0,0,0,8),Padding=new Thickness(10,9,10,8),
            BorderThickness=new Thickness(1),BorderBrush=active?Ink(color):Ink("#E5E3DC"),CornerRadius=new CornerRadius(10),
            Background=active?Ink("#FFF9EA"):task.Done?Ink("#FAFAF8"):Brushes.White,
            Cursor=Cursors.Hand,Focusable=true};
        AutomationProperties.SetName(tile,"任务 "+task.Title+"，按回车编辑");
        tile.KeyDown+=(_,e)=>{
            if(e.OriginalSource==tile && e.Key==Key.Enter){e.Handled=true;EditTask(task);}
        };
        tile.MouseEnter+=(_,_)=>tile.BorderBrush=Ink(color,190);
        tile.MouseLeave+=(_,_)=>tile.BorderBrush=active?Ink(color):Ink("#E5E3DC");
        var grid=GridOf(0,-1,0);
        grid.RowDefinitions.Add(new(){Height=GridLength.Auto});
        grid.RowDefinitions.Add(new(){Height=GridLength.Auto});
        tile.Child=grid;
        var done=Put(grid,StatusButton(task.Done,()=>Toggle(task),task.Title));
        done.Margin=new Thickness(-2,0,5,0);
        var contents=Put(grid,new StackPanel(),1);
        var heading=GridOf(0,-1);
        var title=Put(heading,Txt(task.Title,14,task.Done?Muted:Dark,true),1);
        title.Margin=new Thickness(0,2,3,0);
        title.LineHeight=21;title.TextWrapping=TextWrapping.Wrap;title.MaxHeight=list?22:44;
        title.ToolTip=task.Title;
        if(task.Done)title.TextDecorations=TextDecorations.Strikethrough;
        if(task.Priority>0 && !task.Done)
        {
            var flag=Put(heading,Txt(task.Priority==2?"紧急":"重要",11,task.Priority==2?Ink("#BC5032"):Brass,true));
            flag.Margin=new Thickness(0,4,6,0);flag.VerticalAlignment=VerticalAlignment.Top;
        }
        contents.Children.Add(heading);
        var details=GridOf(-1,0);
        if(!string.IsNullOrWhiteSpace(task.Description))
        {
            var desc=Txt(task.Description.ReplaceLineEndings(" "),12,Sub);
            desc.Margin=new Thickness(0,4,4,2);
            desc.ToolTip=task.Description.Length>240?task.Description[..240]+"…":task.Description;
            Put(details,desc);
        }
        if(list)contents.Children.Add(details);
        else
        {
            grid.RowDefinitions.Add(new(){Height=GridLength.Auto});
            Put(grid,details,1,1);Grid.SetColumnSpan(details,2);
        }
        var controls=Put(grid,Row(),2);controls.VerticalAlignment=VerticalAlignment.Top;
        Button? more=null;
        more=Btn("···",()=>More(task,more!),"更多操作，安排日程或移动任务");
        more.MinHeight=24;more.Height=24;more.Width=26;more.FontSize=15;
        more.Padding=new Thickness(1);more.FontWeight=FontWeights.Bold;more.Foreground=Muted;
        var tools=GridOf(-1,0);
        var meta=Put(tools,Row());
        var actions=Put(tools,Row(),1);
        if(!list){Put(grid,tools,0,2);Grid.SetColumnSpan(tools,3);tools.Margin=new Thickness(0,6,0,0);}
        else {controls.Children.Add(tools);tools.Margin=new Thickness(7,0,5,0);}
        var elapsed=Txt("",12,active?Brass:Sub);
        elapsed.FontFamily=new FontFamily("Consolas, Microsoft YaHei UI");
        elapsed.ToolTip=scope==2?"任务累计专注时间":"当日已专注时间";
        clocks[task.Id]=elapsed;
        var estimateText=Txt(task.Minutes+" 分",12,Sub);
        estimateText.ToolTip="预计用时";
        var cols=new StackPanel{Orientation=list?Orientation.Horizontal:Orientation.Vertical,VerticalAlignment=VerticalAlignment.Center};
        if(scope==2)
        {
            var date=Txt(task.Day.Date==host.Now.Date?"今天":task.Day.ToString("M 月 d 日"),12,
                task.Day.Date<host.Now.Date?Ink("#AA4F37"):Sub);
            date.Margin=new Thickness(0,0,8,0);date.ToolTip=task.Day.ToLongDateString();
            cols.Children.Add(date);
        }
        var timing=Row();
        var icon=new System.Windows.Shapes.Path{Data=Geometry.Parse("M6.5,1 A5.5,5.5 0 1 1 6.49,1 M6.5,3 V6.5 L9.3,8.2"),
            Width=13,Height=13,Stroke=active?Brass:Muted,StrokeThickness=1.25,VerticalAlignment=VerticalAlignment.Center,
            Margin=new Thickness(0,0,4,0)};
        timing.Children.Add(icon);timing.Children.Add(estimateText);
        timing.Children.Add(Txt(" · ",12,Muted));timing.Children.Add(elapsed);
        cols.Children.Add(timing);
        meta.Children.Add(cols);
        if(task.Steps.Count>0)
        {
            bool expand=opened.Contains(task.Id);
            string count=$"{task.Steps.Count(s=>s.Done)}/{task.Steps.Count}";
            var steps=Btn((expand?"▴ ":"▾ ")+count,()=>{
                if(!opened.Add(task.Id))opened.Remove(task.Id);
                Rebuild();
            },expand?"收起子任务":"展开子任务");
            steps.FontSize=12;steps.MinHeight=24;steps.Padding=new Thickness(4,2,4,2);
            steps.Foreground=task.Steps.All(s=>s.Done)?Green:Sub;
            if(!list)
            {
                steps.Content=(expand?"▴ ":"▾ ")+"子任务 "+count;
                steps.Margin=new Thickness(-4,2,0,0);
                steps.HorizontalAlignment=HorizontalAlignment.Left;
                Put(details,steps,details.Children.Count==0?0:1);
            }
            else actions.Children.Add(steps);
            if(expand)
            {
                var children=new StackPanel{Margin=new Thickness(0,6,0,0)};
                foreach(var s in task.Steps)
                {
                    var line=GridOf(0,-1);
                    var action=StatusButton(s.Done,()=>{
                        s.Done=!s.Done;if(!s.Done)task.Done=false;host.Save();
                    },s.Title);
                    Put(line,action);
                    var label=Put(line,Txt(s.Title,12,s.Done?Muted:Sub),1);
                    label.Margin=new Thickness(3,0,0,0);label.TextWrapping=TextWrapping.Wrap;label.ToolTip=s.Title;
                    if(s.Done)label.TextDecorations=TextDecorations.Strikethrough;
                    children.Children.Add(line);
                }
                grid.RowDefinitions.Add(new(){Height=GridLength.Auto});
                Put(grid,children,0,grid.RowDefinitions.Count-1);Grid.SetColumnSpan(children,3);
            }
        }
        if(!task.Done)
        {
            var focus=Btn(active?"计时中":"▶ 专注",()=>host.StartTask(task),active?"本轮专注任务":"开始专注 "+task.Title);
            focus.Foreground=active?Brass:Navy;focus.Background=active?Ink("#F4E9C7"):Ink("#EDF3F6");
            focus.FontWeight=FontWeights.SemiBold;focus.FontSize=12;focus.Padding=new Thickness(8,4,8,4);
            focus.MinHeight=26;focus.Margin=new Thickness(5,0,0,0);
            focus.IsEnabled=!host.InProgress;actions.Children.Add(focus);
        }
        controls.Children.Add(more);
        WireDrag(tile,lane,task);
        return tile;
    }
}
