using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Atelier;

internal sealed partial class CityPage
{
    private readonly Button[] houseViews=new Button[5];
    private readonly Button cancelPlan=ButtonOf("取消");
    private int section=EstateView.Outside;
    private int[]? proposed;
    private int swapStart=-1;
    private bool byPurpose;
    private int[] Order=>proposed??Estate.Layout();
    private bool SectionShown=>mode==6 && !inside && section>=EstateView.Whole;
    private static int PanelSlot(int button)=>4-button/2*2+button%2;
    private int Wing(int id)=>Array.IndexOf(Order,id);
    private void HouseTabs()
    {
        for(int i=0;i<houseViews.Length;i++)
        {
            int target=i-2;
            var b=houseViews[i]=Overlay(new[]{"外观","整栋剖面","一层","二层","三层"}[i]);
            b.Padding=new(9,3,9,3);
            b.Click+=(_,_)=>HouseView(target);
            projectTools.Children.Add(b);
        }
        cancelPlan.Margin=new(0,0,4,0);cancelPlan.Padding=new(5,2,5,2);
        cancelPlan.Click+=(_,_)=>FinishLayout(false);
    }
    private void HouseTools()
    {
        for(int i=0;i<houseViews.Length;i++)
        {
            int target=i-2;
            var b=houseViews[i];
            b.Visibility=mode==6?Visibility.Visible:Visibility.Collapsed;
            b.IsEnabled=proposed==null;
            b.ToolTip=i==0?"回到河岸入口":i==1?"查看整栋剖面和预留位置":"在同一层查看东西两翼，点击空位选址";
            ToolTipService.SetShowOnDisabled(b,true);
            bool active=target==section && !inside;
            b.Background=Ink(active?"#F5E5BF":"#E01A3349");
            b.Foreground=Ink(active?"#493817":"#FEF3DB");
        }
        lookDown.Visibility=SectionShown && section==EstateView.Whole?Visibility.Collapsed:Visibility.Visible;
        cancelPlan.Visibility=proposed!=null?Visibility.Visible:Visibility.Collapsed;
        frameCity.Visibility=mode==6 && inside?Visibility.Collapsed:Visibility.Visible;
    }
    internal void HouseView(int target)
    {
        if(proposed!=null || target is <EstateView.Outside or >2)return;
        section=target;inside=false;
        if(section>=0 && SelectedSlot/2!=section)
        {
            var order=Order;
            vacant=section*2;
            room=order[vacant]>=0?order[vacant]:order[vacant+1];
        }
        if(section==EstateView.Whole && room<0 && Estate.Rooms>0 && vacant/2>=HouseHeight)
            room=Order.First(id=>id>=0);
        SetMode(6);
    }
    private void PickRoom(int id,bool enter)
    {
        if(!Estate.HasRoom(id))return;
        if(proposed!=null)
        {
            if(swapStart<0){swapStart=id;room=id;RefreshView();}
            else SwapRooms(swapStart,id);
            return;
        }
        room=id;
        if(enter)
        {
            if(!SectionShown)section=Wing(room)/2;
            inside=true;fixture=0;SetMode(6);
        }
        else if(!SectionShown || section>=0 && section!=Wing(id)/2)HouseView(Wing(id)/2);
        else RefreshView();
    }
    private void RoomButton(Button button,int cell)
    {
        int position=PanelSlot(cell);
        int id=Order[position];
        bool selected=position==SelectedSlot;
        string name=id<0?proposed==null?"＋":"空位":RoomCatalog.Names[id];
        button.Content=RoomCatalog.Position(position)+"   "+name;
        button.ToolTip=RoomCatalog.Position(position)+"   /   "+name+"    "+
            (proposed!=null?"选中房间后点击目的地":id<0?"选择房间图纸，建造前不扣齿轮":"点击查看，拖动可免费搬迁");
        button.IsEnabled=true;
        Mark(button,selected);
        if(!selected && id>=0 && SectionShown && section==position/2)button.Background=Ink("#E2F2EB");
        if(!selected && id<0)button.Foreground=Ink("#6B7781");
        if(id>=0 && id==swapStart)button.Background=Ink("#996126");
    }
    private void ChooseRoom(int cell)=>PickSlot(PanelSlot(cell));
    internal void BeginLayout()
    {
        if(mode!=6 || Estate.Rooms==0 || proposed!=null)return;
        inside=false;section=EstateView.Whole;
        proposed=Estate.Layout();swapStart=-1;byPurpose=false;
        if(room<0)room=proposed.First(id=>id>=0);
        SetMode(6);
    }
    private void UseHousePlan()
    {
        proposed=Estate.SuggestedLayout();
        byPurpose=true;swapStart=-1;RefreshView();World.FrameEstate();
    }
    internal void SwapRooms(int a,int b)
    {
        if(Estate.HasRoom(b))MoveRoom(a,Wing(b));
    }
    private void MoveRoom(int a,int slot)
    {
        if(proposed==null || !Estate.HasRoom(a) || slot is <0 or >5)return;
        int height=HouseHeight;
        int x=Wing(a);
        if(x!=slot)
        {
            (proposed[x],proposed[slot])=(proposed[slot],proposed[x]);
            byPurpose=false;
        }
        room=a;swapStart=-1;RefreshView();
        if(height!=HouseHeight)World.FrameEstate();
    }
    private void DiscardLayout(){proposed=null;swapStart=-1;}
    internal void FinishLayout(bool apply)
    {
        if(proposed==null)return;
        var plan=byPurpose?null:proposed;
        DiscardLayout();
        if(apply)
        {
            if(Previewing)sampleEstate.RoomOrder=plan;
            else host.ArrangeRooms(plan);
        }
        RefreshView();World.FrameEstate();GuidanceChanged?.Invoke();
    }

    // 房间只在同一个面板内互换，拖动过程不向系统剪贴板或其他应用传递数据。
    private int draggedRoom=-1,dropCell=-1;
    internal IEnumerable<Button> RoomButtons=>places.Take(6);
    private void RoomDrag(Button button,int cell)
    {
        if(cell>=6)return;
        Point origin=default;
        bool armed=false;
        button.PreviewMouseLeftButtonDown+=(_,e)=>{
            armed=mode==6 && !inside && Order[PanelSlot(cell)]>=0;
            if(armed)origin=e.GetPosition(this);
        };
        button.PreviewMouseLeftButtonUp+=(_,_)=>armed=false;
        button.PreviewMouseMove+=(_,e)=>{
            if(!armed || !button.IsMouseCaptured || e.LeftButton!=MouseButtonState.Pressed || mode!=6 || inside)return;
            var d=e.GetPosition(this)-origin;
            if(Math.Abs(d.X)<SystemParameters.MinimumHorizontalDragDistance && Math.Abs(d.Y)<SystemParameters.MinimumVerticalDragDistance)return;
            armed=false;
            if(!Mouse.Capture(this))return;
            draggedRoom=Order[PanelSlot(cell)];
            Cursor=Cursors.SizeAll;
            e.Handled=true;
        };
    }
    internal int DropTarget(Point p)
    {
        if(mode!=6 || inside)return -1;
        for(int i=0;i<6;i++)
        {
            var b=places[i];
            if(new Rect(b.TranslatePoint(new Point(),this),b.RenderSize).Contains(p))return i;
        }
        return -1;
    }
    private void MarkDrop(int cell)
    {
        if(dropCell==cell)return;
        if(dropCell>=0)RoomButton(places[dropCell],dropCell);
        dropCell=cell;
        if(cell<0)return;
        var b=places[cell];
        b.Background=Ink("#F8E5B8");b.Foreground=Ink("#694311");b.BorderBrush=Ink("#B78332");
    }
    private void StopRoomDrag()
    {
        if(draggedRoom<0)return;
        draggedRoom=-1;MarkDrop(-1);Cursor=null;
        if(IsMouseCaptured)ReleaseMouseCapture();
    }
    private void WatchRoomDrag()
    {
        LostMouseCapture+=(_,_)=>{if(!IsMouseCaptured)StopRoomDrag();};
        Unloaded+=(_,_)=>StopRoomDrag();
        PreviewMouseMove+=(_,e)=>{
            if(draggedRoom<0)return;
            if(e.LeftButton!=MouseButtonState.Pressed){StopRoomDrag();return;}
            MarkDrop(DropTarget(e.GetPosition(this)));e.Handled=true;
        };
        PreviewMouseLeftButtonUp+=(_,e)=>{
            if(draggedRoom<0)return;
            int from=draggedRoom,cell=DropTarget(e.GetPosition(this));
            StopRoomDrag();e.Handled=true;
            if(cell<0)return;
            int slot=PanelSlot(cell);
            if(Order[slot]==from)return;
            BeginLayout();MoveRoom(from,slot);
        };
    }
}
