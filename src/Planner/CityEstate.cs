using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Atelier;

internal sealed partial class CityPage
{
    private EstateData sampleEstate=EstateData.Exhibition();
    private EstateData Estate=>Previewing?sampleEstate:host.Data.Estate;
    private readonly Button[] districts=new Button[3],sections=new Button[3],storeys=new Button[6],places=new Button[12];
    private readonly Button frameCity=Overlay("复位"),lookDown=Overlay("俯视"),
        detailView=Overlay("近看"),commission=ButtonOf("施工"),stepTo=ButtonOf("上一层");
    private readonly TextBlock estateTitle=Label(16,"#173E58"),estateHint=Label(12,"#85602F"),estateNotes=Label(12,"#296D65");
    private readonly UniformGrid choices=new(){Columns=6,Rows=2,Margin=new(-2,0,-2,0)};
    private readonly UniformGrid levelsBar=new(){Columns=6,Rows=1,Margin=new(-2,0,-2,5)};
    private readonly StackPanel projectTools=Row();
    private FrameworkElement groundPanel=null!,estatePanel=null!;
    private int deck,cut,room=-1,fixture;
    private (int deck,int cut,int room,int item,bool inside,int plot,int section,int vacant,int design) beforePreview;
    private readonly Button palette=Overlay("换装潢  ▾");
    private bool inside;
    internal event Action? GuidanceChanged;
    private int Floor=>deck/SpirePlan.Columns;
    public string Gestures=>Following?"拖动环视   ·   滚轮调节距离   ·   双击回正   ·   Esc 返回沙盘":
        mode==5?"点击站台或编号   ·   双击近看   ·   Page Up / Down 换层   ·   Esc 恢复全部楼层   ·   滚轮缩放":
        inside?"点击陈设或空位   ·   双击近看   ·   右键平移   ·   Esc 返回剖面":
        proposed!=null?"先选房间，再选空位或另一间房   ·   可跨层拖放   ·   Esc 取消":
        mode==6 && room<0?"先选楼层和东西翼，再选房间图纸   ·   点击建造才扣除齿轮":
        SectionShown?"双击房间布置家具   ·   拖动下方房间名换位   ·   Page Up / Down 换层   ·   Esc 返回":
        mode==6?"点击窗户查看该层   ·   选择「整栋剖面」查看全部房间   ·   滚轮缩放   ·   Home 复位":
        World.ShowCityDecks && HasStations?"点击高架或编号近看   ·   右键平移   ·   滚轮缩放   ·   选择地面施工工具会收起高架":
        "左键旋转或施工   ·   右键平移   ·   滚轮缩放   ·   Q / E 转向   ·   Esc 取消拖画   ·   双击地标近看";
    private EstateView Filter()=>mode switch{
        5=>new(Estate,true,Floor,cut),
        6=>new(Estate,false,room:inside?room:-1,manor:true,section:inside?EstateView.Outside:section,arrangement:proposed),
        _=>new(Estate,false,overview:World.ShowCityDecks)};
    private FrameworkElement DistrictSwitch()
    {
        var row=Row();row.Margin=new(10,0,0,0);
        for(int i=0;i<3;i++)
        {
            int region=i;
            var b=districts[i]=ButtonOf(new[]{"全城","高架","私邸"}[i]);
            b.Margin=new(2,0,0,0);b.Padding=new(9,2,9,2);b.MinHeight=29;
            b.ToolTip=i==0?"查看全图、地标、轨道和已建高架":i==1?"沿承重塔建造六层垂直城区":"进入桑多涅的家，布置房间";
            b.Click+=(_,_)=>{
                if(region==0){OpenMap();return;}
                if(region==2 && mode==6){DiscardLayout();inside=false;section=EstateView.Outside;}
                SetMode(region==1?5:6);
            };
            row.Children.Add(b);
        }
        return row;
    }
    private FrameworkElement SectionTools()
    {
        projectTools.VerticalAlignment=VerticalAlignment.Top;
        projectTools.HorizontalAlignment=HorizontalAlignment.Left;
        overviewButton.Click+=(_,_)=>OpenMap();
        overviewButton.ToolTip="回到全图，查看地面和已建成的高架";
        projectTools.Children.Add(overviewButton);
        views[6].ToolTip="显示整张地图和已建高架，暂停地块施工";
        deckLayer.Click+=(_,_)=>ToggleDeckLayer();
        for(int i=0;i<3;i++)
        {
            int value=i;
            var b=sections[i]=Overlay(new[]{"全部楼层","截到本层","只看本层"}[i]);
            b.Click+=(_,_)=>Slice(Floor,value);
            projectTools.Children.Add(b);
        }
        HouseTabs();
        foreach(var b in new[]{frameCity,lookDown,detailView})projectTools.Children.Add(b);
        var menu=new ContextMenu{Placement=PlacementMode.Bottom,PlacementTarget=palette};
        string[] colors=["蔷薇酒红","蓝釉珐琅","孔雀石绿","鸢尾紫","庭院松绿","墨蓝天鹅绒"];
        for(int i=0;i<colors.Length;i++)
        {
            int style=i;
            var item=new MenuItem{Header=colors[i],IsCheckable=true,
                Icon=new Border{Width=14,Height=14,CornerRadius=new(4),Background=Ink(Residence.Sample(i))}};
            item.Click+=(_,_)=>SetFinish(style);
            menu.Items.Add(item);
        }
        palette.ContextMenu=menu;
        palette.Click+=(_,_)=>{
            for(int i=0;i<6;i++)((MenuItem)menu.Items[i]).IsChecked=World.ActiveScene?.Estate.Finish==i;
            menu.IsOpen=true;
        };
        projectTools.Children.Add(palette);
        frameCity.Click+=(_,_)=>World.FrameEstate();
        lookDown.Click+=(_,_)=>World.FrameEstate(true);
        detailView.Click+=(_,_)=>World.InspectEstate(inside?500+fixture:100+deck);
        return projectTools;
    }
    private FrameworkElement EstatePanel()
    {
        var grid=new Grid();
        grid.ColumnDefinitions.Add(new());
        grid.ColumnDefinitions.Add(new(){Width=GridLength.Auto});
        grid.ColumnDefinitions.Add(new(){Width=new(221)});
        var matrix=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new(0,0,16,0)};
        matrix.Children.Add(levelsBar);matrix.Children.Add(choices);
        grid.Children.Add(matrix);
        Grid.SetColumn(blueprints,1);grid.Children.Add(blueprints);
        BuildDesignButtons();
        for(int i=0;i<6;i++)
        {
            int floor=i;
            var b=storeys[i]=ButtonOf($"{i+1}F");
            b.Margin=new(2,0,2,0);b.Padding=new(1);b.MinHeight=25;
            b.Click+=(_,_)=>Slice(floor,cut==0?1:cut);levelsBar.Children.Add(b);
        }
        for(int i=0;i<12;i++)
        {
            int cell=i;
            var b=places[i]=ButtonOf("");
            b.FontSize=12;b.Margin=new(2);b.Padding=new(1,2,1,2);b.MinHeight=29;
            b.Click+=(_,_)=>ChoosePlace(cell);RoomDrag(b,cell);
            choices.Children.Add(b);
        }
        var notes=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        WatchRoomDrag();
        estateTitle.FontWeight=FontWeights.SemiBold;
        estateNotes.Margin=new(0,3,0,3);
        estateHint.Margin=new(0,0,0,6);
        foreach(var line in new[]{estateTitle,estateNotes,estateHint})notes.Children.Add(line);
        var actions=new DockPanel();
        stepTo.Padding=new(7,2,7,2);stepTo.Margin=new(0,0,5,0);stepTo.MinHeight=31;
        commission.SetResourceReference(StyleProperty,"Primary");commission.Padding=new(5,3,5,3);commission.MinHeight=32;
        actions.Children.Add(cancelPlan);actions.Children.Add(stepTo);actions.Children.Add(commission);
        stepTo.Click+=(_,_)=>FollowDependency();commission.Click+=(_,_)=>DoWork();
        notes.Children.Add(actions);Grid.SetColumn(notes,2);grid.Children.Add(notes);
        estatePanel=Pane(grid);estatePanel.Margin=new(0,7,0,0);
        return estatePanel;
    }
    private void DistrictTools()
    {
        UpdateBlueprints();
        Visibility Show(bool value)=>value?Visibility.Visible:Visibility.Collapsed;
        groundPanel.Visibility=Show(mode<5);estatePanel.Visibility=projectTools.Visibility=Show(mode>=5);
        overviewButton.Visibility=Show(mode==5);
        for(int i=0;i<3;i++)
        {
            Mark(districts[i],i==(mode==5?1:mode==6?2:0));
            districts[i].IsEnabled=i!=1 || CurrentMap.Founded;
            sections[i].Visibility=Show(mode==5);
            sections[i].Background=Ink(cut==i?"#F5E5BF":"#E01A3349");
            sections[i].Foreground=Ink(cut==i?"#493817":"#FEF3DB");
        }
        foreach(var b in views)if(b!=views[4])b.Visibility=Show(mode<5);
        HouseTools();detailView.Visibility=Show(inside || mode==5);
        palette.Visibility=Show(inside);
        levelsBar.Visibility=Show(mode==5);
        if(mode<5)return;
        choices.Columns=mode==5?6:inside?3:2;
        choices.Rows=mode==6 && !inside?3:2;
        for(int i=0;i<6;i++)
        {
            var b=storeys[i];
            Mark(b,Floor==i);
            var count=SpirePlan.All.Count(id=>id/SpirePlan.Columns==i && Estate.Decks[id]>0);
            b.Content=$"{i+1}F  {count}/{SpirePlan.Heights.Count(h=>h>i)}";
            b.ToolTip=SpirePlan.Bands[i]+" · 已建站台 / 总站台，Page Up、Page Down 切换";
        }
        for(int i=0;i<places.Length;i++)
        {
            var b=places[i];
            b.MinHeight=mode==5?29:inside?34:26;
            int id=Floor*SpirePlan.Columns+i;
            b.Visibility=Show(mode==5 || i<6);
            if(mode==5)
            {
                bool ok=SpirePlan.Exists(id);
                b.IsEnabled=ok;
                b.Content=ok?SpirePlan.Code(id)+"  "+new[]{"＋","Ⅰ","Ⅱ","Ⅲ"}[Estate.Decks[id]]:"—";
                b.ToolTip=ok?SpirePlan.Name(id)+" · "+SpirePlan.Use[SpirePlan.Kind(id)]:"此塔已收顶";
                Mark(b,id==deck);
                if(ok && id!=deck && Estate.Decks[id]>0)b.Background=Ink("#DBEFE7");
            }
            else if(i<6 && !inside)RoomButton(b,i);
            else if(i<6)
            {
                b.IsEnabled=true;
                int grade=Estate.Furniture[room*6+i];
                b.Content=RoomCatalog.Items[room][i]+new[]{" ＋"," Ⅰ"," Ⅱ"," Ⅲ"}[grade];
                b.ToolTip=RoomCatalog.Items[room][i];
                Mark(b,i==fixture);
            }
        }
    }
    internal void HandleFollowKey(KeyEventArgs e)
    {
        if(World.IsMouseCaptured || destinations.IsDropDownOpen || Keyboard.Modifiers!=ModifierKeys.None)return;
        if(e.Key==Key.G || Following && e.Key==Key.Escape)
        {
            if(!e.IsRepeat)ToggleFollow();
            e.Handled=true;
        }
    }
    private void OnCityKey(object sender,KeyEventArgs e)
    {
        HandleFollowKey(e);
        if(e.Handled || Following)return;
        if(World.IsMouseCaptured)return;
        if(e.Key==Key.Escape && draggedRoom>=0)StopRoomDrag();
        else if(e.Key==Key.Escape && expanded)Expand(false);
        else if(e.Key==Key.Escape && proposed!=null)FinishLayout(false);
        else if(e.Key==Key.Escape && inside)LeaveRoom();
        else if(e.Key==Key.Escape && SectionShown)HouseView(section>=0?EstateView.Whole:EstateView.Outside);
        else if(mode==6 && proposed==null && e.Key is Key.PageUp or Key.PageDown)
            HouseView(Math.Clamp((section>=0?section:SelectedSlot/2)+(e.Key==Key.PageUp?1:-1),0,2));
        else if(e.Key==Key.Escape && mode==5 && cut!=0)Slice(Floor,0);
        else if(mode==5 && e.Key is Key.PageUp or Key.PageDown)
            Slice(Math.Clamp(Floor+(e.Key==Key.PageUp?1:-1),0,SpirePlan.Floors-1),cut==0?1:cut);
        else return;
        e.Handled=true;
    }
    internal void Slice(int floor,int section)
    {
        if(mode!=5 || floor is <0 or >=SpirePlan.Floors || section is <0 or >2)return;
        cut=section;
        int i=floor*SpirePlan.Columns+deck%SpirePlan.Columns;
        deck=SpirePlan.Exists(i)?i:SpirePlan.All.First(n=>n/SpirePlan.Columns==floor);
        RefreshView();World.FrameEstate();
    }
    private void ChoosePlace(int cell)
    {
        if(mode==5)
        {
            bool repeat=deck==Floor*SpirePlan.Columns+cell;
            SelectEstate(100+Floor*SpirePlan.Columns+cell);
            if(repeat)World.InspectEstate(100+deck);
        }
        else if(inside)SelectEstate(500+cell);
        else ChooseRoom(cell);
    }
    private void SelectEstate(int token)
    {
        if(token is >=800 and <806 && !inside)PickSlot(token-800);
        else if(token is >=400 and <406 && !inside)PickRoom(token-400,false);
        else if(token is >=700 and <706 && SectionShown)PickRoom(token-700,true);
        else if(token==406)HouseView(EstateView.Whole);
        else if(token is >=610 and <=612 && SectionShown)HouseView(token-610);
        else if(mode==6 && inside && token is >=500 and <506)
        {
            fixture=token-500;RefreshView();
        }
        else if(mode<5 && World.ActiveScene?.Estate is {Overview:true} snapshot && snapshot.Stage(token-100)>0)
        {
            // 切入指定站台时解除上次的剖切，避免命中的楼层被旧切面隐藏。
            deck=token-100;cut=0;SetMode(5);World.InspectEstate(token);
        }
        else if(mode==5 && SpirePlan.Exists(token-100))
        {
            deck=token-100;RefreshView();
        }
    }
    internal void LeaveRoom()
    {
        inside=false;SetMode(6);
    }
    internal void SetFinish(int style)
    {
        if(!inside || style is <0 or >=6)return;
        if(Previewing){sampleEstate.Finishes[room]=style;RefreshView();}
        else host.Decorate(room,style);
    }
    internal Button ProjectAction=>commission;
    internal Button RoomStep=>stepTo;
    private void FollowDependency()
    {
        if(proposed!=null){UseHousePlan();return;}
        if(mode==6)
        {
            BeginLayout();
            return;
        }
        if(deck>=SpirePlan.Columns && Estate.Decks[deck-SpirePlan.Columns]<2)
        {
            Slice(Floor-1,1);World.InspectEstate(100+deck);return;
        }
        if(!Previewing && Estate.Decks[deck]==0 && host.BlockedDeck(deck)!="")
        {
            SetMode(4);ChooseTool(-1);World.LocateBase(deck);return;
        }
        int column=deck%SpirePlan.Columns;
        int next=(Floor+1)%SpirePlan.Heights[column];
        Slice(next,1);World.InspectEstate(100+deck);
    }
    private void DoWork()
    {
        if(proposed!=null){FinishLayout(true);return;}
        if(mode==6 && !inside && Estate.HasRoom(room)){PickRoom(room,true);return;}
        if(Previewing)return;
        if(mode==5)host.RaiseDeck(deck);
        else if(inside)host.Furnish(room,fixture);
        else
        {
            int id=design;
            if(host.OpenRoom(id,vacant))PickRoom(id,true);
        }
    }
}
