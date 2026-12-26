using System.Windows;

namespace Atelier;

internal sealed partial class CityPage
{
    private void EstateBadge()
    {
        string purpose=mode==5?$"{Floor+1}F   /   {SpirePlan.Bands[Floor]}    ·    {SpirePlan.Name(deck)}":
            inside?RoomCatalog.Names[room]+"    /    "+RoomCatalog.Items[room][fixture]:
            room<0?RoomCatalog.Position(vacant)+"   /   选择房间图纸":
            SectionShown?(section<0?"整栋剖面":"本层剖面")+"    /    "+RoomCatalog.Position(Wing(room))+"    "+RoomCatalog.Names[room]:
            "河畔私邸    /    点击窗户查看楼层";
        badge.Text=(Previewing?"竣工预览    ·    ":"")+purpose;
    }
    private void EstateStatus()
    {
        var data=Estate;
        bool open=mode==6 && !inside && data.HasRoom(room);
        string action="",lack="";
        int cost=0;
        stepTo.Visibility=Visibility.Collapsed;
        progress.Text=mode==6
            ?$"房间 {data.Rooms}/6  ·  家具 {data.Furniture.Count(n=>n>0)}/36  ·  典藏 {data.Furniture.Count(n=>n==3)}"
            :$"站台 {data.Decks.Count(d=>d>0)}/{SpirePlan.All.Length}  ·  投产 {data.Installed}  ·  轨桥 {data.Links}";
        if(proposed!=null)
        {
            estateTitle.Text=swapStart<0?"调整房间布局":"已选 · "+RoomCatalog.Names[swapStart];
            estateNotes.Text=swapStart<0?"拖动房间，或先点选要搬的房间":"点空位搬迁，点另一间互换";
            estateHint.Text=Previewing?"本次试排仅在预览中生效":byPurpose?"按用途分层，保存后生效":"家具和装潢随房间移动，不扣齿轮";
            estateHint.ToolTip=estateHint.Text;estateNotes.ToolTip=estateNotes.Text;
            stepTo.Visibility=Visibility.Visible;stepTo.Content="自动排布";
            commission.Content=Previewing?"试排":"保存";commission.IsEnabled=true;
            commission.ToolTip=estateHint.Text;
            return;
        }
        if(mode==5)
        {
            int stage=data.Decks[deck];
            int kind=SpirePlan.Kind(deck);
            var neighbours=SpirePlan.Neighbours(deck).ToArray();
            string links=string.Join("、",neighbours.Select(n=>SpirePlan.Code(n)+(data.Decks[n]>0?" ✓":"")));
            estateTitle.Text=SpirePlan.Name(deck)+"    "+new[]{"待建","已通梯","已投产","已精修"}[stage];
            estateNotes.Text=SpirePlan.Use[kind];
            estateNotes.ToolTip=$"与 {links} 对接，两端站台建好后自动通车。两端都投产后提升货运效率。\n当前水运 +{data.Bonus(0)}% · 铁路 +{data.Bonus(1)}% · 航空 +{data.Bonus(2)}%";
            cost=SpirePlan.Cost(deck,stage);
            if(stage<3 && !Previewing)lack=host.BlockedDeck(deck);
            action=new[]{"架设升降台","建造工位","精修工位","全部完成"}[stage];
            estateHint.Text=lack!=""?lack:"接驳   "+links;
            if(lack!="" || SpirePlan.Heights[deck%SpirePlan.Columns]>1)
            {
                stepTo.Visibility=Visibility.Visible;
                stepTo.Content=lack!=""?deck<SpirePlan.Columns?"看地块":"去下层":
                    Floor+1==SpirePlan.Heights[deck%SpirePlan.Columns]?"回底层":"看上层";
            }
            if(stage==0 && lack=="" && !Previewing)estateHint.Text="建好两端即通车   ·   "+links;
        }
        else if(!inside)
        {
            estateTitle.Text=RoomCatalog.Position(SelectedSlot)+"   /   "+RoomCatalog.Names[open?room:design];
            if(open)
            {
                estateNotes.Text=data.Rooms==6?"可拖动房间名跨层调换":"选空位扩建，拖动房间可搬迁";
                estateNotes.ToolTip=estateNotes.Text;
                estateHint.Text=$"已布置 {data.Furniture.Skip(room*6).Take(6).Count(i=>i>0)} / 6 件家具";
                stepTo.Content="调整布局";stepTo.Visibility=Visibility.Visible;
            }
            else
            {
                cost=SpirePlan.KeyPrices[design];action="建造"+RoomCatalog.Names[design];
                estateNotes.Text="主陈设   ·   "+RoomCatalog.Items[design][0];
                estateNotes.ToolTip=string.Join("、",RoomCatalog.Items[design]);
                estateHint.Text=host.Balance<cost?$"还差 {cost-host.Balance} 枚齿轮":!host.Data.Founded?"同时免费建立河心岛工坊":
                    vacant>=2?"承重架和升降梯随房间建成":"建成后可免费搬迁";
            }
        }
        else
        {
            int item=room*6+fixture,level=data.Furniture[item];
            estateTitle.Text=RoomCatalog.Items[room][fixture]+"    /    "+new[]{"空位","初制","精作","典藏"}[level];
            estateNotes.Text=new[]{"「总得有个安静的地方收起发条。」","「图纸摊平。齿距可不能差一线。」","「别碰那根管子。先看仪表。」","「留声机该上弦了。听一曲？」","「你的杯子在这边。茶还温着。」","「第三排，左手边的手稿。」"}[room];
            estateNotes.ToolTip=estateNotes.Text;
            estateHint.Text=$"本室工序  {data.Furniture.Skip(room*6).Take(6).Sum()} / 18    ·    点击家具选中";
            cost=SpirePlan.ItemCost(item,level);
            action=new[]{"安放","精作","升级典藏","全部完成"}[level];
        }
        estateHint.ToolTip=estateHint.Text;
        commission.IsEnabled=open || !Previewing && lack=="" && cost>0 && host.Balance>=cost;
        commission.Content=open?"进入布置  ›":Previewing?"仅供预览":cost==0?action:lack!=""?$"待解锁  ·  {cost}":
            host.Balance<cost?$"{action}  {Math.Max(0,host.Balance)}/{cost}":$"{action}  ·  {cost}";
        commission.ToolTip=open?"进入三维室内":Previewing?"展示模式不会扣除齿轮":cost==0?action:lack!=""?lack:$"{action}需要 {cost} 枚齿轮";
        System.Windows.Controls.ToolTipService.SetShowOnDisabled(commission,true);
    }
}
