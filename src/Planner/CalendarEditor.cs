using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace Atelier;

internal sealed partial class CalendarPage
{
    public void NewEntry()=>CreateEntry(null,false);
    public void NewEntry(PlanTask task)=>CreateEntry(task,false);
    public void EditEntry(PlanEntry entry)
    {
        if(entry.Running) {host.Notify("正在专注。请暂停或结束计时后再校准。");return;}
        OpenEditor(entry,false);
    }
    private void ShowEntryKind(bool focus)
    {
        if(focus)showActuals=true;else showPlans=true;
    }
    private void CreateEntry(PlanTask? task,bool focus,DateTime? from=null, DateTime? to=null)
    {
        DateTime now=host.Now, day=task?.Day.Date??Day;
        var length=TimeSpan.FromMinutes(task?.Minutes??(focus?25:30));
        if(focus && day>now.Date)day=now.Date;
        DateTime start=from??(day!=now.Date?day.AddHours(9):focus?now-length:
            day.AddMinutes(Math.Ceiling(now.TimeOfDay.TotalMinutes/15)*15));
        OpenEditor(new PlanEntry { TaskId=task?.Id,Title=task?.Title??"",Start=start,End=to??start+length,Focus=focus },true);
    }
    private void OpenEditor(PlanEntry entry,bool create)
    {
        if(Window.GetWindow(this)==null){Edit(entry.Copy(),create);return;}
        // 从清单跳转过来时，先等日程页完成测量，再定位浮窗。
        Dispatcher.InvokeAsync(()=>
        {
            if(IsVisible)QuickEdit(entry,this,new Point(ActualWidth,0));
        },System.Windows.Threading.DispatcherPriority.Loaded);
    }
    private void FinishEdit(PlanEntry entry,PlanTask? startTask)
    {
        hidden.Remove(GroupOf(entry));
        ShowEntryKind(entry.Focus);
        if(entry.Start.Date!=Day)host.SelectDay(entry.Start.Date);
        bringIntoView=entry.Start;
        host.Save(entry.Focus?"专注用时与统计已同步。":"日程已保存。");
        if(startTask!=null)host.StartTask(startTask);
    }
    private ComboBox PickTask(PlanEntry entry,out Func<PlanTask?> selectedTask)
    {
        var choices=host.Data.Tasks.OrderBy(t=>t.Day.Date!=entry.Start.Date).ThenBy(t=>t.Done).ThenByDescending(t=>t.Day).ToList();
        var tasks=new ComboBox
        {
            ItemsSource=new[]{"关联清单任务（可选）"}.Concat(choices.Select(t=>
                $"{(t.Done?"已完成 · ":"")}{t.Title}   ·   {host.GroupById(t.GroupId)?.Name}   {t.Day:M/d}")).ToList(),
            SelectedIndex=choices.FindIndex(t=>t.Id==entry.TaskId)+1,
            ToolTip="关联任务后，自动配色会跟随清单分组"
        };
        selectedTask=()=>tasks.SelectedIndex>0?choices[tasks.SelectedIndex-1]:null;
        AutomationProperties.SetName(tasks,"关联任务");
        return tasks;
    }

    // 按整秒保留时长，允许跨日计划的小时数超过 24。
    private static bool TryClock(string value,bool duration,out TimeSpan span)
    {
        span=TimeSpan.Zero;
        var tokens=value.Trim().Replace('：',':').Split(':');
        if(tokens.Length is <2 or >3 || tokens.Any(t=>t.Length==0 || t.Any(c=>!char.IsAsciiDigit(c))))return false;
        if(!int.TryParse(tokens[0],out int hours)||hours>(duration?87660000:23) ||
           !int.TryParse(tokens[1],out int minutes)||minutes>59)return false;
        int seconds=0;
        if(tokens.Length==3 && (!int.TryParse(tokens[2],out seconds)||seconds>59))return false;
        span=new TimeSpan(hours,minutes,seconds);
        return !duration || span>TimeSpan.Zero;
    }
    private static bool TryStamp(DatePicker date,TextBox time,out DateTime result)
    {
        result=default;
        if(date.SelectedDate is not {} day || !TryClock(time.Text,false,out var clock))return false;
        result=day.Date+clock;return true;
    }
    private static TextBox Input(string name,string value,int max=150)
    {
        var box=new TextBox {Text=value,FontSize=14,MaxLength=max,MinHeight=35};
        AutomationProperties.SetName(box,name);
        return box;
    }
    private static DatePicker PickDate(string name,DateTime initial)
    {
        var picker=new DatePicker {SelectedDate=initial.Date,FirstDayOfWeek=DayOfWeek.Monday,
            DisplayDateStart=new DateTime(2,1,1),DisplayDateEnd=new DateTime(9998,12,31),
            Language=System.Windows.Markup.XmlLanguage.GetLanguage("zh-CN"),
            FontSize=14,Height=36,VerticalContentAlignment=VerticalAlignment.Center};
        AutomationProperties.SetName(picker,name);
        return picker;
    }

    private void Edit(PlanEntry entry,bool create)
    {
        string heading=create?(entry.Focus?"补记专注":"新建日程"):entry.Focus?"校准专注":"编辑日程";
        var dialog=new Window {Title=heading+" · 工坊自习室",Owner=Window.GetWindow(this),
            Width=490,SizeToContent=SizeToContent.Height,MaxHeight=Math.Max(360,SystemParameters.WorkArea.Height-32),
            ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,WindowStartupLocation=WindowStartupLocation.CenterOwner,
            Background=BrushOf("#FCFCFB"),Foreground=BrushOf(Ink),FontFamily=new FontFamily("Segoe UI Variable Text, Microsoft YaHei UI"),FontSize=14,
            UseLayoutRounding=true};
        dialog.Resources.MergedDictionaries.Add(new ResourceDictionary{
            Source=new Uri("/"+typeof(CalendarPage).Assembly.GetName().Name+";component/Theme.xaml",UriKind.Relative)});
        var root=new DockPanel {Margin=new Thickness(23,20,23,18)};
        dialog.Content=root;
        var form=new StackPanel { Margin=new Thickness(0,0,2,2)};
        var toolbar=new DockPanel();
        var kind=new ComboBox {Width=134,ItemsSource=new[]{"计划日程","实际专注"},SelectedIndex=entry.Focus?1:0};
        AutomationProperties.SetName(kind,"日程类型");
        Dock(toolbar,kind,System.Windows.Controls.Dock.Right);
        var caption=Text(heading,20,Navy,true);
        toolbar.Children.Add(caption);
        form.Children.Add(toolbar);
        var hint=Text("",12,Slate);hint.Margin=new Thickness(0,5,0,2);hint.TextWrapping=TextWrapping.Wrap;
        form.Children.Add(hint);
        void Field(string label,UIElement child)
        {
            var text=Text(label,13,Navy,true);text.Margin=new Thickness(0,11,0,5);form.Children.Add(text);
            form.Children.Add(child);
        }
        var tasks=PickTask(entry,out var Linked);
        var title=Input("标题",entry.Title);
        Field("标题",title);
        Field("关联任务",tasks);
        var palette=new EntryPalette(host,entry){HorizontalAlignment=HorizontalAlignment.Left,Width=320};
        Field("日程颜色",palette);
        var dates=new Grid();
        dates.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(61)});
        dates.ColumnDefinitions.Add(new ColumnDefinition());
        dates.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(145)});
        DatePicker startDate=PickDate("开始日期",entry.Start),endDate=PickDate("结束日期",entry.End);
        TextBox start=Input("开始时间",entry.Start.ToString("HH:mm:ss"),8),
            end=Input("结束时间",entry.End.ToString("HH:mm:ss"),8),duration=Input("专注或计划时长",Clock(entry.Seconds),14);
        void AddTime(int index,string label,TextBox box,FrameworkElement date)
        {
            dates.RowDefinitions.Add(new RowDefinition {Height=new GridLength(42)});
            Add(dates,Text(label,14,Slate),index);
            Add(dates,date,index,1);
            box.VerticalAlignment=VerticalAlignment.Center;box.Margin=new Thickness(9,0,0,0);
            box.FontFamily=new FontFamily("Segoe UI Semibold, Microsoft YaHei UI");box.FontSize=15;box.TextAlignment=TextAlignment.Center;
            Add(dates,box,index,2);
        }
        AddTime(0,"开始",start,startDate);
        AddTime(1,"结束",end,endDate);
        var preset=new Grid();
        var help=Text("调整时长会同步结束时间",12,Slate);preset.Children.Add(help);
        var estimate=ButtonOf("",()=>{if(Linked() is {} task)duration.Text=Clock(Math.Clamp(task.Minutes,1,240)*60);});
        estimate.Foreground=BrushOf(Brass);estimate.Background=BrushOf(Honey);estimate.BorderBrush=BrushOf("#EEDDBA");
        estimate.VerticalAlignment=VerticalAlignment.Center;estimate.FontSize=12;
        preset.Children.Add(estimate);
        AddTime(2,"时长",duration,preset);
        Field("日期与时间",dates);
        var notes=Input("备注",entry.Notes,4000);notes.TextWrapping=TextWrapping.Wrap;notes.AcceptsReturn=true;
        notes.Height=62;notes.VerticalContentAlignment=VerticalAlignment.Top;notes.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
        Field("备注",notes);

        var buttons=new DockPanel {Margin=new Thickness(0,5,0,0),LastChildFill=false};
        var error=Text("",12,"#A64034");error.TextWrapping=TextWrapping.Wrap;error.MinHeight=21;
        Dock(root,buttons,System.Windows.Controls.Dock.Bottom);
        Dock(root,error,System.Windows.Controls.Dock.Bottom);
        root.Children.Add(new ScrollViewer {Content=form,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        var ok=ButtonOf("保存",null);ok.Background=BrushOf(Navy);ok.BorderBrush=BrushOf(Navy);
        ok.Foreground=Brushes.White;ok.IsDefault=true;ok.MinWidth=84;ok.MinHeight=37;
        Dock(buttons,ok,System.Windows.Controls.Dock.Right);
        var launch=ButtonOf("保存并专注",null,"保存计划，并立即开始关联任务的专注计时");
        launch.Margin=new Thickness(0,0,8,0);launch.MinHeight=37;
        launch.Background=BrushOf(Mint);launch.Foreground=BrushOf(Teal);launch.BorderBrush=BrushOf("#BCDCD1");
        Dock(buttons,launch,System.Windows.Controls.Dock.Right);
        var cancel=ButtonOf("取消",null);cancel.Margin=new Thickness(0,0,8,0);cancel.IsCancel=true;
        Dock(buttons,cancel,System.Windows.Controls.Dock.Right);
        bool deleted=false,updating=false;
        var invalidDates=new HashSet<DatePicker>();
        foreach(var date in new[]{startDate,endDate})
        {
            date.DateValidationError+=(_,args)=>{args.ThrowException=false;invalidDates.Add(date);error.Text="日期无效，请核对开始与结束日期。";};
            date.SelectedDateChanged+=(_,_)=>invalidDates.Remove(date);
        }
        PlanTask? startTask=null;

        void RefreshKind()
        {
            bool focus=kind.SelectedIndex==1;
            entry.TaskId=Linked()?.Id;entry.Focus=focus;palette.Refresh();
            caption.Text=focus?(create?"补记专注":"校准专注"):create?"新建日程":"编辑日程";
            hint.Text=focus?(entry.Automatic?"自动记录 · ":"")+"实际专注会计入统计和齿轮，时间不可重叠。":
                "计划仅安排时间，开始专注后会另记实际用时。";
            launch.Visibility=!focus && Linked() is {Done:false} && !host.InProgress?Visibility.Visible:Visibility.Collapsed;
            help.Visibility=Linked()==null?Visibility.Visible:Visibility.Collapsed;
            estimate.Visibility=Linked()!=null?Visibility.Visible:Visibility.Collapsed;
            if(Linked() is {} task)
            {
                estimate.Content=$"套用预计时长  ·  {task.Minutes} 分钟";
                AutomationProperties.SetName(estimate,estimate.Content.ToString()!);
            }
        }
        void UpdateDuration()
        {
            if(updating)return;
            updating=true;
            duration.Text=TryStamp(startDate,start,out var from) && TryStamp(endDate,end,out var to) && to>from
                ?Clock((long)(to-from).TotalSeconds):"";
            updating=false;
        }
        void UpdateEnd()
        {
            if(updating || !TryStamp(startDate,start,out var from) || !TryClock(duration.Text,true,out var length))return;
            if(length>=new DateTime(9999,1,1)-from)return;
            updating=true;
            var to=from+length;endDate.SelectedDate=to.Date;end.Text=to.ToString("HH:mm:ss");
            updating=false;
        }
        startDate.SelectedDateChanged+=(_,_)=>UpdateDuration();endDate.SelectedDateChanged+=(_,_)=>UpdateDuration();
        start.TextChanged+=(_,_)=>UpdateDuration();end.TextChanged+=(_,_)=>UpdateDuration();
        duration.TextChanged+=(_,_)=>UpdateEnd();
        kind.SelectionChanged+=(_,_)=>RefreshKind();
        string? priorTitle=Linked()?.Title;
        tasks.SelectionChanged+=(_,_)=>
        {
            if(Linked() is {} selected && (string.IsNullOrWhiteSpace(title.Text)||title.Text==priorTitle))
                title.Text=selected.Title;
            priorTitle=Linked()?.Title;RefreshKind();
        };
        RefreshKind();
        void Save(bool begin)
        {
            var linked=Linked();
            if(begin && (linked==null || linked.Done || host.InProgress))
            {
                RefreshKind();error.Text="请先结束当前计时，或选择一项未完成的任务。";return;
            }
            if(invalidDates.Count>0)
            {
                invalidDates.Clear();error.Text="已还原无效日期，请核对后再次保存。";return;
            }
            if(!TryStamp(startDate,start,out var from)||!TryStamp(endDate,end,out var to))
            {error.Text="请填写日期和时间，时间格式如 21:35:20。";return;}
            if(to<=from){error.Text="结束时间应晚于开始时间，跨夜请调整结束日期。";return;}
            if(!TryClock(duration.Text,true,out var length) || to-from!=length)
            {error.Text="请按时:分:秒填写有效时长。";return;}
            entry.Title=string.IsNullOrWhiteSpace(title.Text)?linked?.Title??"":title.Text.Trim();
            if(entry.Title.Length==0){error.Text="请填写标题或选择关联任务。";title.Focus();return;}
            entry.TaskId=linked?.Id;entry.Notes=notes.Text.Trim();
            entry.Start=from;entry.End=to;entry.Focus=kind.SelectedIndex==1;
            if(!entry.Focus)entry.Automatic=false;
            if(!host.PutEntry(entry,out var reason)){error.Text=reason;return;}
            if(begin)startTask=linked;
            dialog.DialogResult=true;
        }
        ok.Click+=(_,_)=>Save(false);launch.Click+=(_,_)=>Save(true);
        if(!create)
        {
            var remove=ButtonOf("删除",null);
            remove.Foreground=BrushOf("#A64034");remove.Background=Brushes.Transparent;remove.BorderThickness=new Thickness(0);
            remove.Click+=(_,_)=>
            {
                if(MessageBox.Show(dialog,$"删除「{NameOf(entry)}」？"+(entry.Focus?"这段时间将从专注统计和齿轮中扣除。":""),
                    "删除记录",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
                host.DeleteEntry(entry.Id);deleted=true;dialog.DialogResult=true;
            };
            Dock(buttons,remove,System.Windows.Controls.Dock.Left);
        }
        dialog.Loaded+=(_,_)=>{title.Focus();title.SelectAll();};
        if(dialog.ShowDialog()!=true)return;
        if(deleted){host.Save("已删除记录。");return;}
        FinishEdit(entry,startTask);
    }
}
