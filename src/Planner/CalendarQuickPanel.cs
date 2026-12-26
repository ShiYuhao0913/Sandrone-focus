using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Side=System.Windows.Controls.Dock;

namespace Atelier;

internal sealed partial class CalendarPage
{
    internal sealed class QuickPanel : Border
    {
        public readonly TextBox TitleBox,FromBox,ToBox;
        public readonly ComboBox TaskBox;
        public readonly Button[] Colors;
        public readonly Button SaveButton,CancelButton,BeginButton,DetailsButton,RemoveButton;
        public readonly TextBlock Error=Text("",12,"#AD4239");
        public PlanEntry Draft {get;}
        private readonly CalendarPage calendar;
        private readonly PlannerHost model;
        private readonly Func<PlanTask?> linked;
        private readonly Action close;
        private readonly bool creating;
        private readonly int fixedDays;
        private readonly TextBlock duration=Text("",12,Slate,true);
        private readonly Ellipse accent=new(){Width=8,Height=8,VerticalAlignment=VerticalAlignment.Center};
        private readonly TextBlock placeholder=Text("添加日程标题",17,"#8795A3");
        private readonly EntryPalette palette;
        private readonly DockPanel actions=new(){LastChildFill=false};
        private readonly DockPanel confirm=new(){LastChildFill=false,Visibility=Visibility.Collapsed};
        private string? previous;

        private static Button Link(string label,Action action,string hint)
        {
            var b=ButtonOf(label,action,hint);
            b.Background=Brushes.Transparent;b.BorderThickness=new Thickness(0);b.Padding=new Thickness(5,4,5,4);
            b.Foreground=BrushOf(Slate);b.FontSize=12;b.MinHeight=30;
            return b;
        }
        private static System.Windows.Shapes.Path Icon(string shape,string color=Slate)
        {
            var icon=new System.Windows.Shapes.Path
            {
                Data=Geometry.Parse(shape),Stroke=BrushOf(color),StrokeThickness=1.5,
                StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round,
                Width=20,Height=20,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center
            };
            return icon;
        }
        private static TextBox TimeField(string name,DateTime stamp)
        {
            var box=Input(name,stamp.ToString(stamp.Second==0?"HH:mm":"HH:mm:ss"),8);
            box.Padding=new Thickness(4,2,4,2);box.MinHeight=31;box.Width=79;
            box.FontSize=14;box.FontFamily=new FontFamily("Segoe UI Semibold, Microsoft YaHei UI");
            box.TextAlignment=TextAlignment.Center;box.Foreground=BrushOf(Ink);
            box.ToolTip=name+"，可用 09:15 或 09:15:30。结束早于开始时自动跨日。";
            box.GotKeyboardFocus+=(_,_)=>box.SelectAll();
            box.PreviewMouseLeftButtonDown+=(_,e)=>
            {
                if(box.IsKeyboardFocused)return;
                box.Focus();box.SelectAll();e.Handled=true;
            };
            return box;
        }
        public QuickPanel(CalendarPage page,PlanEntry source,Action dismiss)
        {
            calendar=page;model=page.host;close=dismiss;
            creating=!model.Data.Entries.Any(e=>e.Id==source.Id);
            Draft=source.Copy();
            fixedDays=source.Seconds>=86400?(source.End.Date-source.Start.Date).Days:0;
            Width=368;Padding=new Thickness(12);UseLayoutRounding=true;
            FocusManager.SetIsFocusScope(this,true);
            TextElement.SetFontFamily(this,new FontFamily("Segoe UI Variable Text, Microsoft YaHei UI"));
            TextElement.SetFontSize(this,13);
            KeyboardNavigation.SetTabNavigation(this,KeyboardNavigationMode.Cycle);
            // 阴影只绘制在底板上，避免文本经过位图滤镜后变糊。
            var frame=new Grid();
            frame.Children.Add(new Border{Background=Brushes.White,CornerRadius=new CornerRadius(17),
                BorderBrush=BrushOf("#DADFE5"),BorderThickness=new Thickness(1),
                Effect=new DropShadowEffect{Color=Color.FromRgb(30,49,65),Opacity=.21,Direction=270,BlurRadius=17,ShadowDepth=3}});
            Child=frame;
            var form=new StackPanel{Margin=new Thickness(17,12,17,14)};
            frame.Children.Add(form);
            var top=new DockPanel();
            var emblem=new Grid{Width=20,Height=20,Margin=new Thickness(0,0,5,0)};
            var wheel=Icon("M8 1.5 H12 L12.5 3.6 L14 4.2 L16 3.3 L18.2 6 L17 7.8 L17.4 9.6 L19 11 L17.8 14 L15.4 14 L14 15.4 L14 17.5 L10 18.6 L8.9 16.9 L7 16.4 L5.2 17.3 L2.4 14.4 L3.3 12.5 L2.9 11 L1 10 L1.8 6.7 L4 6.5 L5.4 4.4 L5.2 3.4 L8 3 Z","#BD8C4D");
            wheel.StrokeThickness=1.2;
            emblem.Children.Add(wheel);emblem.Children.Add(accent);
            Dock(top,emblem,Side.Left);
            string label=Draft.Focus?(creating?"补记专注":Draft.Automatic?"自动专注":"实际专注"):creating?"新建日程":"编辑日程";
            var group=Text(label,12,Navy,true);group.Margin=new Thickness(0,0,10,0);
            Dock(top,group,Side.Left);
            CancelButton=Link("",close,"取消编辑，Esc");
            CancelButton.Content=Icon("M6,6 L14,14 M6,14 L14,6");
            CancelButton.MinHeight=24;CancelButton.Padding=new Thickness(2);CancelButton.IsTabStop=false;
            Dock(top,CancelButton,Side.Right);
            var date=Text($"{Draft.Start:M 月 d 日}   周{Weekdays[((int)Draft.Start.DayOfWeek+6)%7]}",12,Slate);
            date.ToolTip=$"{Draft.Start:yyyy 年 M 月 d 日}";top.Children.Add(date);
            form.Children.Add(top);

            var title=new Grid();
            TitleBox=Input("日程标题",Draft.Title);
            TitleBox.FontSize=18;TitleBox.FontWeight=FontWeights.SemiBold;TitleBox.Foreground=BrushOf(Ink);
            TitleBox.Padding=new Thickness(0,3,0,3);TitleBox.BorderThickness=new Thickness(0);
            TitleBox.Background=Brushes.Transparent;TitleBox.CaretBrush=BrushOf(Navy);TitleBox.MinHeight=36;
            placeholder.IsHitTestVisible=false;placeholder.Margin=new Thickness(2,0,0,0);
            title.Children.Add(TitleBox);title.Children.Add(placeholder);
            form.Children.Add(new Border{Child=title,BorderBrush=BrushOf("#E9EBED"),BorderThickness=new Thickness(0,0,0,1),
                Margin=new Thickness(0,3,0,11),Padding=new Thickness(0,0,0,4)});
            var times=new DockPanel();
            var clock=Icon("M10 2.5 A7.5 7.5 0 1 1 9.99 2.5 Z M10 5.6 V10 L13.2 11.9","#A57336");
            clock.Margin=new Thickness(0,0,8,0);Dock(times,clock,Side.Left);
            FromBox=TimeField("开始时间",Draft.Start);ToBox=TimeField("结束时间",Draft.End);
            Dock(times,FromBox,Side.Left);
            var arrow=Icon("M4 10 H16 M12 6 L16 10 L12 14","#8191A3");
            arrow.Margin=new Thickness(4,0,4,0);Dock(times,arrow,Side.Left);
            Dock(times,ToBox,Side.Left);
            duration.Margin=new Thickness(4,0,0,0);duration.TextAlignment=TextAlignment.Right;
            times.Children.Add(duration);form.Children.Add(times);
            TaskBox=page.PickTask(Draft,out linked);
            TaskBox.MinHeight=33;TaskBox.FontSize=13;TaskBox.Margin=new Thickness(0,9,0,9);
            form.Children.Add(TaskBox);
            previous=linked()?.Title;
            palette=new EntryPalette(model,Draft);Colors=palette.Choices;
            form.Children.Add(palette);
            Error.TextWrapping=TextWrapping.Wrap;Error.Margin=new Thickness(0,7,0,0);
            Error.Visibility=Visibility.Collapsed;
            AutomationProperties.SetLiveSetting(Error,System.Windows.Automation.AutomationLiveSetting.Polite);
            form.Children.Add(Error);
            var footer=new Grid{Margin=new Thickness(0,12,0,0)};
            footer.Children.Add(actions);footer.Children.Add(confirm);form.Children.Add(footer);
            SaveButton=ButtonOf("保存",()=>Submit(false),"保存日程，Enter");
            SaveButton.Background=BrushOf(Navy);SaveButton.Foreground=Brushes.White;SaveButton.BorderThickness=new Thickness(0);
            SaveButton.FontWeight=FontWeights.SemiBold;SaveButton.Width=70;SaveButton.MinHeight=34;
            Dock(actions,SaveButton,Side.Right);
            BeginButton=ButtonOf("保存并专注",()=>Submit(true),"保存日程并立即开始关联任务");
            BeginButton.FontSize=12;BeginButton.Padding=new Thickness(9,3,9,3);BeginButton.MinHeight=34;
            BeginButton.Background=BrushOf("#E8F4F2");BeginButton.Foreground=BrushOf(Teal);
            BeginButton.BorderThickness=new Thickness(0);BeginButton.Margin=new Thickness(0,0,6,0);
            Dock(actions,BeginButton,Side.Right);
            DetailsButton=Link("更多设置",Details,"在完整编辑器调整日期、时长、类型和备注");
            DetailsButton.Foreground=BrushOf(Navy);DetailsButton.MinHeight=34;
            Dock(actions,DetailsButton,Side.Left);
            RemoveButton=Link("删除",()=>ConfirmRemoval(true),"删除本条记录");
            RemoveButton.Foreground=BrushOf("#AD4239");RemoveButton.MinHeight=34;
            RemoveButton.Visibility=creating?Visibility.Collapsed:Visibility.Visible;
            Dock(actions,RemoveButton,Side.Left);
            var remove=ButtonOf("确认删除",Remove);remove.Background=BrushOf("#AF413B");
            remove.Foreground=Brushes.White;remove.BorderThickness=new Thickness(0);remove.MinHeight=34;
            Dock(confirm,remove,Side.Right);
            Dock(confirm,Link("取消",()=>ConfirmRemoval(false),"保留这条记录"),Side.Left);

            FromBox.TextChanged+=(_,_)=>RefreshDraft();ToBox.TextChanged+=(_,_)=>RefreshDraft();
            TitleBox.TextChanged+=(_,_)=>RefreshDraft();
            palette.Changed+=RefreshDraft;
            TaskBox.SelectionChanged+=(_,_)=>
            {
                var task=linked();
                if(task!=null && (string.IsNullOrWhiteSpace(TitleBox.Text)||TitleBox.Text==previous))TitleBox.Text=task.Title;
                previous=task?.Title;
                RefreshDraft();
            };
            PreviewKeyDown+=(_,e)=>
            {
                if(TaskBox.IsDropDownOpen)return;
                if(e.Key==Key.Escape)
                {
                    e.Handled=true;
                    if(confirm.Visibility==Visibility.Visible)ConfirmRemoval(false);else close();
                }
                if(e.Key==Key.Enter && e.OriginalSource is TextBox && confirm.Visibility!=Visibility.Visible)
                {e.Handled=true;Submit(false);}
            };
            RefreshDraft();
        }

        private void ConfirmRemoval(bool show)
        {
            actions.Visibility=show?Visibility.Collapsed:Visibility.Visible;
            confirm.Visibility=show?Visibility.Visible:Visibility.Collapsed;
            if(show)ShowError(Draft.Focus?"删除将扣除这段专注的统计用时和齿轮。":"确定删除这条日程吗？");
            else Error.Visibility=Visibility.Collapsed;
        }
        private void Remove()
        {
            if(creating || Draft.Running)return;
            model.DeleteEntry(Draft.Id);close();model.Save("已删除记录。");
        }
        private void ShowError(string reason)
        {
            Error.Text=reason;Error.Visibility=Visibility.Visible;
        }
        private bool UpdateTime()
        {
            if(!TryClock(FromBox.Text,false,out var from)||!TryClock(ToBox.Text,false,out var to))return false;
            int days=fixedDays>0?fixedDays:to<from?1:0;
            if(Draft.Start.Date.AddDays(days).Year>9998)return false;
            var begin=Draft.Start.Date+from;
            var end=Draft.Start.Date.AddDays(days)+to;
            if(end<=begin)return false;
            Draft.Start=begin;Draft.End=end;
            duration.ToolTip=$"{Interval(Draft)}   ·   {Clock(Draft.Seconds)}";
            string length=Draft.Seconds%60==0?ShortSpan(Draft.Seconds):Clock(Draft.Seconds);
            duration.Text=days switch
            {
                >1=>$"+{days} 天",
                1=>"次日 · "+length,
                _=>length
            };
            duration.Foreground=BrushOf(days>0?Brass:Slate);return true;
        }
        private void RefreshDraft()
        {
            if(confirm.Visibility!=Visibility.Visible)Error.Visibility=Visibility.Collapsed;
            Draft.Title=TitleBox.Text.Trim();Draft.TaskId=linked()?.Id;
            placeholder.Visibility=TitleBox.Text.Length==0?Visibility.Visible:Visibility.Collapsed;
            if(!UpdateTime()){duration.Text="检查时间";duration.Foreground=BrushOf("#AD4239");duration.ToolTip=null;}
            palette.Refresh();accent.Fill=BrushOf(model.EntryColor(Draft));
            BeginButton.Visibility=!Draft.Focus && linked() is {Done:false} && !model.InProgress?Visibility.Visible:Visibility.Collapsed;
            calendar.surface?.InvalidateVisual();
        }
        private void Details()
        {
            if(!UpdateTime()){ShowError("请核对起止时间，可填写 09:15 或 09:15:30。");return;}
            close();
            calendar.Edit(Draft.Copy(),creating);
        }
        private void Submit(bool start)
        {
            if(!UpdateTime()){ShowError("请核对起止时间，可填写 09:15 或 09:15:30。");return;}
            var link=linked();
            if(start && (link==null || link.Done || model.InProgress || Draft.Focus))
            {ShowError("请先结束当前计时，再选择一项待完成的任务。");return;}
            if(string.IsNullOrWhiteSpace(Draft.Title))Draft.Title=link?.Title??"";
            if(Draft.Title.Length==0){ShowError("请输入标题或选择清单任务。");TitleBox.Focus();return;}
            if(!model.PutEntry(Draft,out var error)){ShowError(error);return;}
            close();calendar.FinishEdit(Draft,start?link:null);
        }
    }
}
