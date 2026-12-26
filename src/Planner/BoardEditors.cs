using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Atelier;

internal sealed partial class BoardPage
{
    // 编辑器只改草稿，按 Esc 或关闭窗口时丢弃草稿。
    sealed class Editor : Window
    {
        public readonly StackPanel Body=new(){Margin=new Thickness(0,0,6,0)};
        public readonly StackPanel Extras=Row();
        public readonly Button Accept;
        readonly TextBlock warning=Txt("",12,Ink("#AA4F37"));

        public Editor(BoardPage board,string title,string caption,string confirm,int width,int height)
        {
            Owner=GetWindow(board);WindowStartupLocation=WindowStartupLocation.CenterOwner;
            Title=title+" · 工坊自习室";ShowInTaskbar=false;Width=width;Height=height;
            MaxHeight=Math.Max(350,SystemParameters.WorkArea.Height-22);MinHeight=Math.Min(360,MaxHeight);
            MinWidth=440;FontFamily=new FontFamily("Microsoft YaHei UI");FontSize=14;
            Background=Ink("#FBFAF7");Foreground=Dark;UseLayoutRounding=true;
            Language=System.Windows.Markup.XmlLanguage.GetLanguage("zh-CN");
            Resources.MergedDictionaries.Add(new ResourceDictionary{
                Source=new Uri("/"+typeof(BoardPage).Assembly.GetName().Name+";component/Theme.xaml",UriKind.Relative)});
            var root=new Grid{Margin=new Thickness(23,18,19,16),Background=Background};Content=root;
            foreach(var h in new[]{GridLength.Auto,new GridLength(1,GridUnitType.Star),GridLength.Auto,GridLength.Auto})
                root.RowDefinitions.Add(new(){Height=h});
            var heading=Put(root,GridOf(0,-1));
            Put(heading,Txt(title,20,Navy,true));
            var info=Put(heading,Txt(caption,12,Brass),1);
            info.HorizontalAlignment=HorizontalAlignment.Right;info.Margin=new Thickness(15,0,8,0);
            heading.Margin=new Thickness(0,0,0,10);
            Put(root,new ScrollViewer{Content=Body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled},0,1);
            warning.Visibility=Visibility.Collapsed;warning.TextWrapping=TextWrapping.Wrap;
            warning.Margin=new Thickness(0,9,0,0);
            Put(root,warning,0,2);
            var actions=Put(root,GridOf(-1,0,0),0,3);actions.Margin=new Thickness(0,13,7,0);
            Put(actions,Extras);
            var cancel=Put(actions,Btn("取消",Close),1);cancel.IsCancel=true;cancel.Margin=new Thickness(0,0,10,0);
            Accept=Put(actions,new Button{Content=confirm,IsDefault=true,Style=(Style)FindResource("Primary")},2);
            Accept.Padding=new Thickness(19,7,19,7);Accept.MinHeight=38;
        }
        public void Error(string message,Control control)
        {
            warning.Text=message;warning.Visibility=Visibility.Visible;
            control.BringIntoView();control.Focus();
        }
    }
    static StackPanel Field(string title,FrameworkElement control)
    {
        var field=new StackPanel{Margin=new Thickness(0,8,0,4)};
        field.Children.Add(Txt(title,13,Navy,true));
        AutomationProperties.SetName(control,title);
        control.Margin=new Thickness(0,6,0,0);
        field.Children.Add(control);return field;
    }
    static ComboBox GroupPicker(List<PlanGroup> groups,PlanGroup? selected=null)
    {
        return new(){ItemsSource=groups.Select(g=>g.Name).ToArray(),SelectedIndex=Math.Max(0,selected==null?0:groups.IndexOf(selected)),MinHeight=36};
    }

    void ShowTask(PlanTask? task,PlanGroup? group,string? initial=null)
    {
        if(host.Data.Groups.Count==0){EditGroup(null);if(host.Data.Groups.Count==0)return;}
        var edit=new Editor(this,task==null?"新建任务":"编辑任务",
            task==null?"「图纸上先标出第一步。」":"累计专注  "+Duration(host.TaskSeconds(task.Id),true),
            task==null?"创建任务":"保存修改",560,645);
        var body=edit.Body;
        var title=new TextBox{Text=task?.Title??initial??"",MaxLength=100,FontSize=15};
        body.Children.Add(Field("任务名称",title));
        edit.Loaded+=(_,_)=>{title.Focus();title.CaretIndex=title.Text.Length;};
        var top=GridOf(-1,14,-1);body.Children.Add(top);
        var choice=GroupPicker(host.Data.Groups,group);
        var date=new DatePicker{SelectedDate=task?.Day.Date??host.Day.Date,FirstDayOfWeek=DayOfWeek.Monday,
            MinHeight=36,VerticalContentAlignment=VerticalAlignment.Center,FontSize=14};
        bool invalidDate=false;
        date.DateValidationError+=(_,e)=>{e.ThrowException=false;invalidDate=true;};
        date.SelectedDateChanged+=(_,_)=>invalidDate=false;
        Put(top,Field("所属分组",choice));Put(top,Field("计划日期",date),2);
        var plan=GridOf(-1,14,-1);body.Children.Add(plan);
        var minutes=new TextBox{Text=(task?.Minutes??25).ToString(),MaxLength=3};
        var priority=new ComboBox{ItemsSource=new[]{"普通","重要","紧急"},SelectedIndex=task?.Priority??0,MinHeight=36};
        Put(plan,Field("预计专注  ·  1–240 分钟",minutes));
        Put(plan,Field("优先级",priority),2);
        var description=new TextBox{Text=task?.Description??"",MaxLength=4000,Height=75,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,
            VerticalContentAlignment=VerticalAlignment.Top,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        body.Children.Add(Field("任务说明",description));
        var label=GridOf(-1,0);label.Margin=new Thickness(0,9,0,4);
        var count=Put(label,Txt("子任务",13,Navy,true));
        body.Children.Add(label);
        var steps=new StackPanel();body.Children.Add(steps);
        var rows=new List<(CheckBox Done,TextBox Name)>();
        void Count()
        {
            int filled=rows.Count(x=>!string.IsNullOrWhiteSpace(x.Name.Text));
            count.Text=filled>0?$"子任务   {rows.Count(x=>x.Done.IsChecked==true && !string.IsNullOrWhiteSpace(x.Name.Text))} / {filled}":"子任务";
        }
        void Add(PlanStep? step=null,bool focus=true)
        {
            var row=GridOf(0,-1,0);row.Margin=new Thickness(0,0,0,6);
            var done=Put(row,new CheckBox{IsChecked=step?.Done??false,Margin=new Thickness(1,0,9,0),ToolTip="标为已完成"});
            var name=Put(row,new TextBox{Text=step?.Title??"",MaxLength=150,MinHeight=32,FontSize=13},1);
            AutomationProperties.SetName(done,"子任务完成状态");AutomationProperties.SetName(name,"子任务名称");
            rows.Add((done,name));steps.Children.Add(row);
            done.Click+=(_,_)=>Count();name.TextChanged+=(_,_)=>Count();
            var remove=Put(row,Btn("×",()=>{rows.Remove((done,name));steps.Children.Remove(row);Count();},"移除子任务"),2);
            remove.FontSize=16;remove.Foreground=Sub;
            name.PreviewKeyDown+=(_,e)=>{
                if(e.Key!=Key.Enter)return;
                e.Handled=true;
                if(!e.IsRepeat && !string.IsNullOrWhiteSpace(name.Text))Add();
            };
            if(focus)name.Loaded+=(_,_)=>{name.BringIntoView();name.Focus();};
            Count();
        }
        var add=Put(label,Btn("＋ 添加子任务",()=>Add()),1);add.Foreground=Brass;
        if(task!=null)foreach(var step in task.Steps)Add(step,false);
        if(rows.Count==0)Add(null,false);
        body.Children.Add(Txt("在子任务中按回车继续添加，空白行不会保存。",12,Muted));
        if(task!=null)
        {
            var schedule=Btn("安排日程",()=>{if(Save())host.PlanFor(task);},"保存修改并安排日程");
            edit.Extras.Children.Add(schedule);
        }

        bool Save()
        {
            string name=title.Text.Trim();
            if(name.Length==0){edit.Error("请填写任务名称。",title);return false;}
            if(choice.SelectedIndex<0 || choice.SelectedIndex>=host.Data.Groups.Count){edit.Error("请选择分组。",choice);return false;}
            var selected=host.Data.Groups[choice.SelectedIndex];
            if(invalidDate || date.SelectedDate==null || date.SelectedDate.Value.Year is <2 or >9998)
            {invalidDate=false;edit.Error("请重新确认计划日期。",date);return false;}
            if(!int.TryParse(minutes.Text.Trim(),out int mins) || mins is <1 or >240)
            {edit.Error("请输入 1 到 240 之间的整数分钟。",minutes);return false;}
            var record=task??new PlanTask();
            record.Title=name;record.Day=date.SelectedDate.Value.Date;record.GroupId=selected.Id;
            record.Description=description.Text.Trim();record.Minutes=mins;record.Priority=Math.Max(0,priority.SelectedIndex);
            record.Steps=rows.Where(x=>!string.IsNullOrWhiteSpace(x.Name.Text)).Select(x=>new PlanStep{
                Title=x.Name.Text.Trim(),Done=x.Done.IsChecked==true}).ToList();
            bool reopened=record.Done && record.Steps.Any(s=>!s.Done);
            if(reopened)record.Done=false;
            if(task==null)host.Data.Tasks.Add(record);
            if(initial!=null && group!=null)drafts.Remove(group.Id);
            edit.DialogResult=true;
            Reveal(record);
            host.Save(task==null?"任务已加入清单。":reopened?"还有子任务待完成，已恢复为待办。":"已保存任务。");
            return true;
        }
        edit.Accept.Click+=(_,_)=>Save();
        edit.ShowDialog();
    }

    void EditGroup(PlanGroup? group)
    {
        var others=host.Data.Groups.Where(g=>g!=group).ToList();
        var tasks=group==null?[]:host.Data.Tasks.Where(t=>t.GroupId==group.Id).ToList();
        var edit=new Editor(this,group==null?"新建分组":"编辑分组",group==null?"为同类任务分一张工作台":$"所有日期共 {tasks.Count} 项任务",
            group==null?"创建分组":"保存修改",488,group!=null&&tasks.Count>0&&others.Count>0?460:365);
        var name=new TextBox{Text=group?.Name??"",MaxLength=32};
        edit.Loaded+=(_,_)=>{name.Focus();name.SelectAll();};
        edit.Body.Children.Add(Field("分组名称",name));
        string color=group?.Color??Palette.FirstOrDefault(c=>others.All(g=>!c.Equals(g.Color,StringComparison.OrdinalIgnoreCase)))
            ??Palette[others.Count%Palette.Length];
        var swatches=Row();
        edit.Body.Children.Add(Field("分组颜色",swatches));
        var dots=new List<(Button Dot,string Color)>();
        void Choose(string c)
        {
            color=c;
            foreach(var entry in dots)entry.Dot.BorderBrush=entry.Color==c?Navy:Brushes.Transparent;
        }
        foreach(var c in Palette)
        {
            var b=Btn("",()=>Choose(c),"颜色 "+c);
            b.Content=new Ellipse{Height=20,Width=20,Fill=Ink(c)};
            b.Width=b.Height=34;b.Padding=new Thickness(3);b.Margin=new Thickness(0,0,8,0);
            b.BorderThickness=new Thickness(2);
            swatches.Children.Add(b);dots.Add((b,c));
        }
        Choose(color);
        if(group!=null && others.Count>0)
        {
            var target=GroupPicker(others);
            if(tasks.Count>0)edit.Body.Children.Add(Field("删除分组时，将所有日期的任务移至",target));
            var delete=Btn("删除分组",()=>{
                var to=others[target.SelectedIndex];
                var msg=$"确定删除分组「{group.Name}」吗？"+(tasks.Count==0?"":$"\n{tasks.Count} 项任务会移至「{to.Name}」。");
                if(MessageBox.Show(edit,msg,"删除分组",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
                foreach(var t in tasks)t.GroupId=to.Id;
                host.Data.Groups.Remove(group);drafts.Remove(group.Id);offsets.Remove(group.Id);
                if(adding==group.Id)adding=null;
                edit.DialogResult=true;host.Save("分组已删除。");
            });
            delete.Foreground=Ink("#A44934");edit.Extras.Children.Add(delete);
        }
        else if(group!=null)edit.Extras.Children.Add(Txt("需保留一个分组",12,Muted));
        edit.Accept.Click+=(_,_)=>{
            string text=name.Text.Trim();
            if(text.Length==0){edit.Error("请填写分组名称。",name);return;}
            if(others.Any(x=>x.Name.Equals(text,StringComparison.CurrentCultureIgnoreCase)))
            {edit.Error("已有同名分组，请换一个名称。",name);return;}
            var record=group??new PlanGroup();
            record.Name=text;record.Color=color;
            if(group==null)host.Data.Groups.Add(record);
            edit.DialogResult=true;
            ignoreChanges=true;search.Clear();ignoreChanges=false;
            host.Save(group==null?"已创建分组。":"已更新分组。");
            BringIntoViewAfterLayout(record.Id);
        };
        edit.ShowDialog();
    }
}
