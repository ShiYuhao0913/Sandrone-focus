using System.Runtime.CompilerServices;
using System.Windows.Media.Media3D;
using static System.Math;

namespace Atelier;

internal static partial class OutdoorPath
{
    // 扣除桥端深入平台的部分，只检测实际轨桥的包络，保留信号杆、拱顶和车辆的余量。
    private readonly record struct Beam(Point3D A,Point3D B)
    {
        public double Distance2(Point3D p)
        {
            var v=B-A;
            var d=p-A;
            double u=Clamp(Vector3D.DotProduct(d,v)/v.LengthSquared,0,1);
            return (d-u*v).LengthSquared;
        }
    }
    private static readonly ConditionalWeakTable<MetroMap,Shafts> shafts=new();
    private static Point3D OpenShaft(ResidentVisit visit,Point3D source,EstateData estate,MetroMap map)
    {
        if(!shafts.TryGetValue(map,out var current) || !estate.Decks.AsSpan().SequenceEqual(current.Stages))
        {
            current=new(estate,map);
            shafts.AddOrUpdate(map,current);
        }
        var point=visit.Kind=="lot" ? current.Streets[visit.Id] : current.Find(source);
        return new(point.X,source.Y,point.Z);
    }
    private sealed class Shafts
    {
        public readonly int[] Stages;
        public readonly Dictionary<int,Point3D> Streets=[];
        private readonly List<Point3D> towers=[],occupied=[];
        private readonly List<Beam> tracks=[];

        public Shafts(EstateData estate,MetroMap map)
        {
            Stages=(int[])estate.Decks.Clone();
            static Point3D Base(int id)
            {
                var (x,_,z)=SpirePlan.Point(id);
                return new(x,0,z);
            }
            for(int i=0;i<SpirePlan.Columns;i++)
            {
                if(Stages[i]==0)continue;
                towers.Add(Base(i));
                var p=Tower(i,ResidentSpots.Deck(i)).Cabin.Feet;
                occupied.Add(new(p.X,0,p.Z));
            }
            foreach(var (i,j) in SpirePlan.Edges)
            {
                if(Stages[i]==0 || Stages[j]==0)continue;
                var p=Base(i);var q=Base(j);
                var unit=q-p;unit.Normalize();
                tracks.Add(new(p+3.71*unit,q-3.71*unit));
            }
            // 同一条街道对面的出入口可能正对。先按固定顺序分配井道，避免往返时选中不同的站台。
            for(int id=2;id<MetroMap.Names.Length;id++)
            {
                if(ResidentRoutine.Lot(map,id) is not {} cell)continue;
                var p=Find(Street(id,ResidentSpots.Lot(cell)).Cabin.Feet);
                Streets[id]=p;occupied.Add(p);
            }
        }
        public Point3D Find(Point3D foot)
        {
            var origin=new Point3D(foot.X,0,foot.Z);
            var columns=towers.Where(p=>(p-origin).Length<23).ToArray();
            var rails=tracks.Where(e=>e.Distance2(origin)<400).ToArray();
            var neighbors=occupied.Where(p=>(p-origin).Length<20).ToArray();
            // 地面设备的伸缩轴若遇到上层建筑，在首层底梁下转接一次。避让沿途而非只核对井口。
            for(int ring=0;ring<=132;ring++)
            {
                int count=ring==0?1:48;
                for(int i=0;i<count;i++)
                {
                    var candidate=origin+Front(Tau*i/count)*(ring*.125);
                    bool clear=true;
                    foreach(var p in columns)
                    {
                        if((p-candidate).LengthSquared>=4.82*4.82 &&
                            (ring==0 || new Beam(origin,candidate).Distance2(p)>1.96*1.96))continue;
                        clear=false;break;
                    }
                    if(!clear)continue;
                    foreach(var rail in rails)
                        if(rail.Distance2(candidate)<1.37*1.37){clear=false;break;}
                    if(!clear)continue;
                    foreach(var p in neighbors)
                        if((p-candidate).LengthSquared<1.31*1.31){clear=false;break;}
                    if(clear)return candidate;
                }
            }
            throw new InvalidOperationException("无法在已建高架之间找到安全的接驳井。");
        }
    }
}
