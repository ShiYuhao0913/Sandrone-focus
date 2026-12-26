using System.Windows.Media.Media3D;
using static System.Math;

namespace Atelier;

// 从各自的检修道接入高空站。路径按正向编排，返程反用同一套踏步、轿厢轨迹和停层高度。
internal static partial class OutdoorPath
{
    public static ResidentSpot Porch {get;}=new(new(-5.55,.237,-10.33),.47,0,0,.13,.47*3.1);
    private const double Transfer=8.23;
    private const double Degree=180/PI;
    private sealed record Landing(ResidentSpot[] Walk,double Radius,string Name)
    {
        public ResidentSpot Cabin=>Walk[^1];
    }
    private static Vector3D Front(double a)=>new(Sin(a),0,Cos(a));

    public static bool SameTower(ResidentVisit a,ResidentVisit b)=>a.Kind=="deck" && b.Kind=="deck"
        && a.Id%SpirePlan.Columns==b.Id%SpirePlan.Columns;

    public static void BetweenDecks(TravelPath path,ResidentVisit a,ResidentSpot start,ResidentVisit b,
        ResidentSpot end,EstateData estate,MetroMap map)
    {
        var first=Tower(a.Id,start);var last=Tower(b.Id,end);
        Walk(path,first,false);
        bool reverse=start.Feet.Y>end.Feet.Y;
        var low=reverse?last:first;var high=reverse?first:last;
        Ride(path,[low.Cabin,high.Cabin],.50,reverse,false);
        Walk(path,last,true);
    }

    public static ResidentSpot Platform(ResidentVisit visit,ResidentSpot spot,double altitude,EstateData estate,MetroMap map)
        =>Course(visit,Access(visit,spot),altitude,estate,map)[^1];

    public static void Append(TravelPath path,ResidentVisit visit,ResidentSpot spot,double altitude,
        EstateData estate,MetroMap map,bool reverse)
    {
        var landing=Access(visit,spot);
        var course=Course(visit,landing,altitude,estate,map);
        if(!reverse)Walk(path,landing,false);
        Ride(path,course,landing.Radius,reverse,true);
        if(reverse)Walk(path,landing,true);
    }

    private static Landing Access(ResidentVisit visit,ResidentSpot spot)
    {
        if(visit.Kind=="deck")return Tower(visit.Id,spot);
        if(visit.Kind=="room")
        {
            // 入口五级台阶，左右扶手内侧仅 0.65。走完最后一级才向码头转弯，给桥头的灯留足净空。
            ResidentSpot Step(double x,double y,double z,double yaw)=>
                new(new(x,y,z),.47,0,yaw,.19,1.94);
            return new([Porch,Step(-5.55,.196,-10.272,.06),Step(-5.55,.151,-10.206,.12),
                Step(-5.55,.104,-10.14,.17),Step(-5.55,.067,-10.02,.23),
                Step(-5.55,.093,-9.827,.31),Step(-5.55,.12,-9.58,.37)],.239,"私邸码头");
        }
        if(visit.Kind=="lot")return Street(visit.Id,spot);
        // 地标换位时，位移量和人物沿用同一个地基比例。
        double reference=visit.Id switch{0=>.75,1=>.53,2=>.52,3=>.62,4=>.46,_=>.535};
        double unit=spot.Height/reference;
        (double reach,double rise,double radius)=visit.Id switch
        {
            0=>(.49,.055,.249),
            1=>(.53,.041,.22),
            2=>(.48,.044,.201),
            3=>(.21,.025,.126),
            4=>(.58,.038,.205),
            _=>(.714,.20,.225)
        };
        var end=spot with{Feet=spot.Feet+new Vector3D(0,rise,reach)*unit,
            Width=spot.Height*3.84,Pitch=.21};
        if(visit.Id==3)end=end with{Height=.437*unit,Width=1.68*unit};
        if(visit.Id==5)
        {
            // 飞空港外沿有一圈黄铜扶手，上两级踏板再经过护栏上方。
            var stair=spot with{Feet=spot.Feet+new Vector3D(0,.173,.18)*unit};
            return new([spot,stair,end],radius*unit,"飞空港栈桥");
        }
        return new([spot,end],radius*unit,visit.Place+"外廊");
    }

    private static Landing Street(int kind,ResidentSpot spot)
    {
        double yaw=(spot.Facing-6)/Degree;
        var shift=kind==7?Front(yaw)*.453:Front(yaw+PI/2)*(kind is 4 or 6?.23:.281)+Front(yaw)*.097;
        var end=spot with{Feet=spot.Feet+shift+new Vector3D(0,.038,0),Pitch=.21,Width=spot.Height*3.84};
        return new([spot,end],.159,"街区检修台");
    }

    private static Landing Tower(int id,ResidentSpot spot)
    {
        var (x,y,z)=SpirePlan.Point(id);
        double a=Strata.Front(id);
        // 每座塔各层共用最外侧的同一根井。角度按六层轨桥净空固定，不会因楼上增建而移动。
        ReadOnlySpan<double> turns=[26,26,6,0,0,1,0,-11,-2,0,17,0];
        double turn=turns[id%SpirePlan.Columns];
        var steps=new List<ResidentSpot>{spot};
        void Add(double radius,double angle,double h,double size)
        {
            var feet=new Point3D(x,y+h,z)+Front(a+angle/Degree)*radius;
            steps.Add(new(feet,size,a*Degree+angle,spot.CameraYaw+angle/Degree,.219,size*3.68));
        }
        // 先离开工位再逐步偏转，踏上环梁前已越过原护栏高度，扶手和脚点共用同一条曲线。
        Add(2.84,turn*.08,.39,1.37);
        Add(3.16,turn*.31,.66,1.29);
        Add(3.45,turn*.75,.827,1.23);
        Add(3.72,turn*.92,.827,1.19);
        Add(4.26,turn,.827,1.14);
        Add(5.25,turn,.827,1.09);
        return new(steps.ToArray(),.50,SpirePlan.Code(id)+" 站廊");
    }

    private static ResidentSpot[] Course(ResidentVisit visit,Landing landing,double altitude,EstateData estate,MetroMap map)
    {
        var seat=landing.Cabin;
        var route=new List<ResidentSpot>{seat};
        ResidentSpot At(Point3D p,double size)=>seat with{Feet=p,Width=size*4.28,Height=size,Pitch=.235};
        var below=seat.Feet;
        // 旧车站前沿的窄缝只够一人通过。先升出站棚，再向内收轨，避开沿岛巡航的飞艇。
        if(visit.Kind=="landmark" && visit.Id==3 && below.Z>5)
        {
            route.Add(At(new(below.X,3.67,below.Z),seat.Height));
            below=new(below.X,3.67,below.Z-1.66);
            route.Add(At(below,.59));
        }
        var above=below;
        if(visit.Kind!="deck")
        {
            above=OpenShaft(visit,below,estate,map);
            if((above-below).Length>.01)
            {
                route.Add(At(new(below.X,Transfer,below.Z),.62));
                route.Add(At(new(above.X,Transfer,above.Z),.62));
            }
        }
        route.Add(At(new(above.X,altitude,above.Z),.68));
        return route.ToArray();
    }
}
