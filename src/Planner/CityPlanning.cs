using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace Atelier;

internal sealed partial class CityPage
{
    // 预览的所有镜头共用同一份预留塔基的城区，切换镜头时不再增减地面建筑。
    private readonly Lazy<MetroMap> sampleMap=new(()=>MetroMap.Showcase(true));
    private MetroMap CurrentMap=>Previewing?sampleMap.Value:host.Town;
    private readonly TextBlock resources=Label(13,"#214662"),tileHint=Label(12,"#256956");
    private readonly Dictionary<int,Button> zoning=[];
    private readonly Button undo=ButtonOf("撤销"),turn=ButtonOf("朝南  R");
    private int chosen=-1,bearing;
    private readonly Button layers=Overlay("图层  ▴");
    private static readonly Dictionary<int,(string title,string legend)> overlays=new()
    {
        [0]=("普通视图",""),
        [1]=("铁轨接入","青色可直接接入轨道网  ·  橙色为断轨"),
        [6]=("取水位置","青色为距水岸两格内的空地"),
        [8]=("机械花园覆盖","青色为机械花园五格内  ·  橙色居住舱缺少机械花园"),
        [7]=("电车覆盖","青色为车站七格内  ·  橙色街区需要电车"),
        [9]=("调压覆盖","青色为调压站九格内  ·  橙色配重塔缺少服务")
    };
    private Button PlanningLayers()
    {
        var menu=new ContextMenu{Placement=PlacementMode.Top,PlacementTarget=layers};
        foreach(var (kind,info) in overlays)
        {
            var item=new MenuItem{Header=info.title,Tag=kind,IsCheckable=true,IsChecked=kind==0};
            item.Click+=(_,_)=>SetLayer(kind);menu.Items.Add(item);
        }
        layers.ContextMenu=menu;
        layers.Click+=(_,_)=>menu.IsOpen=true;
        layers.ToolTip="查看轨道网、取水位置和设施覆盖，选择普通视图可关闭";
        return layers;
    }
    internal void SetLayer(int kind)
    {
        World.SetLayer(kind);
        layers.Content=(kind==0?"图层":overlays[kind].title)+"  ▴";
        foreach(MenuItem item in layers.ContextMenu.Items)item.IsChecked=(int)item.Tag==kind;
        UpdateBadge();
    }
    private static readonly string[] ToolHints=[
        "框选拆除，用料原价退回。按 Esc 取消。","从金色码头向外拖动铺轨。陆地每格 1 枚，过水自动搭桥，每格 3 枚。",
        "居住舱提供人口，消耗 1 单位水电。五格内建机械花园可升二级。","交易台提供岗位，消耗 2 单位水电。有居民即可升级。",
        "齿轮车床提供岗位，消耗 3 单位水电。和居住舱配套可提高货运效率。","连通后提供 55 单位动力。缺电时优先建在已接通的轨道旁。",
        "选距水岸两格内的位置，连通后提供 62 单位供水。","车站消耗 2 单位水电。沿街开通电车，七格内的街区可升三级。",
        "机械花园改善五格内居住舱的居住条件，不消耗水电。","消耗 2 单位水电。九格内的配重塔可升二级。",
        "配重塔容纳居民和工作岗位，消耗 5 单位水电。可与调压站配套。"];
    private Border PlanningPanel()
    {
        var panel=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        var top=new DockPanel();
        foreach(var b in new[]{undo,turn})
        {
            DockPanel.SetDock(b,Dock.Right);b.MinHeight=24;b.Margin=new Thickness(5,0,0,0);
            b.FontSize=12;b.Padding=new Thickness(10,2,10,2);top.Children.Add(b);
        }
        resources.FontWeight=FontWeights.SemiBold;top.Children.Add(resources);
        panel.Children.Add(top);
        var tools=new UniformGrid{Rows=2,Columns=6,Margin=new Thickness(-2,3,-2,3)};
        foreach(int kind in new[]{1,2,3,4,5,6,7,8,9,10,-1,0})
        {
            var b=ButtonOf(kind<0?"查看地块":MetroMap.Names[kind]+(kind>0?"  ·  "+MetroMap.Prices[kind]:""));
            b.FontSize=12;b.MinHeight=27;b.Margin=new Thickness(2,2,2,2);b.Padding=new Thickness(1,2,1,2);
            b.ToolTip=kind<0?"移动鼠标检查每个地块的发展状态":ToolHints[kind];
            b.Click+=(_,_)=>ChooseTool(kind);
            zoning[kind]=b;tools.Children.Add(b);
        }
        panel.Children.Add(tools);
        panel.Children.Add(tileHint);
        undo.Click+=(_,_)=>{if(!Previewing)tileHint.Text=host.UndoPlan();};
        turn.Click+=(_,_)=>RotateBuilding();
        World.RotatePlan+=RotateBuilding;
        World.Hint+=hint=>{tileHint.Text=hint;tileHint.ToolTip=hint;};
        World.Drawn+=cells=>{
            if(Previewing || mode!=4 || chosen<0)return;
            host.Zone(cells,chosen,bearing,out var status);
            tileHint.Text=status;tileHint.ToolTip=status;
        };
        return Pane(panel);
    }
    private void RotateBuilding()
    {
        if(mode!=4||Previewing)return;
        bearing=(bearing+1)%4;
        turn.Content="朝"+"南东北西"[bearing]+"  R";
    }
    internal void ChooseTool(int kind)
    {
        chosen=kind;
        foreach(var (k,b) in zoning)
        {
            Mark(b,k==kind);
            b.IsEnabled=!Previewing || k<0;
        }
        World.EnablePlan(mode==4,Previewing?-1:kind);
        if(mode==4 && kind>=0 && !Previewing && World.ShowCityDecks)
        {
            // 施工按地面坐标投影，高架下方被遮住时不能盲画。
            World.ShowCityDecks=false;
            if(World.ActiveScene?.Estate.Overview==true)RefreshView();
            GuidanceChanged?.Invoke();
        }
        turn.IsEnabled=!Previewing && kind>=2;
        tileHint.Text=kind==-1?"移动鼠标查看每个地块的运营情况。右键拖动平移，滚轮缩放。":ToolHints[kind];
        tileHint.ToolTip=tileHint.Text;World.Focus();
    }
    private void UpdateBadge()
    {
        badge.ToolTip=null;
        if(mode>=5){EstateBadge();return;}
        if(!CurrentMap.Founded){badge.Text="河心岛   /   第一间工坊";return;}
        if(World.Bench is {} bench)
        {
            badge.Text=(Previewing?"预览  /  ":"")+MetroMap.Names[bench.Kind]+$"   ·   {bench.Level} 级   ·   {bench.State}";
            return;
        }
        if(mode==4 && World.Layer!=0)
        {
            badge.Text=(Previewing?"预览  /  ":"")+overlays[World.Layer].legend;
            return;
        }
        if(World.ShowCityDecks && HasStations && World.View is 5 or 6)
        {
            badge.Text=(Previewing?"预览   ·   ":"")+$"站台 {Estate.Decks.Count(d=>d>0)} 座   ·   工位 {Estate.Installed} 个   ·   轨桥 {Estate.Links} 条";
            badge.ToolTip="点击已建站台查看详情。相邻两座站台落成后自动接通轨桥。";
            return;
        }
        if(!Previewing && mode==4)
        {
            var m=CurrentMap;
            string? guide=m.Connections==0?"从金色码头向外拖动，架桥通往陆地":
                m.Offline>0?$"有 {m.Offline} 座未投用，移到感叹号上查看原因":
                m.Population==0?"在已接通的铁轨边建一座居住舱，迎接首批工匠":
                m.Used>=Math.Min(m.Power,m.Water)-2?m.Power<m.Water?"动力即将用尽，沿轨道建动力炉":"水源即将用尽，在岸边建水轮泵":
                !m.Cells.Any(c=>c.Kind==8)?"居住舱五格内建机械花园，积攒 12 枚齿轮后升级":
                !m.Cells.Any(c=>c.Kind==7)?"在轨道旁设电车站，解锁街区三级改造":null;
            if(guide!=null){badge.Text=guide;return;}
        }
        badge.Text=(Previewing?"预览  /  ":"")+(mode==4?
            $"{CurrentMap.RoadCount} 格轨道网  ·  {CurrentMap.Connections} 处接驳  ·  {CurrentMap.Offline} 座待接入":
            CityMap.Places[selected]+(levels[selected]>0?$"  ·  {levels[selected]} 级":"  ·  待建"));
    }
    private void UpdatePlanning()
    {
        var m=CurrentMap;
        undo.IsEnabled=host.CanUndo&&!Previewing;
        turn.IsEnabled=!Previewing&&chosen>=2;
        resources.Text=$"电 {m.Used}/{m.Power}   水 {m.Used}/{m.Water}   货运 +{m.TrafficBonus}%   "+
            (Previewing?"只读预览":$"补贴余 {host.FundLeft}   ·   可建 {Math.Max(0,host.Balance)+host.FundLeft} 枚");
        resources.ToolTip=$"已接通 {m.Connections} 处码头。已建 {m.Buildings} 座，{m.Offline} 座需接通铁轨或水电。"+ 
            "每满 12、45 点成长检查升级条件。按累计获得的齿轮计算，消费不影响成长。";
    }
}
