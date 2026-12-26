using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Atelier;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var app=new Application {ShutdownMode=ShutdownMode.OnExplicitShutdown};
        DateTime clock=new(2026,12,24,21,0,0), today=clock.Date;
        var model=new PlannerHost(()=>clock);
        var page=new CalendarPage(model) {FontFamily=new FontFamily("Microsoft YaHei UI")};
        var root=new Border{Child=page,Padding=new Thickness(10),Background=Brushes.FloralWhite};
        root.Resources.MergedDictionaries.Add(new ResourceDictionary{Source=new Uri("pack://application:,,,/Theme.xaml")});
        var tasks=new[]{"整理访谈记录","填补实验数据","编写机械臂控制脚本","修订论文提纲","组会与讨论","检查实验设备"};
        foreach(var name in tasks)model.Data.Tasks.Add(new PlanTask {Title=name,Day=today,GroupId=model.Data.Groups[model.Data.Tasks.Count%3].Id});
        void Plan(int task,int days,int hour,int minute,int seconds,bool focus=false)
        {
            var start=today.AddDays(days).AddHours(hour).AddMinutes(minute);
            if(!model.PutEntry(new PlanEntry{TaskId=model.Data.Tasks[task].Id,Start=start,End=start.AddSeconds(seconds),Focus=focus},out var why))
                throw new InvalidOperationException(why);
        }
        Plan(0,-3,19,20,4200);Plan(3,-2,22,0,5800,true);Plan(4,-1,20,40,4200);Plan(1,-1,23,45,2400);
        Plan(2,0,20,30,5700);Plan(5,0,18,15,3210);Plan(0,0,19,0,1930,true);Plan(1,0,19,35,18,true);
        Plan(5,1,19,30,5400);Plan(4,2,20,50,3600);Plan(0,3,22,15,2040);
        model.Begin(model.Data.Tasks[2].Id,tasks[2]);
        model.Changed+=page.RefreshView;
        page.RefreshView();
        clock=clock.AddSeconds(2120);
        model.Sync(2120);page.Tick();
        if(model.TaskSeconds(model.Data.Tasks[2].Id,today)!=2120)throw new InvalidOperationException();
        var method=typeof(CalendarPage).GetMethod("ChangeView",BindingFlags.Instance|BindingFlags.NonPublic)!;
        void Render(string file,int mode,int w=1010,int h=620)
        {
            method.Invoke(page,[Enum.ToObject(method.GetParameters()[0].ParameterType,mode)]);
            page.Tick();
            root.Measure(new Size(w,h));root.Arrange(new Rect(0,0,w,h));root.UpdateLayout();
            Dispatcher.CurrentDispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle);
            root.UpdateLayout();
            var bmp=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
            bmp.Render(root);
            var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bmp));
            using var stream=File.Create(Path.Combine(AppContext.BaseDirectory,file+".png"));encoder.Save(stream);
            Console.WriteLine(file+" OK");
        }
        Render("week",1);CheckGesture(page,model,today);
        Render("day",0);Render("month",2);
        model.Finish(2120);
        Render("compact",1,728,458);Render("small",0,728,458);
        CheckEditor(app,page,model);
        app.Shutdown();
    }
    private static void CheckGesture(CalendarPage page,PlannerHost model,DateTime today)
    {
        const BindingFlags hidden=BindingFlags.NonPublic|BindingFlags.Instance;
        var canvas=(FrameworkElement)typeof(CalendarPage).GetField("surface",hidden)!.GetValue(page)!;
        var type=canvas.GetType();
        FieldInfo Field(string name)=>type.GetField(name,hidden)!;
        var slots=((System.Collections.IEnumerable)Field("slots").GetValue(canvas)!).Cast<object>().ToList();
        Rect Box(object slot)=>(Rect)slot.GetType().GetField("Box")!.GetValue(slot)!;
        PlanEntry Item(object slot)=>(PlanEntry)slot.GetType().GetProperty("Item")!.GetValue(slot)!;
        if(slots.Any(a=>slots.Any(b=>a!=b && Rect.Intersect(Box(a),Box(b)).Width>0 && Rect.Intersect(Box(a),Box(b)).Height>0)))
            throw new InvalidOperationException("overlap");
        double hour=(double)type.GetField("Hour")!.GetRawConstantValue()!;
        double gutter=(double)type.GetField("Gutter")!.GetRawConstantValue()!;
        double width=(canvas.ActualWidth-gutter)/7;
        void Preview(object? slot,Point from,Point to,DateTime expectedStart,DateTime expectedEnd,bool resize=false)
        {
            Field("anchor").SetValue(canvas,from);Field("resize").SetValue(canvas,resize);Field("dragged").SetValue(canvas,slot);
            type.GetMethod("Preview",hidden)!.Invoke(canvas,[to]);
            if(!expectedStart.Equals(Field("previewFrom").GetValue(canvas)) || !expectedEnd.Equals(Field("previewTo").GetValue(canvas)))
                throw new InvalidOperationException("drag preview");
        }
        var dayX=gutter+3.5*width;
        Preview(null,new Point(dayX,11*hour),new Point(dayX,10*hour),today.AddHours(10),today.AddHours(11));
        var block=slots.First(slot=>Item(slot).TaskId==model.Data.Tasks[0].Id && Item(slot).Focus);
        var entry=Item(block);
        Point middle=Box(block).TopLeft+new Vector(10,10);
        Preview(block,middle,middle+new Vector(width,hour/2),entry.Start.AddDays(1).AddMinutes(30),entry.End.AddDays(1).AddMinutes(30));
        Preview(block,middle,middle+new Vector(0,hour/4),entry.Start,entry.End.AddMinutes(15),true);
        Console.WriteLine("Slot layout, reverse selection, drag to next day and resize OK");
    }
    private static IEnumerable<T> Children<T>(DependencyObject parent) where T:DependencyObject
    {
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++)
        {
            var next=VisualTreeHelper.GetChild(parent,i);
            if(next is T match)yield return match;
            foreach(var child in Children<T>(next))yield return child;
        }
    }
    private static void CheckEditor(Application app,CalendarPage page,PlannerHost model)
    {
        var invisible=new Style(typeof(Window));
        invisible.Setters.Add(new Setter(Window.OpacityProperty,0d));
        invisible.Setters.Add(new Setter(Window.ShowActivatedProperty,false));
        app.Resources.Add(typeof(Window),invisible);
        void Exercise(Action show,Action<Window> verify)
        {
            Exception? failed=null;
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,()=>{
                var dialog=app.Windows.Cast<Window>().Single();
                try {verify(dialog);}
                catch(Exception error){failed=error;}
                finally {if(dialog.IsVisible)dialog.Close();}
            });
            show();
            if(failed!=null)throw failed;
        }
        void Click(Window dialog,string name)
        {
            var button=Children<Button>(dialog).Single(b=>Equals(b.Content,name));
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
        TextBox Input(Window dialog,string name)=>Children<TextBox>(dialog).Single(x=>AutomationProperties.GetName(x)==name);
        var count=model.Data.Entries.Count;
        var task=model.Data.Tasks[5];
        Exercise(()=>page.NewEntry(task),dialog=>{
            var visual=(FrameworkElement)dialog.Content;
            var width=(int)Math.Ceiling(visual.ActualWidth+visual.Margin.Left+visual.Margin.Right);
            var height=(int)Math.Ceiling(visual.ActualHeight+visual.Margin.Top+visual.Margin.Bottom);
            var bitmap=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
            var backdrop=new DrawingVisual();
            using(var dc=backdrop.RenderOpen())dc.DrawRectangle(dialog.Background,null,new Rect(0,0,width,height));
            bitmap.Render(backdrop);bitmap.Render(visual);
            var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using var stream=File.Create(Path.Combine(AppContext.BaseDirectory,"editor.png"));encoder.Save(stream);
            Input(dialog,"开始时间").Text="23:58:49";
            Input(dialog,"专注或计划时长").Text="00:35:20";
            if(Input(dialog,"结束时间").Text!="00:34:09")throw new InvalidOperationException("duration");
            Click(dialog,"保存");
        });
        var saved=model.Data.Entries.Last();
        if(model.Data.Entries.Count!=count+1 || saved.Seconds!=2120 || saved.TaskId!=task.Id || saved.End.Date==saved.Start.Date)
            throw new InvalidOperationException("overnight save");
        Exercise(()=>page.EditEntry(saved),dialog=>{
            Input(dialog,"标题").Text="不保存";
            Click(dialog,"取消");
        });
        if(saved.Title!=task.Title)throw new InvalidOperationException("editor leaked");
        var actual=model.Data.Entries.Last(e=>e.Focus);
        Exercise(()=>page.EditEntry(actual),dialog=>{
            Input(dialog,"专注或计划时长").Text="00:05:40";
            Click(dialog,"保存");
        });
        if(model.TaskSeconds(actual.TaskId!.Value,actual.Start)!=340)throw new InvalidOperationException("adjustment");
        PlanTask? started=null;
        model.StartRequested+=t=>started=t;
        Exercise(()=>page.EditEntry(saved),dialog=>Click(dialog,"保存并专注"));
        if(started!=task)throw new InvalidOperationException("wrong task");
        Console.WriteLine("Editor overnight save, cancellation, calibration OK");
    }
}
