using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Atelier;

internal sealed partial class CityPage
{
    private readonly Button followButton=Overlay("跟随桑多涅"),backToMap=ButtonOf("‹  返回沙盘"),
        followLive=ButtonOf("实时跟随"),modelButton=ButtonOf("本地模型"),followPause=Overlay("停转"),followLight=Overlay("夜景");
    private readonly ComboBox destinations=new(){Width=192,MinHeight=31,FontSize=13,MaxDropDownHeight=356};
    private readonly Grid journal=new(){Visibility=Visibility.Collapsed,Background=Ink("#F2F5F8")};
    private readonly TextBlock activity=Label(19,"#183F59"),words=Label(14,"#65513C"),travelHint=Label(12,"#526D78"),
        residentName=Label(14,"#916022"),destination=Label(13,"#FFF1CB"),nextStop=Label(13,"#25495D"),windowTime=Label(12,"#387666");
    private readonly ProgressBar activityTime=Bar();
    private WorkshopActor? actor;
    private string? activeModelFile;
    private CityViewport companion=null!;
    private bool realDisplay,loadedActor,followNight,bindingPlaces;
    private ResidentVisit[] openStops=[];
    private ResidentVisit? browsing;
    private FrameworkElement[] previousPanels=[];
    internal bool Following=>journal.Visibility==Visibility.Visible;
    internal Button FollowButton=>followButton;
    internal CityViewport FollowCamera=>companion;
    internal ComboBox VisitChoices=>destinations;
    internal Button LiveButton=>followLive;

    private void SetupResident(Grid grid,bool animate)
    {
        realDisplay=animate;
        followButton.Background=Ink("#FFF1D3");followButton.Foreground=Ink("#643B13");
        followButton.BorderBrush=Ink("#D19E56");followButton.FontWeight=FontWeights.SemiBold;
        followButton.Click+=(_,_)=>ToggleFollow();
        previousPanels=grid.Children.Cast<FrameworkElement>().ToArray();
        journal.RowDefinitions.Add(new(){Height=GridLength.Auto});
        journal.RowDefinitions.Add(new(){Height=new GridLength(1,GridUnitType.Star)});
        journal.RowDefinitions.Add(new(){Height=GridLength.Auto});
        Grid.SetRowSpan(journal,4);grid.Children.Add(journal);

        var title=new DockPanel{Margin=new(0,0,0,9)};
        backToMap.Click+=(_,_)=>ToggleFollow();
        title.Children.Add(backToMap);
        modelButton.Click+=(_,_)=>SelectActor();
        modelButton.Margin=new(7,0,0,0);
        followLive.Click+=(_,_)=>ReturnToLive();
        followLive.Margin=new(0,0,7,0);
        foreach(var item in new FrameworkElement[]{modelButton,destinations,followLive})
        {
            DockPanel.SetDock(item,Dock.Right);title.Children.Add(item);
        }
        destinations.SelectionChanged+=(_,_)=>{
            if(bindingPlaces || destinations.SelectedIndex<0)return;
            int choice=destinations.SelectedIndex;
            if(choice==0)ReturnToLive();
            else if(companion.Resident is {} here && companion.CurrentStep==null)
                TryJourney(here,openStops[choice-1],false);
        };
        System.Windows.Automation.AutomationProperties.SetName(destinations,"随行前往已开放地点");
        destinations.ToolTip="从她所在的位置出发，沿途跟随至选定地点。不会改动真实日程。";
        residentName.Margin=new(14,0,0,0);residentName.FontWeight=FontWeights.SemiBold;
        title.Children.Add(residentName);journal.Children.Add(title);

        var stage=new Grid{ClipToBounds=true};
        companion=new(animate);stage.Children.Add(companion);
        SetupJourneys(stage);
        if(animate && !SystemParameters.ClientAreaAnimation)companion.PauseMotion();
        var camera=Row();camera.VerticalAlignment=VerticalAlignment.Top;camera.HorizontalAlignment=HorizontalAlignment.Right;
        var closeUp=Overlay("特写");closeUp.Click+=(_,_)=>companion.FocusResident(true,.60);
        var regular=Overlay("回正");regular.Click+=(_,_)=>companion.FocusResident(true);
        var wideShot=Overlay("远景");wideShot.Click+=(_,_)=>companion.FocusResident(true,1.83);
        followPause.Click+=(_,_)=>companion.PauseMotion();
        companion.ViewChanged+=UpdatePause;
        followLight.Click+=(_,_)=>{followNight=!followNight;ResidentTick(true);};
        foreach(var b in new[]{closeUp,regular,wideShot,followLight,followPause})camera.Children.Add(b);
        stage.Children.Add(camera);
        stage.Children.Add(new Border{VerticalAlignment=VerticalAlignment.Top,HorizontalAlignment=HorizontalAlignment.Left,
            Padding=new(12,6,12,6),Margin=new(12),Background=Ink("#E118334B"),CornerRadius=new(8),Child=destination});
        Grid.SetRow(stage,1);journal.Children.Add(stage);

        var detail=new Grid();
        detail.ColumnDefinitions.Add(new());
        detail.ColumnDefinitions.Add(new(){Width=new GridLength(215)});
        var storyBox=new StackPanel{Margin=new(3,1,14,1),VerticalAlignment=VerticalAlignment.Center};
        activity.FontWeight=FontWeights.SemiBold;
        words.Margin=new(-4,6,0,0);words.TextWrapping=TextWrapping.Wrap;words.LineHeight=21;
        storyBox.Children.Add(activity);storyBox.Children.Add(words);
        detail.Children.Add(storyBox);
        var timeline=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new(10,2,2,2)};
        activityTime.Margin=new(0,7,0,6);
        nextStop.Margin=new(0,0,0,4);
        foreach(var child in new FrameworkElement[]{windowTime,activityTime,nextStop,travelHint})timeline.Children.Add(child);
        Grid.SetColumn(timeline,1);detail.Children.Add(timeline);
        var lower=Pane(detail);lower.Margin=new(0,8,0,0);Grid.SetRow(lower,2);journal.Children.Add(lower);
        Loaded+=(_,_)=>ResidentTick(true);
        IsVisibleChanged+=(_,_)=>{if(IsVisible)ResidentTick(true);};
    }
    internal bool LoadResident(string? path)
    {
        loadedActor=true;
        var candidate=path==null?null:WorkshopActor.Load(path);
        if(candidate!=null){actor=candidate;activeModelFile=path;}
        modelButton.Content=actor==null?"载入模型":"更换模型";
        modelButton.ToolTip=actor==null?"选择本机的桑多涅 PMX 与同目录贴图。当前由巡检人偶代班。":"当前使用本地 PMX 模型，仅在这台设备上读取";
        return candidate!=null;
    }
    internal void ReleaseIdleScenes()
    {
        World.ReleaseMeshes();
        companion.ReleaseMeshes();
        // 手选模型可能尚未保存路径。在内存中只记住文件名，避免回到工坊时换成另一套模型。
        if(actor!=null){actor=null;loadedActor=false;}
    }
    private void SelectActor()
    {
        if(!realDisplay)return;
        var file=new Microsoft.Win32.OpenFileDialog{Filter="本地角色模型 (*.pmx)|*.pmx",Title="选择桑多涅模型（保留同目录 tex 文件夹）"};
        if(file.ShowDialog(Window.GetWindow(this))!=true)return;
        if(!ResidentFile.Local(file.FileName) || !LoadResident(file.FileName))
        {host.Notify("未能读取模型。请检查 PMX、骨骼和同目录 tex 贴图。");return;}
        bool savedPath=ResidentFile.Remember(file.FileName);
        ResidentTick(true);
        host.Notify(savedPath?"模型已载入，本机已记住位置。":"模型已载入，本次未能保存路径。");
    }
    private void ToggleFollow()
    {
        if(Following)
        {
            journal.Visibility=Visibility.Collapsed;
            companion.ReleaseFollowScene();
            foreach(var item in previousPanels)item.Visibility=Visibility.Visible;
            Expand(expanded);browsing=null;rehearsal=null;frozen=null;delay=TimeSpan.Zero;
            World.Focus();
        }
        else
        {
            if(draggedRoom>=0)StopRoomDrag();
            World.ShowResident(null,actor,false);
            foreach(var item in previousPanels)item.Visibility=Visibility.Hidden;
            followNight=night;
            if(companion.Paused!=World.Paused)companion.PauseMotion();
            journal.Visibility=Visibility.Visible;
            companion.Focus();
        }
        ResidentTick(true);GuidanceChanged?.Invoke();
    }
}
