using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Atelier;

internal sealed partial class CalendarPage
{
    private Popup? quick;
    internal PlanEntry? QuickDraft=>quick is {IsOpen:true,Child:QuickPanel panel}?panel.Draft:null;

    internal QuickPanel BuildQuickEditor(PlanEntry entry,Action close)=>new(this,entry,close);

    internal void QuickEdit(PlanEntry entry,FrameworkElement anchor,Point at)
    {
        if(entry.Running){host.Notify("正在专注。请暂停或结束计时后再校准。");return;}
        if(quick!=null)quick.IsOpen=false;
        var owner=Window.GetWindow(this);
        var point=anchor.TranslatePoint(at,this);
        // 浮窗在页面内优先贴右，右边空间不足时翻到左侧。弹层和锚点可能处于不同的 DPI。
        // 下拉框收起时会释放自身的鼠标捕获。由宿主窗口处理外部点击，避免连带关闭编辑浮窗。
        var popup=new Popup{PlacementTarget=this,Placement=PlacementMode.Custom,AllowsTransparency=true,
            StaysOpen=true,PopupAnimation=PopupAnimation.None,Focusable=false};
        var panel=BuildQuickEditor(entry,()=>popup.IsOpen=false);
        popup.Child=panel;
        popup.CustomPopupPlacementCallback=(size,target,offset)=>
        {
            double dx=target.Width/Math.Max(1,ActualWidth),dy=target.Height/Math.Max(1,ActualHeight);
            double x=point.X*dx,y=point.Y*dy;
            double left=x+size.Width<=target.Width?x:x-size.Width;
            var origin=new Point(Math.Clamp(left,0,Math.Max(0,target.Width-size.Width)),
                Math.Clamp(y-48*dy,0,Math.Max(0,target.Height-size.Height)));
            return [new CustomPopupPlacement(origin,PopupPrimaryAxis.Vertical)];
        };
        void Leave(object? sender,EventArgs args)=>popup.IsOpen=false;
        void Outside(object sender,MouseButtonEventArgs args)
        {
            if(args.OriginalSource is Visual source && PresentationSource.FromVisual(source)==PresentationSource.FromVisual(this))
                popup.IsOpen=false;
        }
        void Detached(object sender,RoutedEventArgs args)=>popup.IsOpen=false;
        if(owner!=null){owner.Deactivated+=Leave;owner.LocationChanged+=Leave;owner.PreviewMouseDown+=Outside;}
        Unloaded+=Detached;
        popup.Closed+=(_,_)=>
        {
            if(owner!=null){owner.Deactivated-=Leave;owner.LocationChanged-=Leave;owner.PreviewMouseDown-=Outside;}
            Unloaded-=Detached;
            if(ReferenceEquals(quick,popup))quick=null;
            surface?.InvalidateVisual();
        };
        popup.Opened+=(_,_)=>panel.Dispatcher.InvokeAsync(()=>
        {
            if(!popup.IsOpen)return;
            FocusManager.SetFocusedElement(panel,panel.TitleBox);
            panel.TitleBox.Focus();panel.TitleBox.SelectAll();
        },DispatcherPriority.Input);
        quick=popup;popup.IsOpen=true;
        surface?.InvalidateVisual();
    }
}
