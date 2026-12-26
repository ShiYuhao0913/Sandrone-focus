using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Atelier;

internal sealed partial class CityPage:UserControl
{
    private static readonly string[][] Drawings=[
        ["主传动轴","精密切齿机","双联飞轮","工坊全速运转"],
        ["第一声钟鸣","报时机芯","星芒表盘","全城同步报时"],
        ["玻璃穹顶","恒温管网","自动灌溉","常青花园"],
        ["跨河桥","蒸汽机车","夜行专列","环城线通车"],
        ["观星台","黄铜镜筒","天球仪","群星图谱"],
        ["系泊塔","巡航飞艇","远航舰队","云端航线"]
    ];
    private static readonly string[][] Dialogue=[
        ["","人偶不需要休息，但给它上发条的人需要。给你留的茶，别放凉了。","这批齿的误差小得多了。下一组飞轮，敢不敢试试双联？","听见了？所有齿轮只有一个节拍。这样的声音，值得多听一会儿。"],
        ["我想给这座城装一颗心脏。你管好手边的几分钟，剩下的交给我。","听见那一声没有？从今天起，整条街都照你的怀表开工。","快了半拍？把擒纵轮拿来。我的钟楼可不准有这种误差。","分秒不差。好吧，钟楼上那块铭牌，刻你的名字。"],
        ["人偶送来的花总在半路冻坏。给它们造一座不会落雪的花园吧。","玻璃上结霜了。把工坊的余热引过来，正好试试新管路。","恒温做到了。浇水这件小事，就让人偶自己学吧。","它学会把第一朵花留给你了。哼，我可没写过这样的指令。"],
        ["给河对岸送零件还得靠人偶涉水？把桥架起来，图纸在这里。","桥墩受得住。现在，缺一台能把整车黄铜拖上坡的机车。","最后一班车总要等你收工。给车厢添几盏灯吧。","把车票收好。今晚允许你坐在驾驶室，陪我绕城一周。"],
        ["钟表偶尔也要向星星校时。这里视野最好，就在这儿动工。","底座足够稳了。替我扶住镜架，小心镜片。","再接一组差动齿轮，黄铜也能描出星辰的轨迹。","那颗星星的名字？你来取。我只负责把它记在图上。"],
        ["风向正好。你不会以为我画的这座城只能从地上看吧？","系泊塔完工。把那台轻量引擎抬来，今天试飞。","一艘飞艇可带不走全部人偶。再造两艘，如何？","从云上往下看，每一盏灯都和你有关。这次，的确做得漂亮。"]
    ];
    private static readonly string[] Benefits=[
        "工坊每升一级，三条货运线效率提高 4%。",
        "每级为全城货运校时，三条线路效率提高 3%。",
        "每级充实温室货源，驳船效率提高 7%。",
        "一级开放铁路货运，之后每级效率提高 10%。",
        "每级为陆空导航，铁路与飞艇效率提高 4%。",
        "一级开放空中货运，之后每级效率提高 10%。"];
    private readonly PlannerHost host;
    internal readonly CityViewport World;
    internal Button FoundationButton=>build;
    internal bool CanFound=>!Previewing && !host.Data.Founded && pages[0].Visibility==Visibility.Visible && build.IsEnabled;
    private readonly Button[] sites=new Button[6],views=new Button[7],modes=new Button[5];
    private readonly TextBlock planning=Label(13,"#3D665F");
    private readonly Button apply=ButtonOf("保存布局"),cancel=ButtonOf("撤销调整"),reset=ButtonOf("恢复初始位置");
    private int[]? draft;
    private int first=-1;
    private readonly Button preview=ButtonOf("竣工预览"),build=ButtonOf("建造"),go=ButtonOf("去专注  ›");
    private readonly Button daylight=Overlay("夜景"),pause=Overlay("停转"),wide=Overlay("展开");
    private readonly Button tour=Overlay("巡看工位");
    private readonly TextBlock progress=Label(13,"#526678"),wallet=Label(14,"#956426"),drawing=Label(16,"#25455D"),
        fee=Label(13,"#885925"),story=Label(13,"#54493E"),status=Label(12,"#396E68");
    private readonly TextBlock badge=Label(12,"#FFF0CB");
    private readonly FrameworkElement[] pages=new FrameworkElement[5];
    private readonly Button[] chooseParts=new Button[2],routes=new Button[3];
    private readonly TextBlock[] partNames=new TextBlock[2],bonuses=new TextBlock[2],lanes=new TextBlock[3],loads=new TextBlock[3];
    private readonly ProgressBar[] cargo=new ProgressBar[3];
    private readonly ProgressBar meter=Bar();
    private readonly UniformGrid strip=new(){Rows=1,Columns=6,Margin=new Thickness(-3,8,-3,8)};
    private readonly Grid operations=new(){MinHeight=116};
    private readonly CityViewport miniature;
    private bool night,expanded;
    public bool Previewing {get;private set;}
    private int selected,mode;
    private int[] levels=new int[6],parts=new int[6];
    private static Brush Ink(string hex)=>(Brush)new BrushConverter().ConvertFromString(hex)!;
    private static TextBlock Label(double size,string ink)=>new(){FontSize=size,Foreground=Ink(ink),VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};
    private static ProgressBar Bar()=>new(){Maximum=1,Height=5,BorderThickness=new Thickness(0),Background=Ink("#E9E2D5"),Foreground=Ink("#BC8746")};
    private static Button ButtonOf(string title)=>new(){Content=title,MinHeight=32,Padding=new Thickness(11,4,11,4),FontSize=13};
    private static Button Overlay(string title)=>new(){Content=title,MinHeight=28,FontSize=12,Padding=new Thickness(11,3,11,3),
        Background=Ink("#E01A3349"),Foreground=Ink("#F5F4E6"),Margin=new Thickness(2,0,2,0),BorderBrush=Ink("#446FA4B8")};
    private static void Mark(Button b,bool selected)
    {
        b.Background=Ink(selected?"#234866":"#FFFDF9");b.Foreground=Ink(selected?"#FFFFFF":"#244767");
        b.BorderBrush=Ink(selected?"#234866":"#DEDAD2");
    }
    private static StackPanel Row()=>new(){Orientation=Orientation.Horizontal,Margin=new Thickness(11)};
    private static Border Pane(UIElement child)=>new(){Background=Ink("#FFFEFB"),BorderBrush=Ink("#E1DCCE"),
        Padding=new Thickness(15,9,15,9),CornerRadius=new CornerRadius(12),BorderThickness=new Thickness(1),Child=child};
    public CityPage(PlannerHost host,bool animate,CityViewport miniature,Action home,Action speak,Action album)
    {
        this.host=host;this.miniature=miniature;
        HorizontalContentAlignment=HorizontalAlignment.Stretch;
        VerticalContentAlignment=VerticalAlignment.Stretch;
        selected=!host.Data.Founded?0:host.Data.Target>=0?host.Data.Target:1;
        var grid=new Grid();
        foreach(var h in new[]{GridLength.Auto,new GridLength(1,GridUnitType.Star),GridLength.Auto,GridLength.Auto})
            grid.RowDefinitions.Add(new RowDefinition{Height=h});
        var header=new DockPanel{Margin=new Thickness(1,0,0,9)};
        var title=Label(22,"#203F5C");title.Text="发条工坊";title.FontWeight=FontWeights.Bold;
        var brief=ButtonOf("工坊留言");
        brief.SetResourceReference(StyleProperty,"Link");brief.ToolTip=Lines.Words[41];
        brief.Click+=(_,_)=>speak();
        var collection=ButtonOf("街区图册");
        collection.Click+=(_,_)=>album();go.Click+=(_,_)=>home();
        preview.ToolTip="查看全部建筑和装配件。展示期间不扣齿轮，不会改动存档。";
        preview.Click+=(_,_)=>TogglePreview();
        foreach(var item in new FrameworkElement[]{go,collection,preview,brief,wallet})
        {
            item.Margin=new Thickness(7,0,0,0);DockPanel.SetDock(item,Dock.Right);header.Children.Add(item);
        }
        header.Children.Add(title);header.Children.Add(DistrictSwitch());
        progress.Margin=new Thickness(12,0,0,0);
        header.SizeChanged+=(_,_)=>progress.Visibility=header.ActualWidth<980?Visibility.Collapsed:Visibility.Visible;
        header.Children.Add(progress);grid.Children.Add(header);

        var stage=new Grid{ClipToBounds=true};
        World=new(animate);World.Picked+=Select;World.ViewChanged+=CameraChanged;stage.Children.Add(World);
        var camera=Row();camera.VerticalAlignment=VerticalAlignment.Top;camera.HorizontalAlignment=HorizontalAlignment.Left;
        string[] titles=["城心","俯瞰","跟车","随艇","近看","城区","全图"];
        foreach(int i in new[]{5,6,0,1,2,3})
        {
            int index=i;var button=views[i]=Overlay(titles[i]);camera.Children.Add(button);
            button.Click+=(_,_)=>{if(index is 2 or 3 && mode==4)SetMode(0);World.SetView(index);};
        }
        stage.Children.Add(camera);
        stage.Children.Add(SectionTools());
        var controls=Row();controls.VerticalAlignment=VerticalAlignment.Top;controls.HorizontalAlignment=HorizontalAlignment.Right;
        daylight.Click+=(_,_)=>ToggleLight();pause.Click+=(_,_)=>World.PauseMotion();
        wide.Click+=(_,_)=>Expand(!expanded);
        controls.Children.Add(followButton);controls.Children.Add(daylight);controls.Children.Add(pause);controls.Children.Add(wide);
        stage.Children.Add(controls);
        var detail=Row();detail.VerticalAlignment=VerticalAlignment.Bottom;detail.HorizontalAlignment=HorizontalAlignment.Left;
        detail.Children.Add(new Border{Background=Ink("#DF163247"),Padding=new Thickness(12,5,12,5),CornerRadius=new CornerRadius(8),Child=badge});
        var inspect=views[4]=Overlay("近看  ›");inspect.Click+=(_,_)=>World.Inspect(selected);detail.Children.Add(inspect);
        stage.Children.Add(detail);
        var zoom=Row();zoom.VerticalAlignment=VerticalAlignment.Bottom;zoom.HorizontalAlignment=HorizontalAlignment.Right;
        var minus=Overlay("−");minus.ToolTip="缩小";minus.Click+=(_,_)=>World.Magnify(1/1.23);
        var plus=Overlay("＋");plus.ToolTip="放大";plus.Click+=(_,_)=>World.Magnify(1.23);
        tour.ToolTip="逐个近看不同机械。也可以双击任一工位。";
        tour.Click+=(_,_)=>{if(mode==4)ChooseTool(-1);World.VisitBench();};
        zoom.Children.Add(deckLayer);zoom.Children.Add(tour);zoom.Children.Add(PlanningLayers());zoom.Children.Add(minus);zoom.Children.Add(plus);stage.Children.Add(zoom);
        Grid.SetRow(stage,1);grid.Children.Add(stage);
        for(int i=0;i<6;i++)
        {
            int index=i;
            var item=sites[i]=ButtonOf("");item.Margin=new Thickness(3,0,3,0);item.Padding=new Thickness(1,4,1,4);item.MinHeight=34;
            item.Click+=(_,_)=>Select(index);strip.Children.Add(item);
        }
        Grid.SetRow(strip,2);grid.Children.Add(strip);
        var dock=new DockPanel();
        var nav=new UniformGrid{Columns=1,Rows=5,Width=72,Margin=new Thickness(0,0,8,0)};
        foreach(int i in new[]{4,0,1,2,3})
        {
            int index=i;
            var b=modes[i]=ButtonOf(new[]{"营造","装配","调度","布局","城建"}[i]);b.Margin=new Thickness(0,1,0,1);
            b.MinHeight=25;b.Padding=new Thickness(8,1,8,1);
            b.Click+=(_,_)=>SetMode(index);nav.Children.Add(b);
        }
        dock.Children.Add(nav);
        var right=new Grid();
        pages[0]=Construction();pages[1]=Assembly();pages[2]=DispatchPanel();
        pages[3]=LayoutPanel();
        pages[4]=PlanningPanel();
        foreach(var page in pages)right.Children.Add(page);
        dock.Children.Add(right);operations.Children.Add(dock);
        groundPanel=dock;
        operations.Children.Add(EstatePanel());
        Grid.SetRow(operations,3);grid.Children.Add(operations);Content=grid;
        SetupResident(grid,animate);
        PreviewKeyDown+=OnCityKey;
        if(animate&&!SystemParameters.ClientAreaAnimation)World.PauseMotion();
        SetMode(!HasStations && Estate.Rooms>0?6:0);
        if(HasStations)World.SetView(6);
        else if(mode==0 && host.Data.Lots.Count>0)World.SetView(5);
    }
    private Border Construction()
    {
        var info=new Grid();
        info.ColumnDefinitions.Add(new ColumnDefinition());
        info.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(213)});
        var notes=new StackPanel{Margin=new Thickness(0,0,16,0),VerticalAlignment=VerticalAlignment.Center};
        drawing.FontWeight=FontWeights.SemiBold;
        story.TextWrapping=TextWrapping.Wrap;story.LineHeight=20;story.Margin=new Thickness(0,5,0,4);
        notes.Children.Add(drawing);notes.Children.Add(story);notes.Children.Add(status);info.Children.Add(notes);
        var controls=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        controls.Children.Add(fee);meter.Margin=new Thickness(0,7,0,9);controls.Children.Add(meter);
        build.SetResourceReference(StyleProperty,"Primary");build.Padding=new Thickness(6,5,6,5);
        build.MinHeight=36;build.Click+=(_,_)=>{
            if(Previewing)return;
            if(!host.Data.Founded){host.Found();SetMode(4);ChooseTool(1);}
            else host.Commission(selected);
        };
        controls.Children.Add(build);Grid.SetColumn(controls,1);info.Children.Add(controls);
        return Pane(info);
    }
    private UniformGrid Assembly()
    {
        var options=new UniformGrid{Columns=2,Rows=1};
        for(int i=0;i<2;i++)
        {
            int n=i;
            var content=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            partNames[i]=Label(15,"#234665");partNames[i].FontWeight=FontWeights.SemiBold;
            bonuses[i]=Label(12,"#487068");bonuses[i].Margin=new Thickness(0,4,0,7);
            var button=chooseParts[i]=ButtonOf("");
            button.Click+=(_,_)=>{if(!Previewing)host.Install(selected*2+n);};
            content.Children.Add(partNames[i]);content.Children.Add(bonuses[i]);content.Children.Add(button);
            var frame=Pane(content);frame.Margin=new Thickness(i*5,0,0,0);options.Children.Add(frame);
        }
        return options;
    }
    private UniformGrid DispatchPanel()
    {
        var options=new UniformGrid{Columns=3,Rows=1};
        for(int i=0;i<3;i++)
        {
            int n=i;
            var content=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            lanes[i]=Label(14,"#244F65");lanes[i].FontWeight=FontWeights.SemiBold;
            loads[i]=Label(12,"#476A69");loads[i].Margin=new Thickness(0,5,0,0);
            cargo[i]=Bar();cargo[i].Margin=new Thickness(0,6,0,7);
            var button=routes[i]=ButtonOf("");
            button.Click+=(_,_)=>{
                if(Previewing)return;
                if(!host.OpenRoute(n)){Select(n==1?3:5);SetMode(0);return;}
                host.Dispatch(n);
            };
            content.Children.Add(lanes[i]);content.Children.Add(loads[i]);content.Children.Add(cargo[i]);content.Children.Add(button);
            var frame=Pane(content);frame.Padding=new Thickness(11,7,11,7);frame.Margin=new Thickness(i==0?0:5,0,0,0);
            options.Children.Add(frame);
        }
        return options;
    }
    private Border LayoutPanel()
    {
        var panel=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        var hint=Label(15,"#244560");hint.FontWeight=FontWeights.SemiBold;
        hint.Text="街区换位    /    钟楼和车站固定，其余四个地块可以自由交换。";
        planning.Margin=new Thickness(0,5,0,8);
        panel.Children.Add(hint);panel.Children.Add(planning);
        var controls=Row();controls.Margin=new Thickness(0);
        apply.Click+=(_,_)=>ApplyDraft();
        cancel.Click+=(_,_)=>{draft=null;first=-1;RefreshView();};
        reset.Click+=(_,_)=>{draft=[0,1,2,3,4,5];first=-1;RefreshView();};
        foreach(var b in new[]{apply,cancel,reset}){controls.Children.Add(b);b.Margin=new Thickness(0,0,8,0);}
        Mark(apply,true);panel.Children.Add(controls);
        return Pane(panel);
    }
    public void ApplyDraft()
    {
        if(Previewing || draft==null)return;
        int[] layout=draft;draft=null;first=-1;host.SaveLayout(layout);
    }
    public void SetMode(int index)
    {
        bool restore=mode==3 && index!=3 && draft!=null;
        bool switchScene=index>=5 || mode>=5;
        if(index!=3){draft=null;first=-1;}
        if(index!=6){inside=false;section=EstateView.Outside;DiscardLayout();}
        else if(mode!=6 && Estate.Rooms==0 && section==EstateView.Outside)section=EstateView.Whole;
        mode=index;
        GuidanceChanged?.Invoke();
        DistrictTools();
        layers.Visibility=mode==4?Visibility.Visible:Visibility.Collapsed;
        if(mode!=4)SetLayer(0);
        strip.Visibility=expanded || !CurrentMap.Founded || mode>=4?Visibility.Collapsed:Visibility.Visible;
        UpdateBadge();UpdateTools();
        for(int i=0;i<5;i++)
        {
            Mark(modes[i],i==index);pages[i].Visibility=i==index?Visibility.Visible:Visibility.Collapsed;
        }
        if(switchScene)
        {
            World.EnablePlan(false,-1);
            if(index<5)World.ShowCityDecks=index==0 && HasStations || index==4 && Previewing;
            RefreshView();
            if(mode>=5){World.FrameEstate();return;}
            if(index!=4)World.SetView(index==0 && HasStations?6:0);
        }
        if(index==4){World.SetView(5,groundOnly:!Previewing);ChooseTool(Previewing?-1:1);}
        else World.EnablePlan(false,-1);
        if(!switchScene && index==0 && !Previewing && World.View is 5 or 6)World.SetView(0);
        if(index==3 && !Previewing)World.SetView(1);
        if(restore)RefreshView();else Tick();
    }
    public void Expand(bool expand)
    {
        expanded=expand;wide.Content=expand?"收起":"展开";
        operations.Visibility=expand?Visibility.Collapsed:Visibility.Visible;
        strip.Visibility=expand || !CurrentMap.Founded || mode>=4?Visibility.Collapsed:Visibility.Visible;
    }
    public void TogglePreview()
    {
        first=-1;draft=null;
        DiscardLayout();
        if(!Previewing)
        {
            beforePreview=(deck,cut,room,fixture,inside,selected,section,vacant,design);
            sampleEstate=EstateData.Exhibition();
        }
        Previewing=!Previewing;
        if(Previewing)
        {
            if(mode==6)SetMode(6);
            else {cut=0;SetMode(5);}
        }
        else
        {
            (deck,cut,room,fixture,inside,selected,section,vacant,design)=beforePreview;
            inside=inside && mode==6 && host.Data.Estate.HasRoom(room);
            if(!host.Data.Founded)selected=0;
            SetMode(host.Data.Founded && mode>=5?mode:0);
            if(mode<5)World.SetView(HasStations?6:host.Data.Lots.Count>0?5:0);
            RefreshView();
        }
    }
    public void ToggleLight(){night=!night;RefreshView();}
    public void Select(int index)
    {
        if(index>=100){SelectEstate(index);return;}
        if(index is <0 or >=6 || mode>=5)return;
        if(mode==3 && !Previewing)
        {
            if(index is 1 or 3){host.Notify("钟楼和车站固定在中心轴上，请选择另外四个地块。");return;}
            if(first<0)first=index;
            else
            {
                if(first!=index)
                {
                    draft??=(int[])host.Data.Layout.Clone();
                    (draft[first],draft[index])=(draft[index],draft[first]);
                }
                first=-1;
            }
        }
        selected=index;
        if(mode is 2 or 4)SetMode(0);
        RefreshView();
    }
    private void UpdateTools()
    {
        UpdateBadge();
        UpdateDeckLayer();
        for(int i=0;i<views.Length;i++)
        {
            var button=views[i];
            button.Background=Ink(World.View==i?"#F5E5BF":"#E01A3349");
            button.Foreground=Ink(World.View==i?"#493817":"#FEF3DB");
        }
        pause.Content=World.Paused?"运转":"停转";
        tour.Visibility=mode<5 && CurrentMap.Buildings>0?Visibility.Visible:Visibility.Collapsed;
        pause.ToolTip="只控制沙盘的机械动画，不会暂停自习计时";
        views[3].IsEnabled=levels[5]>0;
        views[2].IsEnabled=levels[3]>0;
        views[2].ToolTip=levels[3]>0?"跟随蒸汽机车":"建成环城车站后开启";
        ToolTipService.SetShowOnDisabled(views[2],true);
        views[4].Visibility=mode>=4 || levels[0]==0 || World.ShowCityDecks && HasStations?Visibility.Collapsed:Visibility.Visible;
        views[3].ToolTip=levels[5]>0?"跟随领航艇":"先建成飞空港，也可进入竣工预览试飞";
        ToolTipService.SetShowOnDisabled(views[3],true);
        daylight.Content=night?"日景":"夜景";
    }
    public void RefreshView()
    {
        levels=Previewing?[3,3,3,3,3,3]:host.Levels;
        parts=Previewing?[3,3,3,3,3,3]:host.Data.Parts;
        scheduled=null;
        var map=CurrentMap;
        DistrictTools();
        int pick=mode==5?100+deck:mode==6?inside?500+fixture:!SectionShown?-1:room>=0?400+room:800+vacant:selected;
        World.LoadCity(levels,parts,Previewing,night,host.Working,host.LiveRoute,pick,draft??host.Data.Layout,map,miniature.ActiveScene,Filter());
        strip.Visibility=expanded || !map.Founded || mode>=4?Visibility.Collapsed:Visibility.Visible;
        for(int i=1;i<modes.Length;i++)modes[i].IsEnabled=map.Founded;
        int level=levels[selected];
        for(int i=0;i<6;i++)
        {
            var b=sites[i];
            b.Content=CityMap.Places[i]+(levels[i]==0?"  ·  未建":"  "+levels[i]+" 级");
            Mark(b,selected==i);
            if(selected!=i && host.Data.Target==i && !Previewing)b.Background=Ink("#F8EACE");
            b.ToolTip=Benefits[i]+"\n"+Drawings[i][levels[i]]+(levels[i]<3?$"  ·  {host.Cost(i)} 齿轮":"");
        }
        progress.Text=map.Buildings>0?$"{map.Population:N0} 人   ·   {map.Jobs:N0} 岗位   ·   {map.Buildings} 座":
            map.Founded?$"营造 {levels.Sum()}/18    ·    部件 {parts.Sum(p=>p==3?2:p==0?0:1)}/12":"等待开工";
        UpdateBadge();
        preview.Content=Previewing?"退出预览":"竣工预览";Mark(preview,Previewing);
        drawing.Text=CityMap.Places[selected]+"    /    "+Drawings[selected][level];
        story.Text="「"+Dialogue[selected][level]+"」";
        go.Content=host.InProgress?"回到计时  ›":"去专注  ›";
        UpdateTools();Tick();
        if(Following)ResidentTick(true);
    }
    public void Tick()
    {
        if(World.ActiveScene!=null && World.ActiveScene.Map!=CurrentMap){RefreshView();return;}
        long balance=host.Balance;
        wallet.Text=$"⚙  {Math.Max(0,balance)} 可用";
        wallet.ToolTip=$"累计 {host.Earned} 枚，其中货运 {host.CargoGears()} 枚。已消耗 {host.Spent} 枚。";
        ResidentTick();
        if(mode>=5){EstateStatus();return;}
        if(!CurrentMap.Founded)
        {
            drawing.Text="第一张图纸    /    齿轮工坊";
            story.Text="「这座工坊连一盏灯都没有。先替我装上主传动轴吧。给人偶留条能运进零件的轨道，别忘了。」";
            status.Text="工坊免费。沿码头架桥，再接入第一座居住舱。城建另有 12 枚启动补贴。";
            fee.Text="从零开工    ·    选址在河心岛";meter.Value=0;
            build.IsEnabled=true;build.Content="建立工坊  ·  免费";return;
        }
        if(mode==4){UpdatePlanning();return;}
        if(mode==0)
        {
            int cost=host.Cost(selected);
            bool target=host.Data.Target==selected;
            status.Text=Previewing?"正在展示全部建筑与部件，退出预览即可施工。":balance<0?$"已保留建筑。校准后还需补足 {-balance} 枚齿轮。":
                Benefits[selected]+(host.Data.Target>=0?"   ·   自动施工 "+CityMap.Places[host.Data.Target]:"");
            status.ToolTip=status.Text;
            fee.Text=Previewing?"展示图纸   ·   不扣齿轮":cost==0?"图纸已全部完成":balance>=cost?$"用料   {cost} 枚齿轮":$"用料  {Math.Max(0,balance)} / {cost}   ·   还差 {cost-balance} 枚";
            meter.Value=cost==0 || Previewing?1:Math.Clamp((double)balance/cost,0,1);
            build.IsEnabled=!Previewing && cost!=0;
            build.Content=Previewing?"仅供预览":cost==0?"已达最高级":balance>=cost?(levels[selected]==0?"立即建造":"升级至 "+(levels[selected]+1)+" 级"):
                target?"取消自动施工":"设为下一项  ·  自动施工";
        }
        else if(mode==1)
        {
            for(int i=0;i<2;i++)
            {
                int slot=selected*2+i;
                var part=PlannerHost.Modules[slot];
                bool installed=(parts[selected]&(1<<i))!=0;
                partNames[i].Text=CityMap.Places[selected]+"   /   "+part.Name;
                bonuses[i].Text=(part.Route<0?"全部线路":PlannerHost.Routes[part.Route])+$"效率 +{part.Boost}%    ·    {part.Cost} 枚齿轮";
                var b=chooseParts[i];
                b.IsEnabled=!installed && !Previewing && balance>=part.Cost && levels[selected]>i;
                b.Content=Previewing?"仅供预览":installed?"✓  已装配":levels[selected]<=i?$"主体 {i+1} 级解锁":
                    balance<part.Cost?$"还差 {part.Cost-balance} 枚齿轮":"安装 "+part.Name;
                Mark(b,b.IsEnabled);
            }
        }
        else if(mode==3)
        {
            bool changed=draft!=null && !draft.SequenceEqual(host.Data.Layout);
            apply.IsEnabled=cancel.IsEnabled=changed && !Previewing;
            reset.IsEnabled=!Previewing;
            planning.Text=Previewing?"退出竣工预览后，可调整自己的街区。":
                first>=0?$"已选「{CityMap.Places[first]}」，再点一个地标或下方地块名称即可互换。":
                changed?"这是调整后的效果。可以继续换位，点保存后生效。切换模式会撤销草稿。":
                "依次点两个地标或地块名称预览效果。移动不扣齿轮，原有装配和等级会保留。";
        }
        else for(int i=0;i<3;i++)
        {
            long shipped=host.Cargo(i),size=PlannerHost.CargoSize(i);
            var progress=shipped%size;
            bool open=host.OpenRoute(i),assigned=host.Data.Route==i,live=host.Working && host.LiveRoute==i;
            int rate=live?host.LiveEfficiency:host.Efficiency(i);
            lanes[i].Text=PlannerHost.Routes[i]+$"   ·   每批 +{PlannerHost.CargoValue[i]}";
            var remaining=StatsPage.Time((size-progress+rate-1)/rate);
            loads[i].Text=Previewing?"展示模式不累计货物":!open?(i==1?"需要环城车站 1 级":"需要飞空港 1 级"):$"已运 {shipped/size} 批   ·   {rate}%   ·   余 {remaining}";
            cargo[i].Value=(double)progress/size;
            var b=routes[i];
            b.IsEnabled=!Previewing && !assigned;
            b.Content=Previewing?"仅供预览":!open?"查看图纸":assigned?(live?"正在装货":"下段已排班"):live?"本段装货 · 继续排班":"安排下段专注";
            b.ToolTip=$"基准 {PlannerHost.LoadMinutes[i]} 分钟一批，每批获得 {PlannerHost.CargoValue[i]} 枚齿轮。当前设备效率 {host.Efficiency(i)}%。开工后本段线路和效率固定。";
            ToolTipService.SetShowOnDisabled(b,true);
            Mark(b,assigned&&!Previewing);
        }
    }
}
