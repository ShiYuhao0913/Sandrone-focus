using System.Windows.Media.Media3D;

namespace Atelier;

// 行人和载具共享同一时刻。定位只依赖时间，重新进入视口也能接上同一次乘梯、乘车。
internal sealed class TravelPath(bool inside)
{
    internal sealed record Leg(string Phase,string Title,double Start,double Seconds,
        Func<double,ResidentSpot> Sample,bool Walking,Action<CityScene,Model3DGroup,double>? Animate)
    {
        private double[]? gait;
        internal double Stride(double t)
        {
            // 以实际步程驱动摆腿，走得慢时同步放慢，避免到站减速后原地踏步。
            if(gait==null)
            {
                gait=new double[33];
                var a=Sample(0);
                for(int i=1;i<=32;i++)
                {
                    var b=Sample(i/32d);
                    gait[i]=gait[i-1]+(b.Feet-a.Feet).Length/((a.Height+b.Height)*.5);
                    a=b;
                }
            }
            int n=Math.Min(31,(int)(t*32));
            double distance=gait[n]+(gait[n+1]-gait[n])*(t*32-n);
            return distance*Math.Tau/(.47*5.2);
        }
    }

    internal readonly record struct Position(TravelPath Path,Leg Leg,double Seconds,double Progress)
    {
        internal ResidentSpot Spot=>Leg.Sample(Progress);
        internal double Stride=>Leg.Stride(Progress);
        internal void Render(CityScene scene,Model3DGroup extra)
        {
            Path.machinery?.Invoke(scene,extra,Seconds);
            Leg.Animate?.Invoke(scene,extra,Progress);
        }
    }

    private readonly List<Leg> legs=[];
    private Action<CityScene,Model3DGroup,double>? machinery;
    internal IReadOnlyList<Leg> Legs=>legs;
    internal bool Inside=>inside;
    internal double Duration {get;private set;}

    internal void OnFrame(Action<CityScene,Model3DGroup,double> render)=>machinery+=render;

    internal void Add(string phase,string title,double seconds,Func<double,ResidentSpot> sample,bool walking=false,
        Action<CityScene,Model3DGroup,double>? animate=null)
    {
        if(seconds<=0 || !double.IsFinite(seconds))throw new ArgumentOutOfRangeException(nameof(seconds));
        legs.Add(new(phase,title,Duration,seconds,sample,walking,animate));
        Duration+=seconds;
    }

    internal Position At(double seconds)
    {
        seconds=Math.Clamp(seconds,0,Duration);
        int lo=0,hi=legs.Count-1;
        while(lo<hi)
        {
            int mid=(lo+hi+1)/2;
            if(legs[mid].Start<=seconds)lo=mid;
            else hi=mid-1;
        }
        var leg=legs[lo];
        return new(this,leg,seconds,Math.Clamp((seconds-leg.Start)/leg.Seconds,0,1));
    }

    internal static ResidentSpot Room(EstateData estate,ResidentVisit visit)
    {
        int id=visit.Id;
        return InWing(ResidentSpots.Room(id,estate.Furniture[(6*id)..(6*id+6)],visit.FurnitureSlot),
            Array.IndexOf(estate.Layout(),id));
    }
    internal static ResidentSpot InWing(ResidentSpot room,int slot)
    {
        int side=slot%2==0?1:-1;
        var p=room.Feet;
        return room with{Feet=CityScene.RoomOrigin(slot)+new Vector3D(p.X*side,p.Y*.949,p.Z),
            Height=room.Height*.949,Facing=room.Facing*side,CameraYaw=room.CameraYaw*side};
    }

    internal static double Ease(double t)=>t*t*(3-2*t);
    internal static ResidentSpot Mix(ResidentSpot a,ResidentSpot b,double t)
    {
        double Linear(double x,double y)=>x+(y-x)*t;
        return new(a.Feet+(b.Feet-a.Feet)*t,Linear(a.Height,b.Height),
            a.Facing+Math.IEEERemainder(b.Facing-a.Facing,360)*t,
            a.CameraYaw+Math.IEEERemainder(b.CameraYaw-a.CameraYaw,Math.Tau)*t,
            Linear(a.Pitch,b.Pitch),Linear(a.Width,b.Width));
    }
}

internal sealed class ResidentTrip
{
    internal ResidentVisit From {get;}
    internal ResidentVisit To {get;}
    internal readonly List<TravelPath> Paths=[];
    internal double Duration {get;private set;}
    internal DateTime Departure=>From.End.AddSeconds(-Duration);
    internal static bool SamePlace(ResidentVisit a,ResidentVisit b)=>a.Kind==b.Kind && a.Id==b.Id &&
        (a.Kind!="room" || a.FurnitureSlot==b.FurnitureSlot);

    internal ResidentTrip(ResidentVisit from,ResidentVisit to,int[] levels,int[] layout,EstateData estate,MetroMap map)
    {
        From=from;To=to;
        if(SamePlace(from,to))return;
        bool leave=from.Kind=="room",enter=to.Kind=="room";
        void House(ResidentVisit? start,ResidentVisit? end)
        {
            var part=new TravelPath(true);
            HouseRoute.Append(part,estate,start,end);
            if(part.Duration>0)Paths.Add(part);
        }
        if(leave && enter)House(from,to);
        else
        {
            if(leave)House(from,null);
            var city=new TravelPath(false);
            ResidentSpot Outside(ResidentVisit stop)=>stop.Kind switch
            {
                "room"=>OutdoorPath.Porch,
                "deck"=>ResidentSpots.Deck(stop.Id),
                "lot"=>ResidentSpots.Lot(ResidentRoutine.Lot(map,stop.Id)!),
                "landmark"=>ResidentSpots.Landmark(stop.Id,levels[stop.Id],layout[stop.Id]),
                _=>ResidentSpots.Camp()
            };
            var start=Outside(from);var end=Outside(to);
            if(from.Kind=="deck" && to.Kind=="deck" && OutdoorPath.SameTower(from,to))
                OutdoorPath.BetweenDecks(city,from,start,to,end,estate,map);
            else
            {
                // 营运线从已建楼顶上方通过，无需玩家为一次出行购买新的高架工位。
                double height=SpirePlan.All.Where(id=>estate.Decks[id]>0)
                    .Select(id=>SpirePlan.Point(id).y+10).DefaultIfEmpty(14).Max();
                var a=OutdoorPath.Platform(from,start,height,estate,map);
                var b=OutdoorPath.Platform(to,end,height,estate,map);
                OutdoorPath.Append(city,from,start,height,estate,map,false);
                RailJourney.Append(city,a,b);
                OutdoorPath.Append(city,to,end,height,estate,map,true);
            }
            if(city.Duration>0)Paths.Add(city);
            if(enter)House(null,to);
        }
        Duration=Paths.Sum(s=>s.Duration);
    }

    internal TravelPath.Position At(double seconds)
    {
        foreach(var part in Paths)
        {
            if(seconds<part.Duration)return part.At(seconds);
            seconds-=part.Duration;
        }
        return Paths[^1].At(Paths[^1].Duration);
    }
}
