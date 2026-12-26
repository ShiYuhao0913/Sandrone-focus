using System.Windows;
using System.Windows.Media.Media3D;

namespace Atelier;

internal static class HouseRoute
{
    private const double Floor=CityScene.FloorHeight,Height=1.94*.949;
    private static ResidentSpot Spot(double x,double y,double z,double facing=0,double width=3.55)=>
        new(new(x,y,z),Height,facing,0,.13,Height*width);
    private static ResidentSpot Landing(int floor,double facing)=>Spot(0,floor*Floor+.08,.779,facing);

    public static void Append(TravelPath path,EstateData estate,ResidentVisit? from,ResidentVisit? to)
    {
        if(from==null && to==null)return;
        int[] layout=estate.Layout();
        int Slot(ResidentVisit? stop)=>stop==null?0:Array.IndexOf(layout,stop.Id);
        int start=Slot(from),end=Slot(to);
        if(from!=null && to!=null && start==end)
        {
            March(path,"走向另一处陈设",RoomWalk(estate,from,start,to));
            return;
        }
        bool ride=start/2!=end/2;
        double inward=ride?180:to==null?0:end%2==0?-90:90;
        var outbound=from==null?Steps(true):RoomWalk(estate,from,start);
        outbound.Add(Landing(start/2,inward));
        March(path,from==null?"登上私邸前阶":"离开"+RoomCatalog.Names[from.Id],outbound);
        if(ride)Lift(path,start/2,end/2);
        var inbound=to==null?Steps(false):RoomWalk(estate,to,end);
        inbound.Add(Landing(end/2,ride?0:inward));
        inbound.Reverse();
        March(path,to==null?"走出私邸正门":"进入"+RoomCatalog.Names[to.Id],inbound);
    }

    // 首层四级台阶和正门的地坪高度与 ResidenceHall.Floor 对应。入户时倒序经过这些踏面。
    private static List<ResidentSpot> Steps(bool entering)
    {
        double face=entering?180:0;
        List<ResidentSpot> points=[];
        for(int i=3;i>=0;i--)
            points.Add(Spot(0,.008-i*.127,3.03375+i*.2475,face,3.1));
        points.Add(Spot(0,.03,2.77,face));
        return points;
    }

    private static List<ResidentSpot> RoomWalk(EstateData estate,ResidentVisit from,int slot,ResidentVisit? to=null)
    {
        int id=from.Id,sign=slot%2==0?1:-1;
        int[] items=estate.Furniture[(id*6)..(id*6+6)];
        var start=TravelPath.Room(estate,from);
        var origin=CityScene.RoomOrigin(slot);
        Point Local(ResidentSpot p)=>new((p.Feet.X-origin.X)*sign,p.Feet.Z);
        var end=to==null?Spot(origin.X+sign*4.70,origin.Y+.012,.777):TravelPath.Room(estate,to);
        var route=Residence.Route(id,items,Local(start),Local(end));
        List<ResidentSpot> points=[start];
        for(int i=1;i<route.Count;i++)
        {
            var a=route[i-1];var b=route[i];
            // 将地毯和未安装家具的浅底座计入落脚高度，不让鞋底没入铜饰。
            int steps=(int)Math.Ceiling((b-a).Length/.16);
            for(int j=1;j<=steps;j++)
            {
                if(i==route.Count-1 && j==steps)break;
                var p=a+(b-a)*(j/(double)steps);
                double y=.012;
                for(int n=0;n<6;n++)
                {
                    var c=Residence.Spot(id,n);
                    double r=(p-new Point(c.X,c.Z)).Length;
                    if(n==0 && r<2.34)y=.03;
                    if(items[n]==0 && r<(n switch{0=>1.4,2=>.62,_=>.87}))y=.076;
                }
                var spot=Spot(origin.X+sign*p.X,origin.Y+y,p.Y);
                double mix=Math.Clamp((spot.Feet-start.Feet).Length/1.6,0,1);
                spot=TravelPath.Mix(start,spot,mix) with{Feet=spot.Feet};
                if(to!=null)
                    spot=TravelPath.Mix(end,spot,Math.Clamp((spot.Feet-end.Feet).Length/1.6,0,1)) with{Feet=spot.Feet};
                points.Add(spot);
            }
        }
        points.Add(end);
        if(to==null)
        {
            points.Add(Spot(-sign*2.28,origin.Y+.024,.777));
            points.Add(Spot(-sign*2.08,origin.Y+.082,.777));
            points.Add(Spot(-sign*1.8,origin.Y+.043,.777));
        }
        return points;
    }

    // 人、梯门、轿厢和配重共用一条可回放的时轴。只有在平层且门扇完全让开后才穿过门槛。
    private static void Lift(TravelPath path,int start,int end)
    {
        const double door=.66;
        double rise=(end-start)*Floor,seconds=1.2+Math.Abs(rise)/2.25;
        double boarding=path.Duration;
        var landing=Landing(start,180);
        var cabin=Spot(0,start*Floor+.016,-2.04,0,3.04);
        var exit=cabin with{Feet=cabin.Feet+new Vector3D(0,rise,0)};
        var lobby=Landing(end,0);
        ResidentSpot Sill(int floor,double facing)=>Spot(0,floor*Floor+.09,-.79,facing,3.12);
        path.Add("door","中庭升降梯开门",door,_=>landing);
        March(path,"走入轿厢",[landing,Sill(start,180),cabin]);
        double closing=path.Duration;
        path.Add("door","关好梯门",door,_=>cabin);
        double moving=path.Duration;
        path.Add("lift",$"搭乘升降梯  ·  {start+1}F → {end+1}F",seconds,t=>TravelPath.Mix(cabin,exit,TravelPath.Ease(t)));
        double arrival=path.Duration;
        path.Add("door",$"{end+1} 层到了",door,_=>exit);
        March(path,"穿过升降梯前厅",[exit,Sill(end,0),lobby]);
        double leaving=path.Duration;
        path.OnFrame((scene,_,time)=>
        {
            double T(double at,double duration)=>TravelPath.Ease(Math.Clamp((time-at)/duration,0,1));
            double height=start*Floor+rise*T(moving,seconds);
            double opening=time<arrival?T(boarding,door)-T(closing,door):T(arrival,door)-T(leaving,door);
            scene.Hall?.Ride(time<arrival?start:end,height,opening);
        });
    }

    // 以弧长推进，转角处只插值视线方向，脚下始终在已检查过的折线上。
    private static void March(TravelPath path,string title,List<ResidentSpot> stops)
    {
        var distance=new double[stops.Count];
        for(int i=1;i<stops.Count;i++)distance[i]=distance[i-1]+(stops[i].Feet-stops[i-1].Feet).Length;
        double length=distance[^1];
        void Turn(ResidentSpot a,ResidentSpot b)
        {
            double angle=Math.Abs(Math.IEEERemainder(b.Facing-a.Facing,360));
            if(angle<.001)return;
            path.Add("wait",title,.09+angle/255,t=>TravelPath.Mix(a,b,TravelPath.Ease(t)));
        }
        if(length<.001){Turn(stops[0],stops[^1]);return;}
        ResidentSpot At(double d)
        {
            if(d<=0)return stops[0];
            if(d>=length)return stops[^1];
            int j=Array.BinarySearch(distance,d);
            if(j>=0)return stops[j];
            j=~j;
            return TravelPath.Mix(stops[j-1],stops[j],(d-distance[j-1])/(distance[j]-distance[j-1]));
        }
        ResidentSpot Walk(double t)
        {
            double d=t*length;
            var heading=At(d+.31).Feet-At(d-.31).Feet;
            return At(d) with{Facing=Math.Atan2(heading.X,heading.Z)*180/Math.PI};
        }
        Turn(stops[0],Walk(0));
        path.Add("walk",title,length/1.37,Walk,true);
        Turn(Walk(1),stops[^1]);
    }
}
