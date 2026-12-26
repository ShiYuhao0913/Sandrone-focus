using System.Windows.Media.Media3D;
using static System.Math;

namespace Atelier;

internal static class JourneyClearance
{
    private static int samples,failures;
    private static readonly ClearanceMesh sceneMesh=new(),movingMesh=new();
    private static readonly EstateData estate=EstateData.Exhibition();
    private static readonly MetroMap map=MetroMap.Showcase(true);
    private static readonly int[] levels=[3,3,3,3,3,3],parts=[3,3,3,3,3,3],layout=[0,1,2,3,4,5];
    private static readonly ResidentVisit[] places=ResidentRoutine.Places(new DateTime(2026,12,26,15,0,0),levels,estate,map);
    private static readonly double altitude=SpirePlan.All.Max(i=>SpirePlan.Point(i).y)+10;

    // 以不同高度的八个球近似身体，脚踝更窄。衣摆、道具和发饰依赖本机模型，不进入通行净空检查。
    private static void Probe(string name,TravelPath path,int frequency,Action<TravelPath.Position>? update=null)
    {
        if(path.Legs.Count==0)throw new InvalidOperationException(name+" 缺少移动轨迹。");
        foreach(var leg in path.Legs)
        {
            int count=(int)Ceiling(frequency*leg.Seconds);
            double worst=1;string message="";
            for(int k=0;k<=count;k++)
            {
                double t=k/(double)count;
                var position=new TravelPath.Position(path,leg,leg.Start+t*leg.Seconds,t);
                var spot=position.Spot;
                if(update!=null)
                {
                    update(position);
                    sceneMesh.SampleMotion(movingMesh,spot);
                }
                for(double y=.18;y<.95;y+=.10)
                {
                    double radius=(y<.24?.112:.145)*spot.Height;
                    var pos=spot.Feet+new Vector3D(0,y*spot.Height,0);
                    var result=sceneMesh.Scan(pos,radius);
                    if(update!=null)
                    {
                        var hit=movingMesh.Scan(pos,result.d);
                        if(hit.d<result.d)result=hit;
                    }
                    samples++;
                    if(result.d/radius>=worst)continue;
                    worst=result.d/radius;
                    message=$"{name} · {leg.Title} · 第 {position.Seconds:F2} 秒，净空不足 {radius-result.d:F4}。"
                        +$"人物 {pos.X:F3},{pos.Y:F3},{pos.Z:F3}，三角面顶点 {result.f.A.X:F3},{result.f.A.Y:F3},{result.f.A.Z:F3}";
                }
            }
            if(worst<1-1e-6){failures++;Console.Error.WriteLine(message);}
        }
    }

    private static void Outdoors(CityScene city)
    {
        sceneMesh.Include(city.Root);
        foreach(var visit in places)
        {
            if(visit.Kind=="room" && visit.Id!=0)continue;
            var spot=visit.Kind switch
            {
                "deck"=>ResidentSpots.Deck(visit.Id),
                "lot"=>ResidentSpots.Lot(ResidentRoutine.Lot(map,visit.Id)!),
                "landmark"=>ResidentSpots.Landmark(visit.Id,levels[visit.Id],layout[visit.Id]),
                "room"=>OutdoorPath.Porch,
                _=>throw new InvalidOperationException("未覆盖的测试地点 "+visit.Place)
            };
            var path=new TravelPath(false);
            OutdoorPath.Append(path,visit,spot,altitude,estate,map,false);
            Probe(visit.Kind=="room"?"私邸正门":visit.Place,path,30);
        }
        sceneMesh.Clear();
    }

    private static void Train(CityScene city)
    {
        var tea=places.Single(p=>p.Kind=="room" && p.Id==4);
        var lab=places.First(p=>p.Kind=="deck" && SpirePlan.Kind(p.Id)==5);
        var a=OutdoorPath.Platform(tea,OutdoorPath.Porch,altitude,estate,map);
        var b=OutdoorPath.Platform(lab,ResidentSpots.Deck(lab.Id),altitude,estate,map);
        foreach(var (from,to) in new[]{(a,b),(b,a)})
        {
            var path=new TravelPath(false);
            RailJourney.Append(path,from,to);
            if(!path.Legs.Any(l=>l.Phase=="train") || path.Legs.Count(l=>l.Phase=="board" && l.Walking)!=2)
                throw new InvalidOperationException("缺少完整的列车乘降流程。");
            var extra=new Model3DGroup();
            path.At(0).Render(city,extra);
            sceneMesh.Include(extra,true);
            // 反例校验。先冻结刚到站时的关闭车门，强行走过应碰到门板，随后才检查实际开门时间。
            var boarding=path.Legs.First(l=>l.Phase=="board" && l.Walking);
            bool blocked=false;
            for(int i=0;i<=40 && !blocked;i++)
            {
                var spot=boarding.Sample(i/40d);
                sceneMesh.SampleMotion(movingMesh,spot);
                var hip=spot.Feet+new Vector3D(0,.21*spot.Height,0);
                double radius=.12*spot.Height;
                blocked=movingMesh.Scan(hip,radius).d<radius;
            }
            if(!blocked)throw new InvalidOperationException("关门时仍能穿过，检查车门及活动网格的碰撞检测。");
            Probe("私邸与研究院之间的列车",path,12,p=>p.Render(city,extra));
            sceneMesh.Clear();
        }
    }

    private static void House()
    {
        var view=new EstateView(estate,false,manor:true,section:EstateView.Whole);
        var house=new CityScene(levels,parts,true,false,layout,map,view);
        house.Position(0,0,0,0);
        sceneMesh.Include(house.Root,true);
        var extra=new Model3DGroup();
        foreach(var room in places.Where(v=>v.Kind=="room"))
        for(int item=0;item<6;item++)
        {
            var path=new TravelPath(true);
            HouseRoute.Append(path,estate,room with{FurnitureSlot=item},null);
            Probe(room.Place+" · "+RoomCatalog.Items[room.Id][item],path,6,p=>p.Render(house,extra));
        }
        sceneMesh.Clear();
    }

    [STAThread]
    public static int Main()
    {
        var city=new CityScene(levels,parts,true,false,layout,map,new EstateView(estate,false,overview:true));
        city.Position(1,1,1,1);
        Outdoors(city);
        Train(city);
        House();
        Console.WriteLine($"共检查 {samples} 个身体净空采样点，{failures} 段发生碰撞。");
        return failures==0?0:1;
    }
}
