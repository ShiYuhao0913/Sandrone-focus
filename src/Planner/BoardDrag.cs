using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Atelier;

internal sealed partial class BoardPage
{
    // 看板统一捕获鼠标，跨越各列的滚动区域时也能连续拖动。
    sealed class DragState(Lane lane,PlanTask? task,Point start,FrameworkElement source)
    {
        public readonly Lane From=lane;
        public readonly PlanTask? Task=task;
        public readonly Point Start=start;
        public readonly FrameworkElement Source=source;
        public readonly Border Marker=new(){Background=Brass,CornerRadius=new CornerRadius(2)};
        public readonly Border Badge=new(){Background=Navy,Padding=new Thickness(10,6,10,6),
            Child=Txt(task?.Title??lane.Group.Name,13,Brushes.White,true),MaxWidth=220,CornerRadius=new CornerRadius(7)};
        public bool Moving,Valid;
        public Lane? Destination;
        public PlanTask? Before;
    }
    DragState? drag;
    readonly DispatcherTimer edgeScroll=new(){Interval=TimeSpan.FromMilliseconds(34)};

    void WireDrag(FrameworkElement source,Lane lane,PlanTask? task)
    {
        source.PreviewMouseLeftButtonDown+=(_,e)=>{
            for(var node=e.OriginalSource as DependencyObject;node!=null && node!=source;
                node=node is Visual ? VisualTreeHelper.GetParent(node):LogicalTreeHelper.GetParent(node))
                if(node is ButtonBase or TextBoxBase)return;
            if(drag!=null || !Mouse.Capture(this))return;
            Focus();
            drag=new DragState(lane,task,e.GetPosition(dragSurface),source);
            e.Handled=true;
        };
    }
    void InstallDrag()
    {
        Focusable=true;
        edgeScroll.Tick+=(_,_)=>{if(drag!=null)UpdateDrop(drag,Mouse.GetPosition(dragSurface),true);};
        LostMouseCapture+=(_,_)=>{if(Mouse.Captured!=this)StopDrag();};
        Unloaded+=(_,_)=>StopDrag();
        PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape && drag!=null){StopDrag();e.Handled=true;}};
        PreviewMouseMove+=(_,e)=>{
            var d=drag;if(d==null)return;
            if(e.LeftButton!=MouseButtonState.Pressed){StopDrag();return;}
            var p=e.GetPosition(dragSurface);
            if(!d.Moving)
            {
                if((p-d.Start).Length<6)return;
                if(d.Task!=null && order.SelectedIndex!=0)
                {
                    StopDrag();host.Notify("切回「手动排序」就能拖动任务。");return;
                }
                d.Moving=true;
                d.Source.Opacity=.45;
                dragSurface.Children.Add(d.Marker);dragSurface.Children.Add(d.Badge);
                Cursor=Cursors.SizeAll;edgeScroll.Start();
            }
            UpdateDrop(d,p,false);
            e.Handled=true;
        };
        PreviewMouseLeftButtonUp+=(_,e)=>{
            var d=drag;if(d==null)return;
            if(d.Moving)UpdateDrop(d,e.GetPosition(dragSurface),false);
            StopDrag();e.Handled=true;
            if(!d.Moving)
            {
                if(d.Task!=null && (e.GetPosition(dragSurface)-d.Start).Length<6)EditTask(d.Task);
                return;
            }
            if(!d.Valid)return;
            if(d.Task==null)MoveGroup(d.From.Group,d.Destination?.Group);
            else if(d.Destination!=null)MoveTask(d.Task,d.Destination.Group,d.Before);
        };
    }
    void StopDrag()
    {
        if(drag==null)return;
        var d=drag;drag=null;
        edgeScroll.Stop();
        dragSurface.Children.Clear();
        d.Source.Opacity=1;
        ClearValue(CursorProperty);
        if(Mouse.Captured==this)Mouse.Capture(null);
    }

    void UpdateDrop(DragState d,Point p,bool scroll)
    {
        Rect Bounds(FrameworkElement element)=>new(element.TranslatePoint(new Point(),dragSurface),element.RenderSize);
        void Marker(double x,double y,double w,double h)
        {
            d.Valid=true;d.Marker.Visibility=Visibility.Visible;
            d.Marker.Width=Math.Max(0,w);d.Marker.Height=Math.Max(0,h);
            Canvas.SetLeft(d.Marker,x);Canvas.SetTop(d.Marker,y);
        }
        d.Valid=false;
        d.Marker.Visibility=Visibility.Hidden;
        Canvas.SetLeft(d.Badge,Math.Max(0,Math.Min(p.X+14,ActualWidth-d.Badge.ActualWidth-2)));
        Canvas.SetTop(d.Badge,Math.Max(0,Math.Min(p.Y+14,ActualHeight-d.Badge.ActualHeight-2)));
        var box=Bounds(viewport);
        if(!box.Contains(p))return;
        void ScrollY(ScrollViewer sc)
        {
            var r=Bounds(sc);
            int dy=p.Y<r.Top+26?-14:p.Y>r.Bottom-26?14:0;
            if(dy!=0)sc.ScrollToVerticalOffset(sc.VerticalOffset+dy);
        }
        if(scroll && list)ScrollY(viewport);
        if(scroll && !list)
        {
            int dx=p.X<box.Left+28?-18:p.X>box.Right-28?18:0;
            if(dx!=0)viewport.ScrollToHorizontalOffset(viewport.HorizontalOffset+dx);
        }
        if(d.Task==null)
        {
            var others=lanes.Where(x=>x!=d.From).ToList();
            if(others.Count==0)return;
            d.Destination=others.FirstOrDefault(x=>{
                var r=Bounds(x.Shell);
                return list?p.Y<r.Top+r.Height/2:p.X<r.Left+r.Width/2;
            });
            var b=Bounds((d.Destination??others[^1]).Shell);
            if(list)Marker(b.Left,Math.Clamp(d.Destination==null?b.Bottom+2:b.Top-6,box.Top,box.Bottom-3),b.Width,3);
            else Marker(Math.Clamp(d.Destination==null?b.Right+2:b.Left-7,box.Left,box.Right-3),b.Top,3,b.Height);
            return;
        }
        var lane=lanes.FirstOrDefault(x=>{
            var b=Bounds(x.Shell);b.Inflate(6,5);return b.Contains(p);
        });
        d.Destination=lane;
        if(lane==null)return;
        if(scroll && lane.Scroll!=null)ScrollY(lane.Scroll);
        var stack=Bounds(lane.Stack);
        var area=lane.Scroll!=null?Bounds(lane.Scroll):box;
        double y=stack.Top;
        d.Before=null;
        foreach(var card in lane.Cards)
        {
            if(card.Task==d.Task)continue;
            var b=Bounds(card.Visual);
            if(p.Y<b.Top+b.Height/2)
            {y=b.Top-5;d.Before=card.Task;break;}
            y=b.Bottom+2;
        }
        Marker(stack.Left,Math.Clamp(y,area.Top,Math.Max(area.Top,area.Bottom-3)),stack.Width,3);
    }

    void MoveGroup(PlanGroup group,PlanGroup? before)
    {
        var source=host.Data.Groups;
        if(group==before || !source.Remove(group))return;
        int index=before==null?-1:source.IndexOf(before);
        source.Insert(index<0?source.Count:index,group);
        host.Save("已调整分组顺序。");
        BringIntoViewAfterLayout(group.Id);
    }
    void MoveTask(PlanTask task,PlanGroup group,PlanTask? before)
    {
        var tasks=host.Data.Tasks;
        if(task==before || !tasks.Remove(task))return;
        bool changed=group.Id!=task.GroupId;
        task.GroupId=group.Id;
        int index=before==null?-1:tasks.IndexOf(before);
        if(index<0)
        {
            int last=tasks.FindLastIndex(t=>t.GroupId==group.Id);
            index=last<0?tasks.Count:last+1;
        }
        tasks.Insert(index,task);
        host.Save(changed?$"已移至「{group.Name}」。":"已调整任务顺序。");
        BringIntoViewAfterLayout(group.Id,task.Id);
    }
}
