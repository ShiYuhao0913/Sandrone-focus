using System.Windows.Media.Media3D;

namespace Atelier;

// Feet 以双脚中点为原点。模型朝向用 WPF 旋转所需的度数，镜头沿用视口的弧度。
internal readonly record struct ResidentSpot(Point3D Feet,double Height,double Facing,double CameraYaw,double Pitch,double Width);

internal static class ResidentSpots
{
    private const double Degrees=180/Math.PI;

    // 私邸、地标和工位是三套不同的模型比例。按各自的门高定人物身高，跟随时维持相近的画幅。
    private static ResidentSpot Place(Point3D feet,double height,double facing,double yaw,double pitch,double frame=2.82)
        =>new(feet,height,facing,yaw,pitch,height*frame);

    public static ResidentSpot Room(int id,int[] items,int furnitureSlot=-1)
    {
        bool Has(int slot)=>slot>=0 && slot<items.Length && items[slot]>0;
        int slot=Has(furnitureSlot)?furnitureSlot:id==5 && Has(1)?1:0;
        // 不把站位放在家具中心。给最高级的四柱床、茶椅、琴凳和行星仪留出各自的活动半径。
        (double x,double z,double facing,double yaw)=slot switch
        {
            1=>(-2.39,-.96,14,.50),
            2=>(1.50,-1.59,53,1.02),
            3=>(2.52,-.65,21,.21),
            4=>(-1.94,2.455,17,.64),
            5=>(2.20,2.88,-19,-.17),
            _=>id switch
            {
                0=>(.22,2.61,14,.39),
                1=>(.91,2.08,-16,.19),
                2=>(-.99,2.23,24,.14),
                3=>(1.03,2.27,-20,.07),
                4=>(-1.16,2.13,24,.06),
                _=>(.91,2.13,-18,.15)
            }
        };
        var rug=Residence.Spot(id,0);
        double distance=Math.Sqrt((x-rug.X)*(x-rug.X)+(z-rug.Z)*(z-rug.Z));
        double floor=distance<1.88?.027:distance<2.24?.023:distance<2.32?.018:.004;
        return Place(new(x,floor,z),1.94,facing,yaw,id==4?.17:.135);
    }

    // 原点和转向与 Strata.Station 的本地坐标一致。2.20 处在两条标线之间，避开升降笼和轨桥入口。
    public static ResidentSpot Deck(int id)
    {
        var (x,y,z)=SpirePlan.Point(id);
        double turn=Strata.Front(id);
        double angle=SpirePlan.Kind(id) switch
        {
            0=>.46,1=>-.38,2=>-.49,3=>.41,4=>-.47,5=>.50,6=>-.44,_=>.52
        };
        var feet=new Point3D(x+2.20*Math.Sin(turn),y+.033,z+2.20*Math.Cos(turn));
        return Place(feet,1.47,turn*Degrees+Math.Sign(angle)*11,turn+angle,.13,3.04);
    }

    public static ResidentSpot Landmark(int id,int level,int plot=-1)
    {
        if(level<=0)return Camp();
        // 与 CityScene 地标换位时的等比缩放保持一致。站台的脚点取候车层而非铁轨，飞空港则随塔身升高。
        if(plot<0)plot=id;
        ReadOnlySpan<double> radii=[1.97,1.5,1.88,1.35,1.73,1.69];
        double scale=Math.Min(1,radii[plot]/radii[id]);
        double landing=level==1?2.379:level==2?2.978:3.231;
        (double x,double y,double z,double height,double facing,double yaw)=id switch
        {
            0=>(.26,.263,1.54,.75,-10,.23),
            1=>(.03,.69,1.015,.53,10,.37),
            2=>(.625,.263,1.494,.52,-14,.11),
            3=>(-.45,1.289,.69,.62,13,.46),
            4=>(.02,.584,1.304,.46,-9,.17),
            _=>(.215,landing+.309,.912,.535,-12,.17)
        };
        return Place(CityMap.Plots[plot]+new Vector3D(x,y,z)*scale,height*scale,facing,yaw,.14,3.02);
    }

    // 尚未开工时，站在西侧检修台的铜制锁销顶面，镜头朝向主岛。
    public static ResidentSpot Camp()=>Place(CityMap.Plots[0]+new Vector3D(0,.080,0),.74,-31,-.84,.19,3.1);

    public static ResidentSpot Lot(Cell cell)
    {
        // 机械街区边缘保留一条检修道。靠侧面落脚，让出前方的双管和四角铆钉。
        // 电车站改用右侧月台，避开中间两条轨道。
        (double x,double y,double z,double height)=cell.Kind switch
        {
            4=>(.97,.165,1.554,.62),
            6=>(.91,.165,1.607,.50),
            7=>(.915,.655,1.206,.465),
            8=>(.78,.165,1.566,.53),
            _=>(.81,.165,1.557,.57)
        };
        double turn=cell.Facing*Math.PI/2;
        double sn=Math.Sin(turn),cs=Math.Cos(turn);
        var feet=new Point3D(cell.CX+x*cs+z*sn,y,cell.CZ+z*cs-x*sn);
        return Place(feet,height,cell.Facing*90+6,turn+.35,.18,3.05);
    }
}
