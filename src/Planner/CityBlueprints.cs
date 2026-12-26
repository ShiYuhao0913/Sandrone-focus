using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace Atelier;

internal sealed partial class CityPage
{
    // 房间编号始终跟随装修。选中空位时单独记录坐标和图纸，只有按下建造才入账。
    private int vacant,design;
    private int SelectedSlot=>room<0?vacant:Wing(room);
    private int HouseHeight=>(Array.FindLastIndex(Order,id=>id>=0)+2)/2;
    private readonly UniformGrid blueprints=new(){Columns=2,Rows=3,Width=246,
        Margin=new(0,0,14,0),VerticalAlignment=VerticalAlignment.Center};
    internal readonly Button[] Designs=new Button[6];
    private void BuildDesignButtons()
    {
        for(int i=0;i<6;i++)
        {
            int id=i;
            var button=Designs[i]=ButtonOf("");
            button.FontSize=12;button.Padding=new(1);button.Margin=new(2);button.MinHeight=26;
            button.Click+=(_,_)=>{
                if(mode!=6 || room>=0 || proposed!=null || Estate.HasRoom(id))return;
                design=id;UpdateBlueprints();EstateStatus();
            };
            blueprints.Children.Add(button);
        }
    }
    private void UpdateBlueprints()
    {
        if(mode==6 && !Estate.HasRoom(room))room=Order[vacant];
        bool visible=mode==6 && room<0 && !inside && proposed==null;
        blueprints.Visibility=visible?Visibility.Visible:Visibility.Collapsed;
        if(!visible)return;
        if(Estate.HasRoom(design))design=Enumerable.Range(0,6).First(i=>!Estate.HasRoom(i));
        for(int i=0;i<6;i++)
        {
            var b=Designs[i];
            int slot=Wing(i);
            b.IsEnabled=slot<0;
            b.Content=RoomCatalog.Names[i]+(slot<0?$"  ·  {SpirePlan.KeyPrices[i]}":"  ✓");
            b.ToolTip=slot<0?$"在{RoomCatalog.Position(vacant)}建造{RoomCatalog.Names[i]}，需 {SpirePlan.KeyPrices[i]} 枚齿轮":
                $"已建在{RoomCatalog.Position(slot)}，可拖动房间名免费搬迁";
            ToolTipService.SetShowOnDisabled(b,true);
            Mark(b,i==design);
        }
    }
    private void PickSlot(int slot)
    {
        if(slot is <0 or >5 || inside)return;
        int id=Order[slot];
        if(id>=0){PickRoom(id,false);return;}
        if(proposed!=null)
        {
            if(swapStart>=0)MoveRoom(swapStart,slot);
            return;
        }
        room=-1;vacant=slot;
        if(expanded)Expand(false);
        if(!SectionShown || section>=0 && section!=slot/2 || Estate.Rooms>0 && slot/2>=HouseHeight && section<0)
            HouseView(slot/2);
        else {RefreshView();GuidanceChanged?.Invoke();}
    }
}
