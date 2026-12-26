using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Atelier;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        Console.OutputEncoding=System.Text.Encoding.UTF8;
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        app.Resources.MergedDictionaries.Add(new ResourceDictionary{Source=new Uri("pack://application:,,,/Theme.xaml")});
        var now=new DateTime(2026,12,25,12,35,32);
        var host=new PlannerHost(()=>now);
        var calendar=new CalendarPage(host);
        int checks=0,closed=0;
        void Check(bool pass,string name)
        {
            if(!pass)throw new InvalidOperationException(name);
            checks++;
        }
        static void Click(Button b)=>b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,b));
        CalendarPage.QuickPanel Open(PlanEntry e)=>calendar.BuildQuickEditor(e,()=>closed++);
        var task=new PlanTask{GroupId=host.Data.Groups[1].Id,Title="设计提线机械臂",Day=now.Date};
        var other=new PlanTask{GroupId=host.Data.Groups[2].Id,Title="精密齿轮建模",Day=now.Date};
        host.Data.Tasks.Add(task);host.Data.Tasks.Add(other);
        var plan=new PlanEntry{Start=now.Date.AddHours(9),End=now.Date.AddHours(9.5)};
        var panel=Open(plan);
        Render(panel,"空白日程");
        Check(panel.Colors.Length==9 && panel.SaveButton.IsEnabled,"手选与自动配色");
        Click(panel.SaveButton);Check(panel.Error.Visibility==Visibility.Visible && host.Data.Entries.Count==0 && closed==0,"空标题拒绝保存");
        panel.TaskBox.SelectedIndex=1;
        Check(panel.TitleBox.Text==task.Title && panel.Draft.TaskId==task.Id && host.EntryColor(panel.Draft)==host.TaskColor(task.Id),"关联后自动填写标题与颜色");
        panel.TitleBox.Text="机械臂 · 传动结构设计";panel.TaskBox.SelectedIndex=2;
        Check(panel.Draft.Title=="机械臂 · 传动结构设计" && host.EntryColor(panel.Draft)==host.TaskColor(other.Id),"切换任务保留自定标题");
        Click(panel.Colors[3]);panel.TaskBox.SelectedIndex=1;
        Check(panel.Draft.Color==PlannerHost.Palette[2] && host.EntryColor(panel.Draft)==PlannerHost.Palette[2],"手选色优先");
        panel.FromBox.Text="23:45";panel.ToBox.Text="00:20:20";
        Check(panel.Draft.End.Date==now.Date.AddDays(1) && panel.Draft.Seconds==2120,"跨天精确到秒");
        Render(panel,"跨天日程");Click(panel.SaveButton);
        var saved=host.Data.Entries.Single();
        Check(closed==1 && saved.Title!=plan.Title && saved.Color==PlannerHost.Palette[2] && saved.Seconds==2120 && saved.TaskId==task.Id,"保存跨天计划");
        panel=Open(saved);Click(panel.Colors[0]);panel.TitleBox.Text="不保存";
        Click(panel.CancelButton);Check(closed==2 && saved.Color!=null && saved.Title!="不保存","取消不修改存档");
        panel=Open(saved);Click(panel.Colors[0]);Render(panel,"关联清单");
        var launched=false;
        host.StartRequested+=selected=>launched=selected==task;
        Click(panel.BeginButton);
        Check(launched && closed==3 && host.Data.Entries.Single().Color==null,"保存专注并恢复自动色");
        var focus=new PlanEntry{Start=plan.Start,End=plan.End,Focus=true,Automatic=true,RunSeconds=1800,Title="调整作业"};
        Check(host.PutEntry(focus,out _),"创建自动专注");
        panel=Open(focus);panel.ToBox.Text="25:10";Click(panel.SaveButton);
        Check(panel.Error.Visibility==Visibility.Visible && closed==3,"错误时间不会保存");
        panel.ToBox.Text="15:15";Click(panel.SaveButton);
        Check(panel.Error.Visibility==Visibility.Visible && closed==3,"排除未来专注");
        panel.ToBox.Text="09:35:20";Click(panel.Colors[5]);Click(panel.SaveButton);
        var done=host.Data.Entries.Single(x=>x.Focus);
        Check(closed==4 && done.Seconds==2120 && done.Automatic && done.RunSeconds==1800 && done.Color==PlannerHost.Palette[4],"修改实际专注不改自动运量");
        var next=new PlanEntry{Start=now.Date.AddHours(9.5),End=now.Date.AddHours(10),Focus=true,Title="冲突的记录"};
        panel=Open(next);Click(panel.SaveButton);Render(panel,"冲突提示");
        Check(panel.Error.Visibility==Visibility.Visible && host.Data.Entries.Count==2 && closed==4,"拒绝重复计时");
        panel=Open(done);Click(panel.RemoveButton);Render(panel,"确认删除");
        Check(host.Data.Entries.Count==2 && closed==4,"删除需要二次确认");
        Console.WriteLine($"通过浮窗交互 {checks} 项");
        var date=new DatePicker{SelectedDate=now.Date,FirstDayOfWeek=DayOfWeek.Monday};
        date.Style=(Style)app.FindResource(typeof(DatePicker));
        Render(date,"日期框");
        var datePanel=(Popup)date.Template.FindName("PART_Popup",date)!;
        var month=(Calendar)datePanel.Child;
        month.Language=System.Windows.Markup.XmlLanguage.GetLanguage("zh-CN");
        Render(month,"日期弹层");
        IEnumerable<T> Children<T>(DependencyObject root) where T:DependencyObject
        {
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)
            {
                var child=VisualTreeHelper.GetChild(root,i);
                if(child is T typed)yield return typed;
                foreach(var nested in Children<T>(child))yield return nested;
            }
        }
        var arrows=Children<Button>(month).ToArray();
        var pageButton=arrows.First(x=>x.Name=="PART_NextButton");
        int page=month.DisplayDate.Month;
        Click(pageButton);
        if(month.DisplayDate.Month==page)throw new InvalidOperationException("日期翻页失败");
        Click(arrows.First(x=>x.Name=="PART_HeaderButton"));
        Render(month,"月份弹层");
        if(month.DisplayMode!=CalendarMode.Year)throw new InvalidOperationException("月份选择异常");
        Console.WriteLine("日期选择、月份切换与翻页通过");
        if(args.Contains("--popup"))CheckPopup(app,calendar,plan);
        app.Shutdown();
    }

    // 测试窗口透明且不激活。只触发测试控件的事件，不注入桌面键鼠输入。
    private static void CheckPopup(Application app,CalendarPage page,PlanEntry entry)
    {
        static void Drain()=>Dispatcher.CurrentDispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle);
        var theme=app.Resources.MergedDictionaries[0];
        app.Resources.MergedDictionaries.Clear();
        var shell=new Window{ShowActivated=false,ShowInTaskbar=false,Opacity=0,Content=page,Height=570,Width=895,
            WindowStartupLocation=WindowStartupLocation.CenterScreen};
        shell.Resources.MergedDictionaries.Add(theme);
        shell.Show();
        try
        {
            Drain();
            page.QuickEdit(entry,page,new Point(page.ActualWidth-15,page.ActualHeight-12));
            const System.Reflection.BindingFlags hidden=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
            var popup=(Popup)typeof(CalendarPage).GetField("quick",hidden)!.GetValue(page)!;
            var panel=(CalendarPage.QuickPanel)popup.Child;
            panel.Opacity=0;Drain();
            if(FocusManager.GetFocusedElement(panel)!=panel.TitleBox)throw new InvalidOperationException("标题未选中");
            if(!popup.IsOpen || panel.TaskBox.Style!=theme[typeof(ComboBox)] || panel.TitleBox.Style!=theme[typeof(TextBox)])
                throw new InvalidOperationException($"主题应用失败，浮窗 {popup.IsOpen}，任务框 {panel.TaskBox.Style==theme[typeof(ComboBox)]}，标题框 {panel.TitleBox.Style==theme[typeof(TextBox)]}");
            var origin=page.PointFromScreen(panel.PointToScreen(new Point(0,0)));
            if(origin.X< -1 || origin.Y< -1 || origin.X+panel.ActualWidth>page.ActualWidth+1 || origin.Y+panel.ActualHeight>page.ActualHeight+1)
                throw new InvalidOperationException($"浮窗越界 {origin} {panel.RenderSize} / {page.RenderSize}");
            var inner=(Popup)panel.TaskBox.Template.FindName("PART_Popup",panel.TaskBox)!;
            inner.Child.Opacity=0;
            panel.TaskBox.IsDropDownOpen=true;Drain();
            if(!popup.IsOpen || !panel.TaskBox.IsDropDownOpen)throw new InvalidOperationException("任务选择展开失败");
            panel.TaskBox.SelectedIndex=1;panel.TaskBox.IsDropDownOpen=false;Drain();
            if(!popup.IsOpen || page.QuickDraft?.TaskId==null)throw new InvalidOperationException("选择任务导致浮窗意外关闭");
            void KeyPress(Key key)
            {
                panel.TitleBox.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(panel),Environment.TickCount,key)
                    {RoutedEvent=Keyboard.PreviewKeyDownEvent});
                Drain();
            }
            KeyPress(Key.Escape);
            if(popup.IsOpen || page.QuickDraft!=null)throw new InvalidOperationException("未关闭编辑浮窗");
            void Reopen()
            {
                page.QuickEdit(entry,page,new Point(0,0));
                popup=(Popup)typeof(CalendarPage).GetField("quick",hidden)!.GetValue(page)!;
                panel=(CalendarPage.QuickPanel)popup.Child;
                panel.Opacity=0;Drain();
            }
            Reopen();
            page.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Left){RoutedEvent=Mouse.PreviewMouseDownEvent});
            Drain();
            if(popup.IsOpen || page.QuickDraft!=null)throw new InvalidOperationException("单击外部未关闭浮窗");
            Reopen();
            panel.TitleBox.Text="快捷键保存";
            KeyPress(Key.Enter);
            if(popup.IsOpen || page.QuickDraft!=null)throw new InvalidOperationException("按回车未保存");
             Console.WriteLine("通过浮窗主题、标题焦点、边界、下拉选择、外部点击与键盘交互测试");
        }
        finally {shell.Close();}
    }

    private static void Render(FrameworkElement panel,string name)
    {
        var size=new Size(368,560);
        panel.Measure(size);panel.Arrange(new Rect(panel.DesiredSize));panel.UpdateLayout();
        int w=(int)Math.Ceiling(panel.ActualWidth),h=(int)Math.Ceiling(panel.ActualHeight);
        var bitmap=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        var backdrop=new DrawingVisual();
        using(var dc=backdrop.RenderOpen())dc.DrawRectangle(Brushes.AliceBlue,null,new Rect(0,0,w,h));
        bitmap.Render(backdrop);bitmap.Render(panel);
        var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream=File.Create(Path.Combine(AppContext.BaseDirectory,name+".png"));encoder.Save(stream);
    }
}
