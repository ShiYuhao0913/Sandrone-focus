using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Atelier;

internal sealed partial class CalendarPage
{
    // 根据画面上的卡片高度分列，让相邻的两条短记录都能被点中。
    // 卡片为了易读而放大时，实际起止时间保持不变。
    private sealed class CalendarCanvas : FrameworkElement
    {
        public const double Hour=70,Gutter=62;
        private const double MinBox=24, BarRadius=6;
        private const int Snap=5;
        private readonly CalendarPage owner;
        private readonly DateTime first;
        private readonly int columns;
        private double Column=>Math.Max(1,(ActualWidth-Gutter)/columns);
        private readonly List<Slot> slots=[];
        private Slot? hovered,dragged;
        private bool pressed,moved,resize;
        public bool Dragging=>pressed;
        private Point anchor;
        private DateTime previewFrom,previewTo;
        private readonly DispatcherTimer pan;
        private readonly ToolTip hoverTip=new() {MaxWidth=370};
        private readonly Dictionary<string,Brush> brushes=[];
        private static readonly Typeface Chinese=new("Microsoft YaHei UI");
        private static readonly Typeface Semibold=new(new FontFamily("Microsoft YaHei UI"),FontStyles.Normal,FontWeights.SemiBold,FontStretches.Normal);
        private static readonly Typeface Digits=new("Segoe UI");
        private double dpi=1;
        private sealed class Slot(PlanEntry entry,double top,double bottom,int day)
        {
            public PlanEntry Item=>entry;
            public double Top=>top;
            public double Bottom=>bottom;
            public int Index=>day;
            public int Lane;
            public int Lanes;
            public Rect Box;
        }
        public CalendarCanvas(CalendarPage owner,DateTime first,int columns)
        {
            this.owner=owner;this.first=first;this.columns=columns;
            Focusable=true;Height=Hour*24;ClipToBounds=true;
            SnapsToDevicePixels=true;
            pan=new DispatcherTimer(DispatcherPriority.Background) { Interval=TimeSpan.FromMilliseconds(45) };
            pan.Tick+=(_,_)=>AutoPan();
            Unloaded+=(_,_)=>CancelDrag();
        }
        private Brush Paint(string key)
        {
            if(!brushes.TryGetValue(key,out var value))brushes[key]=value=BrushOf(key);
            return value;
        }
        private void Label(DrawingContext dc, string text, double x, double y, double max, string color, double size=12, bool bold=false, bool digits=false,int lines=1)
        {
            if(max<6 || text.Length==0)return;
            var content=new FormattedText(text.Replace('\n',' ').Replace('\r',' '),CultureInfo.CurrentUICulture,FlowDirection.LeftToRight,
                digits?Digits:bold?Semibold:Chinese,size,Paint(color),dpi)
            { MaxTextWidth=max,MaxLineCount=lines,Trimming=TextTrimming.CharacterEllipsis };
            dc.DrawText(content,new Point(x,y+(digits?2:0)));
        }
        private void BuildSlots()
        {
            slots.Clear();
            for(int i=0;i<columns;i++)
            {
                var day=first.AddDays(i);
                var group=new List<Slot>();
                var busy=new List<double>();
                void Finish()
                {
                    foreach(var groupItem in group)
                    {
                        groupItem.Lanes=busy.Count;
                        double width=(Column-5)/Math.Max(1,groupItem.Lanes);
                        double x=Gutter+Column*i+3+groupItem.Lane*width;
                        groupItem.Box=new Rect(x,groupItem.Top,Math.Max(1,width-2),groupItem.Bottom-groupItem.Top);
                        slots.Add(groupItem);
                    }
                    group.Clear();busy.Clear();
                }
                foreach(var entry in owner.OnDay(day))
                {
                    var top=Math.Clamp((entry.Start-day).TotalHours*Hour,0,Height-MinBox);
                    var bottom=Math.Clamp((entry.End-day).TotalHours*Hour-1,top+MinBox,Height);
                    if(busy.Count>0 && busy.Max()<=top)Finish();
                    var slot=new Slot(entry,top,bottom,i);
                    int lane=busy.FindIndex(t=>t<=top);
                    if(lane<0){lane=busy.Count;busy.Add(bottom);}else busy[lane]=bottom;
                    slot.Lane=lane;group.Add(slot);
                }
                Finish();
            }
        }
        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            if(ActualWidth<Gutter+10)return;
            dpi=VisualTreeHelper.GetDpi(this).PixelsPerDip;
            dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,ActualWidth,ActualHeight));
            var grid=new Pen(Paint("#E4E9EE"),1);
            var faint=new Pen(Paint("#E8EDF1"),.8){DashStyle=new DashStyle([3,5],0)};
            for(int i=0;i<columns;i++)
            {
                double x=Gutter+i*Column;
                var date=first.AddDays(i);
                if(owner.Day==date && columns>1)dc.DrawRectangle(Paint("#F3F8FB"),null,new Rect(x,0,Column,Height));
                else if(date.DayOfWeek==DayOfWeek.Sunday || date.DayOfWeek==DayOfWeek.Saturday)
                    dc.DrawRectangle(Paint("#FAFBFC"),null,new Rect(x,0,Column,Height));
                dc.DrawLine(grid,new Point(x,0),new Point(x,Height));
            }
            for(int h=0;h<24;h++)
            {
                double y=h*Hour;
                dc.DrawLine(grid,new Point(Gutter,y),new Point(ActualWidth,y));
                dc.DrawLine(faint,new Point(Gutter,y+Hour/2),new Point(ActualWidth,y+Hour/2));
                Label(dc,$"{h:00}:00",14,h==0?2:y-10,45,Slate,12,false,true);
            }
            if(!pressed)BuildSlots();
            foreach(var s in slots)DrawSlot(dc,s);
            if(owner.QuickDraft is {} pending && pending.End>pending.Start)
            {
                for(int i=0;i<columns;i++)
                {
                    var day=first.AddDays(i);
                    if(pending.Start>=day.AddDays(1) || pending.End<=day)continue;
                    var y=Math.Clamp((pending.Start-day).TotalHours*Hour,0,Height-MinBox);
                    var bottom=Math.Clamp((pending.End-day).TotalHours*Hour,y+MinBox,Height);
                    var ghost=new Rect(Gutter+i*Column+3,y,Math.Max(1,Column-6),bottom-y);
                    var ink=owner.host.EntryColor(pending);
                    dc.DrawRoundedRectangle(Paint(Tint(ink,.15)),new Pen(Paint(ink),1.6),ghost,7,7);
                    Label(dc,string.IsNullOrWhiteSpace(pending.Title)?"新日程":pending.Title,ghost.X+9,ghost.Y+3,ghost.Width-15,Tint(ink,.76,true),12,true);
                }
            }
            var now=owner.host.Now;
            var today=(now.Date-first).Days;
            if(today>=0 && today<columns)
            {
                double y=now.TimeOfDay.TotalHours*Hour, x=Gutter+today*Column;
                var accent=Paint("#D55E4A");
                dc.DrawLine(new Pen(accent,1.4),new Point(x,y),new Point(x+Column,y));
                dc.DrawEllipse(accent,null,new Point(x,y),3.2,3.2);
                double tagY=Math.Clamp(y-10,0,Height-21);
                dc.DrawRoundedRectangle(accent,null,new Rect(5,tagY,49,21),6,6);
                Label(dc,now.ToString("HH:mm"),11,tagY+1,42,"#FFFFFF",13,false,true);
            }
            if(moved)DrawPreview(dc);
        }
        private void DrawSlot(DrawingContext dc,Slot slot)
        {
            var item=slot.Item;
            var r=slot.Box;
            bool hot=hovered?.Item.Id==item.Id;
            bool same=moved && dragged?.Item.Id==item.Id;
            var color=owner.host.EntryColor(item);
            var ink=Tint(color,.68,true);
            var background=Tint(color,item.Running?.26:item.Focus?.18:.105);
            var shade=hot || item.Running ? color:Tint(color,.24);
            if(same)dc.PushOpacity(.4);
            dc.DrawRoundedRectangle(Paint(background),new Pen(Paint(shade),hot?1.4:1),r,BarRadius,BarRadius);
            dc.PushClip(new RectangleGeometry(r,BarRadius,BarRadius));
            dc.DrawRoundedRectangle(Paint(color),null,new Rect(r.Left+3,r.Top+4,3,r.Height-8),1.5,1.5);
            if(r.Width>20)
            {
                var day=first.AddDays(slot.Index);
                double pad=r.Width<70?8:11;
                var title=(r.Width<74?"":item.Running?"● ":item.Start<day?"↖ ":item.Focus?"✓ ":"")+owner.NameOf(item);
                double w=r.Width-pad-4;
                bool narrow=w<69;
                int lines=narrow?Math.Clamp((int)((r.Height-5)/17),1,4):r.Height>=57 && w<166?2:1;
                Label(dc,title,r.X+pad,r.Y+(r.Height>=40?3:(r.Height-18)/2),w,ink,r.Width<96?12:13,true,false,lines);
                if(!narrow && r.Height>=40)
                {
                    string detail=item.Running?LiveTime(item):
                        r.Width>154?Interval(item):$"{(item.Start<day?"00:00":item.Start.ToString("HH:mm"))}–{(item.End>=day.AddDays(1)?"24:00":item.End.ToString("HH:mm"))}";
                    Label(dc,detail,r.X+pad,r.Y+(lines==1?20:36),w,ink,r.Width<100?11:12,false,true);
                }
                if(narrow && w>=30 && r.Height>=99)Label(dc,item.Start.ToString("HH:mm"),r.X+pad,r.Y+74,w,ink,10,false,true);
                double metaY=lines==1?39:55;
                if(!narrow && r.Height>=metaY+21)Label(dc,Source(item),r.X+pad,r.Y+metaY,w,ink,11);
                if(!narrow && r.Height>=metaY+42 && item.Notes.Length>0)Label(dc,item.Notes,r.X+pad,r.Y+metaY+18,w,ink,12);
                if((hot || r.Height>=45) && CanResize(slot))
                {
                    var x=r.X+r.Width/2;
                    dc.DrawLine(new Pen(Paint(shade),2),new Point(x-7,r.Bottom-3),new Point(x+7,r.Bottom-3));
                }
            }
            dc.Pop();
            if(same)dc.Pop();
        }
        private bool CanResize(Slot slot)=>!slot.Item.Running && slot.Item.End<=first.AddDays(slot.Index+1);
        private bool IsResize(Slot s,Point p)=>CanResize(s)&&p.Y>=s.Box.Bottom-6;
        private Slot? Hit(Point p)=>slots.LastOrDefault(s=>s.Box.Contains(p));
        private int DayIndex(Point p)=>Math.Clamp((int)((p.X-Gutter)/Column),0,columns-1);
        private DateTime At(Point p,int step)
        {
            var interval=(int)Math.Floor(Math.Clamp(p.Y/Hour*60,0,1440-step)/step)*step;
            return first.AddDays(DayIndex(p)).AddMinutes(interval);
        }
        private DateTime NearestEdge(Point p)
        {
            var interval=Math.Round(Math.Clamp(p.Y/Hour*60,0,1440)/Snap)*Snap;
            return first.AddDays(DayIndex(p)).AddMinutes(interval);
        }
        private void Preview(Point p)
        {
            if(dragged!=null)
            {
                var original=dragged.Item;
                var delta=TimeSpan.FromMinutes(Math.Round((p.Y-anchor.Y)/Hour*60/Snap)*Snap)
                    +TimeSpan.FromDays(DayIndex(p)-DayIndex(anchor));
                previewFrom=resize?original.Start:original.Start+delta;
                previewTo=original.End+delta;
                if(previewTo<=previewFrom)previewTo=previewFrom.AddMinutes(1);
            }
            else
            {
                var a=NearestEdge(anchor);
                var b=NearestEdge(p);
                previewFrom=a<=b?a:b;
                previewTo=a>b?a:b;
                if(previewTo==previewFrom)
                {
                    if(previewFrom==first.AddDays(columns))previewFrom=previewFrom.AddMinutes(-Snap);
                    else previewTo=previewFrom.AddMinutes(Snap);
                }
            }
            InvalidateVisual();
        }
        private void DrawPreview(DrawingContext dc)
        {
            for(int i=0;i<columns;i++)
            {
                var day=first.AddDays(i);
                if(previewFrom>=day.AddDays(1)||previewTo<=day)continue;
                double y=Math.Clamp((previewFrom-day).TotalHours*Hour,0,Height-MinBox);
                double bottom=Math.Clamp((previewTo-day).TotalHours*Hour,y+MinBox,Height);
                var ghost=new Rect(Gutter+i*Column+3,y,Column-6,bottom-y);
                dc.DrawRoundedRectangle(Paint("#70B5CFE0"),new Pen(Paint(Navy),1.4),ghost,6,6);
            }
            var p=Mouse.GetPosition(this);
            var box=new Rect(Math.Clamp(p.X-96,1,Math.Max(1,ActualWidth-213)),Math.Clamp(p.Y-39,0,Height-31),211,29);
            dc.DrawRoundedRectangle(Paint(Navy),null,box,8,8);
            string range=previewFrom.Date==previewTo.Date?
                $"{previewFrom:M/d}   {previewFrom:HH:mm:ss} – {previewTo:HH:mm:ss}":$"{previewFrom:M/d HH:mm} – {previewTo:M/d HH:mm}";
            Label(dc,range,box.X+10,box.Y+4,193,"#FFFFFF",12,true);
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var p=e.GetPosition(this);
            if(!pressed)
            {
                var target=Hit(p);
                if(hovered?.Item.Id!=target?.Item.Id || hovered?.Index!=target?.Index)
                {
                    hovered=target;
                    if(target==null)ToolTip=null;
                    else {hoverTip.Content=owner.Detail(target.Item);ToolTip=hoverTip;}
                    InvalidateVisual();
                }
                Cursor=target==null?(p.X<Gutter?Cursors.Arrow:Cursors.Cross):
                    target.Item.Running?Cursors.Hand:IsResize(target,p)?Cursors.SizeNS:Cursors.SizeAll;
                return;
            }
            if(e.LeftButton!=MouseButtonState.Pressed){CancelDrag();return;}
            if(dragged?.Item.Running==true)return;
            if(!moved && Math.Abs(p.X-anchor.X)<SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(p.Y-anchor.Y)<SystemParameters.MinimumVerticalDragDistance)return;
            moved=true;pan.Start();Preview(p);e.Handled=true;
        }
        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            if(!pressed){hovered=null;ToolTip=null;InvalidateVisual();}
        }
        private void AutoPan()
        {
            if(!moved || owner.scroller is not {} view){pan.Stop();return;}
            var p=Mouse.GetPosition(view);
            if(p.Y<22)view.ScrollToVerticalOffset(view.VerticalOffset-9);
            else if(p.Y>=view.ViewportHeight-22)view.ScrollToVerticalOffset(view.VerticalOffset+9);
            else return;
            Preview(Mouse.GetPosition(this));
        }
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            var p=e.GetPosition(this);
            if(p.X<Gutter || !CaptureMouse())return;
            Focus();ToolTip=null;anchor=p;dragged=Hit(p);pressed=true;
            resize=dragged!=null && IsResize(dragged,p);
            moved=false;e.Handled=true;
        }
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            if(!pressed)return;
            e.Handled=true;
            var source=dragged?.Item;
            var changed=moved;
            var pointer=e.GetPosition(this);
            if(changed)Preview(pointer);
            var within=pointer.X>=Gutter-12 && pointer.X<=ActualWidth+12 && pointer.Y>=-12 && pointer.Y<=Height+12;
            CancelDrag();
            if(!within)return;
            if(!changed)
            {
                if(source!=null)owner.QuickEdit(source,this,pointer);
                else
                {
                    var start=At(anchor,15);
                    owner.QuickEdit(new PlanEntry{Start=start,End=start.AddMinutes(30)},this,pointer);
                }
            }
            else if(source==null)owner.QuickEdit(new PlanEntry{Start=previewFrom,End=previewTo},this,pointer);
            else if(!source.Running && (source.Start!=previewFrom || source.End!=previewTo))
            {
                var edited=source.Copy();
                edited.Start=previewFrom;edited.End=previewTo;
                if(!owner.host.PutEntry(edited,out var error))
                {
                    owner.host.Notify(error);InvalidateVisual();return;
                }
                owner.ShowEntryKind(edited.Focus);
                owner.host.Save(edited.Focus?"专注记录已校准。":"日程已调整。");
            }
        }
        protected override void OnLostMouseCapture(MouseEventArgs e){base.OnLostMouseCapture(e);if(pressed)CancelDrag();}
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if(e.Key==Key.Escape && pressed){CancelDrag();e.Handled=true;}
        }
        private void CancelDrag()
        {
            pan.Stop();pressed=moved=resize=false;hovered=dragged=null;
            if(IsMouseCaptured)ReleaseMouseCapture();InvalidateVisual();
        }
    }
}
