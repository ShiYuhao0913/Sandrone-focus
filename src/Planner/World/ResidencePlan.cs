using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Atelier;

internal sealed partial class CityScene
{
    internal const double WingOffset=7.35,FloorHeight=4.68;
    internal ResidenceHall? Hall {get;private set;}
    private readonly List<CityScene> suites=[];
    internal static Point3D RoomOrigin(int slot)=>new((slot%2==0?-1:1)*WingOffset,(slot/2)*FloorHeight,0);
    private void BuildInterior(CityScene?[]? kits)
    {
        // 总剖面共用主光。只组合室内实体、运动轴和投影，不叠加六套房间照明。
        if(Night)Root.Children.Add(new DirectionalLight(Color.FromRgb(151,103,76),new(0,-.42,-1)));
        int extent=Estate.Storeys*2;
        for(int slot=0;slot<extent;slot++)
        {
            if(Estate.Section>=0 && slot/2!=Estate.Section)continue;
            bool ceiling=Estate.Section<0 && slot+2<extent;
            int id=Estate.AtSlot(slot);
            if(id<0){VacantBay(slot,ceiling);continue;}
            var view=Estate.Suite(id);
            var room=kits?[id];
            if(room==null || room.Night!=Night || room.Full!=Full || room.Estate.Finish!=view.Finish ||
                !room.Estate.Items.SequenceEqual(view.Items))
            {
                room=new CityScene(Levels,Parts,Full,Night,Layout,Map,view);
                if(kits!=null)kits[id]=room;
            }
            suites.Add(room);
            // 从中厅向两边展开，左右翼的实墙都朝外。柱顶与上层梁底留出间隙。
            var pose=Matrix3D.Identity;
            pose.Scale(new(slot%2==0?1:-1,.949,1));
            pose.Translate((Vector3D)RoomOrigin(slot));
            var section=new Model3DGroup{Transform=new MatrixTransform3D(pose)};
            foreach(var part in room.Root.Children)if(part is not Light)section.Children.Add(part);
            Root.Children.Add(section);
            TriangleCount+=room.TriangleCount;
            foreach(var entry in room.Picks)Picks.Add(entry.Key,400+id);
            if(ceiling)
            {
                // 在两层之间接入承重檐梁，填平下层墙顶与上层楼板之间的空隙。
                var timber=Batch(400+id);
                timber.Origin=RoomOrigin(slot);
                int side=slot%2==0?-1:1;
                timber.Box(0,4.02,-3.772,10.08,.34,.231,"#273B49");
                timber.Box(side*4.962,4.02,0,.222,.34,7.733,"#273B49");
                timber.Box(0,4.066,-3.647,10.08,.086,.055,"#BA8749");
                timber.Box(side*4.828,4.066,0,.05,.086,7.49,"#C79147");
                timber.Box(side*4.944,4.086,3.692,.332,.206,.331,"#C79147");
            }
        }
        Hall=ResidenceHall.Build(this,Estate.Storeys,Estate.Section);
    }
}
