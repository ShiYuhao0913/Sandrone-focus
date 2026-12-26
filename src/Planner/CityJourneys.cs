using System.Windows;
using System.Windows.Controls;

namespace Atelier;

internal sealed partial class CityPage
{
    private ResidentTrip? scheduled,rehearsal;
    private DateTime? frozen;
    private TimeSpan delay;
    private double rehearsalTime;
    private int speed=1;
    private readonly Button example=Overlay("试走下一程"),rate=Overlay("1×");
    private readonly TextBlock legName=Label(13,"#FBE7C2");
    private MetroMap? plannedMap;
    private TravelPath.Leg? announced;
    private int remaining;
    internal Button JourneyButton=>example;
    internal Button JourneySpeed=>rate;
    internal ResidentTrip? Rehearsal=>rehearsal;
    internal ResidentTrip? Scheduled=>scheduled;

    private void SetupJourneys(Grid stage)
    {
        var bar=Row();
        bar.VerticalAlignment=VerticalAlignment.Bottom;
        bar.HorizontalAlignment=HorizontalAlignment.Left;
        example.Click+=(_,_)=>{
            var (from,to)=SampleTrip();
            if(from!=null && to!=null)TryJourney(from,to,true);
        };
        example.Background=Ink("#FFF0D0");example.Foreground=Ink("#653A17");
        example.BorderBrush=Ink("#D6A864");example.FontWeight=FontWeights.SemiBold;
        rate.ToolTip="循环切换随行演示速度，不影响自习计时";
        rate.Click+=(_,_)=>{speed=speed==4?1:speed*2;rate.Content=speed+"×";};
        bar.Children.Add(example);bar.Children.Add(rate);
        legName.Margin=new(10,5,10,5);
        bar.Children.Add(new Border{CornerRadius=new(7),Margin=new(4,0,0,0),Background=Ink("#DE18334B"),Child=legName});
        stage.Children.Add(bar);
        companion.JourneyFrame+=delta=>{
            if(!Following)return;
            if(rehearsal!=null)
            {
                rehearsalTime+=delta*speed;
                DrawRehearsal(false);
            }
            else if(browsing==null && scheduled!=null && FollowNow>=scheduled.Departure)AdvanceLive(true);
        };
        World.JourneyFrame+=_=>{
            if(!Following && scheduled!=null && host.Now>=scheduled.Departure)AdvanceLive(false);
        };
        followPause.ToolTip="暂停镜头、人物和载具，再按一次从原处继续。点实时跟随可对准当前时刻。";
    }

    private DateTime FollowNow=>frozen??host.Now-delay;
    private void UpdatePause()
    {
        var caption=companion.Paused?"继续":"暂停";
        if((string)followPause.Content==caption && frozen.HasValue==companion.Paused)return;
        followPause.Content=caption;
        if(!Following)return;
        if(companion.Paused)frozen??=host.Now-delay;
        else if(frozen is {} stopped){delay=host.Now-stopped;frozen=null;}
        UpdateClockBadge();
        remaining=-1;
    }

    private void UpdateClockBadge()
    {
        bool live=browsing==null && frozen==null && delay.TotalSeconds<1;
        Mark(followLive,live);
        residentName.Text=browsing==null && !live?
            companion.Paused?"桑多涅   /   已暂停":$"桑多涅   /   延迟 {(int)delay.TotalSeconds} 秒":
            Previewing?"桑多涅   /   竣工预览":"桑多涅   /   工坊行踪";
    }

    private void ReturnToLive()
    {
        browsing=null;rehearsal=null;frozen=null;delay=TimeSpan.Zero;
        if(companion.Paused)companion.PauseMotion();
        ResidentTick(true);
    }

    private (ResidentVisit? from,ResidentVisit? to) SampleTrip()
    {
        var tea=openStops.FirstOrDefault(v=>v.Kind=="room" && v.Id==4);
        var lab=openStops.FirstOrDefault(v=>v.Kind=="deck" && SpirePlan.Kind(v.Id)==5);
        if(tea!=null && lab!=null)return (tea,lab);
        var source=browsing??scheduled?.From;
        var to=scheduled?.To;
        if(source!=null && to!=null && ResidentTrip.SamePlace(source,to))
            to=openStops.FirstOrDefault(v=>!ResidentTrip.SamePlace(source,v));
        return (source,to);
    }

    private ResidentTrip Plan(ResidentVisit from,ResidentVisit to)=>
        new(from,to,levels,host.Data.Layout,Estate,CurrentMap);

    private void TryJourney(ResidentVisit from,ResidentVisit to,bool intro)
    {
        if(companion.Paused)companion.PauseMotion();
        browsing=to;
        rehearsal=Plan(from,to);
        if(rehearsal.Duration==0)rehearsal=null;
        rehearsalTime=intro?-4.6:0;
        ResidentTick(true);
    }

    private void AdvanceLive(bool follow)
    {
        var now=follow?FollowNow:host.Now;
        if(now>=scheduled!.From.End || now<scheduled.From.Start)
        {
            ResidentTick(true);return;
        }
        DrawJourney(scheduled,(now-scheduled.Departure).TotalSeconds,follow,false);
    }

    private void ResidentTick(bool force=false)
    {
        if(World.ActiveScene==null)return;
        if(!Following && !realDisplay && !loadedActor && activeModelFile==null)return;
        if(realDisplay && !IsVisible && !Following)return;
        if(!loadedActor && (realDisplay || activeModelFile!=null))LoadResident(activeModelFile??ResidentFile.Find(true));
        if(!Following && World.Paused && World.Resident!=null && scheduled!=null && plannedMap==CurrentMap)return;
        if(Following)UpdatePause();
        var now=Following?FollowNow:host.Now;
        bool replan=scheduled==null || plannedMap!=CurrentMap || now<scheduled.From.Start || now>=scheduled.From.End;
        if(replan)
        {
            var live=ResidentRoutine.At(now,levels,Estate,CurrentMap);
            plannedMap=CurrentMap;
            scheduled=Plan(live,ResidentRoutine.At(live.End,levels,Estate,CurrentMap));
            openStops=ResidentRoutine.Places(now,levels,Estate,CurrentMap);
            if(browsing!=null && !openStops.Any(v=>v.Kind==browsing.Kind && v.Id==browsing.Id))
            {browsing=null;rehearsal=null;}
        }
        var trip=scheduled!;
        bool moving=now>=trip.Departure && trip.Duration>0;
        if(!Following)
        {
            followButton.ToolTip=(moving?$"正在前往 {trip.To.Place}":$"{trip.From.Place}  ·  {trip.From.Activity}")+
                "\n按 G 跟随桑多涅，Esc 返回沙盘";
            if(moving)AdvanceLive(false);
            else World.ShowResident(trip.From,actor,false);
            return;
        }
        if(force || replan)
        {
            foreach(var panel in previousPanels)
                if(panel.Visibility==Visibility.Visible)panel.Visibility=Visibility.Hidden;
            bindingPlaces=true;
            try
            {
                destinations.ItemsSource=new[]{$"随行前往   ·   {openStops.Length} 处"}.Concat(openStops.Select(p=>p.Place)).ToArray();
                destinations.SelectedIndex=browsing==null?0:1+Array.FindIndex(openStops,p=>p.Kind==browsing.Kind && p.Id==browsing.Id);
            }
            finally{bindingPlaces=false;}
            UpdateClockBadge();
            followLight.Content=followNight?"日景":"夜景";
            var (from,to)=SampleTrip();
            example.Visibility=from!=null && to!=null && rehearsal==null && (browsing!=null || !moving)?
                Visibility.Visible:Visibility.Collapsed;
            example.Content=from is {Kind:"room",Id:4} && to is {Kind:"deck"} && SpirePlan.Kind(to.Id)==5?
                "茶会厅 → 研究院":"试走下一程";
            example.ToolTip=$"从 {from?.Place} 出发，跟随到 {to?.Place}。仅预演，不改变真实行程。";
        }
        if(rehearsal!=null){DrawRehearsal(force);return;}
        if(browsing==null && moving){DrawJourney(trip,(now-trip.Departure).TotalSeconds,true,force);return;}
        var visit=browsing??trip.From;
        if(force || replan || companion.CurrentStep!=null || companion.Resident!=visit)
            Arrived(visit);
        activityTime.Value=browsing!=null?1:Math.Clamp((now-trip.From.Start).TotalSeconds/
            (trip.Departure-trip.From.Start).TotalSeconds,0,1);
    }

    private void DrawRehearsal(bool force)
    {
        var trip=rehearsal!;
        if(rehearsalTime<0)
        {
            if(force || companion.Resident!=trip.From)
            {
                Arrived(trip.From);
                destinations.IsEnabled=false;
                example.Visibility=Visibility.Collapsed;rate.Visibility=Visibility.Visible;
                nextStop.Text="前往   "+trip.To.Place;
                windowTime.Text="随行演示    ·    准备出发";
                legName.Text="即将出发";
            }
            activityTime.Value=1+rehearsalTime/4.6;
        }
        else if(rehearsalTime<trip.Duration)DrawJourney(trip,rehearsalTime,true,force);
        else
        {
            rehearsal=null;
            ResidentTick(true);
        }
    }

    // 跟随全程使用整栋剖面和全城视图，东翼镜像、楼层高度及车站位置在出发和到达时均不改变。
    private void LoadArea(bool indoor)
    {
        var view=indoor?new EstateView(Estate,false,manor:true,section:EstateView.Whole):
            new EstateView(Estate,false,overview:true);
        companion.LoadCity(levels,parts,Previewing,followNight,host.Working,host.LiveRoute,-1,host.Data.Layout,
            CurrentMap,World.ActiveScene,view);
    }

    private void Arrived(ResidentVisit visit)
    {
        announced=null;
        LoadArea(visit.Kind=="room");
        companion.ShowResident(visit,actor,true);
        bool live=browsing==null;
        rate.Visibility=Visibility.Collapsed;destinations.IsEnabled=true;
        var trip=scheduled!;
        destination.Text=(live?"此刻":"随行演示")+"    ·    "+visit.Place;
        activity.Text=visit.Activity;
        words.Text="「"+visit.Line+"」";
        windowTime.Text=live?$"{trip.From.Start:HH:mm}   —   {trip.Departure:HH:mm:ss}    ·    停留":"演示结束    ·    可继续选择地点";
        nextStop.Text=live?"下一站   "+trip.To.Place:"此刻在   "+trip.From.Place;
        nextStop.ToolTip=nextStop.Text;
        travelHint.Text=actor==null?"巡检人偶代班  ·  可载入模型":Previewing?"竣工样板  ·  不扣齿轮":$"可到访 {openStops.Length} 处   ·   继续营造解锁";
        legName.Text=live?trip.Duration>0?$"{trip.Departure:HH:mm:ss} 出发":"留在原地":"已抵达";
    }

    private void DrawJourney(ResidentTrip trip,double seconds,bool follow,bool force)
    {
        var position=trip.At(seconds);
        if(!follow){World.ShowJourney(trip,position,actor,false);return;}
        var prior=companion.ActiveScene;
        if(force || companion.CurrentStep?.Path!=position.Path)LoadArea(position.Path.Inside);
        companion.ShowJourney(trip,position,actor,true);
        if(trip.Paths.Count==2 && position.Path==trip.Paths[1])
            companion.CrossDoorway(prior,trip.Paths[0],position.Seconds);
        var leg=position.Leg;
        if(force || announced!=leg)
        {
            announced=leg;remaining=-1;
            destinations.IsEnabled=false;example.Visibility=Visibility.Collapsed;
            rate.Visibility=rehearsal==null?Visibility.Collapsed:Visibility.Visible;
            destination.Text="前往    ·    "+trip.To.Place;
            activity.Text=leg.Title;
            words.Text="「"+JourneyLine(trip,position)+"」";
            legName.Text=leg.Phase switch{"train"=>"轨道列车","lift"=>"升降梯","board"=>"站台换乘",
                "door"=>"梯门联锁","wait" when leg.Title.Contains("车")=>"站台换乘",
                _=>position.Path.Inside?"私邸回廊":"步行接驳"};
            nextStop.Text="出发地   "+trip.From.Place;
            nextStop.ToolTip=nextStop.Text;
            travelHint.Text=rehearsal==null?$"预计 {trip.To.Start:HH:mm:ss} 抵达":"演示速度只影响本次随行";
        }
        int left=(int)Math.Ceiling(trip.Duration-seconds);
        if(remaining!=left)
        {
            remaining=left;
            windowTime.Text=(rehearsal!=null?"随行演示":delay.TotalSeconds>=1?"接续行程":"实时行程")+
                $"   ·   还需 {left/60:00}:{left%60:00}";
        }
        activityTime.Value=Math.Clamp(seconds/trip.Duration,0,1);
    }

    private static string JourneyLine(ResidentTrip trip,TravelPath.Position at)
    {
        string title=at.Leg.Title;
        if(at.Leg.Phase=="train")return "车轮每转一周，窗外的齿轮就错开一齿。算算看，到站时它们能不能重新对齐？";
        if(title.Contains("车门合拢"))return "这次只差了半秒。看来那枚新换的擒纵轮还算称职。";
        if(title.Contains("走进观景"))return "把图纸拿好。我可不打算再从车门缝里捡第三次。";
        if(title.Contains("步出车厢"))return "到了。别把我的笔记落在车上。";
        if(title.Contains("升降梯开门"))return "听见那声轻响了吗？锁销退回去了。";
        if(title.Contains("横移"))return "头顶是轨桥。让这副支架先往旁边让一让。";
        if(at.Leg.Phase=="lift")return at.Path.Inside?"听，配重的声音。上次调过的那组滑轮，总算安静了。":
            title.Contains("下行")?"再低一点。等踏板咬合再走。":"从这里往下看，倒像是摊开了一整套图纸。";
        if(title.Contains("离开茶会厅"))return "茶具留给人偶收拾。下一壶，等我回来再泡。";
        if(title.Contains("离开藏书室"))return "先把书签夹好。这处批注，我回来还得再看一遍。";
        if(title.Contains("进入茶会厅"))return "水温正好。你也来一杯？";
        if(title.Contains("走出私邸"))return "把门关好。工坊里的小家伙们很擅长趁机溜出去。";
        if(at.Leg.Phase=="wait" || at.Leg.Phase=="door")return "别急。我喜欢让每个零件都落在它该在的位置。";
        if(trip.To.Kind=="deck" && SpirePlan.Kind(trip.To.Id)==5)return "把刚才记下的读数带去研究院。我要亲自核对。";
        return "跟近些。这里的每条通道，都有它自己的用途。";
    }
}
