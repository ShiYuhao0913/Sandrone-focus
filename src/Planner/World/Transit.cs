using System.Windows.Media.Media3D;

namespace Atelier;

internal static partial class Transit
{
    private const string Iron="#243958", Steel="#435E7A", Blue="#2B5373", Green="#318080",
        Brass="#D69B4F", Gold="#FFCF78", Cream="#F2D6A4", Brick="#B8583E", Deep="#172837",
        White="#FFF0D2", Wood="#884637", Red="#AE3830";
    private const double RailY=1.25, WaterY=-.70;
    private static readonly Orbit Track=new(10,6.45,true);
    private static readonly Orbit Shipping=new(14,9.6);
    private static readonly Orbit Skies=new(9,5.8);

    // 车辆与舷窗模型以 +X 为前进方向。三条线路共享弧长采样，经过港湾弯道时保持匀速和车距。
    private readonly record struct Pose(Point3D Point,double Angle)
    {
        public Point3D Offset(double along,double rise,double lateral)
        {
            double a=Angle*Math.PI/180,c=Math.Cos(a),s=Math.Sin(a);
            return new(Point.X+c*along+s*lateral,Point.Y+rise,Point.Z-s*along+c*lateral);
        }
        public MatrixTransform3D Frame(double scale=1,double roll=0,double x=0,double y=0)
        {
            var matrix=Matrix3D.Identity;
            if(scale!=1)matrix.Scale(new Vector3D(scale,scale,scale));
            if(roll!=0)matrix.Rotate(new Quaternion(new Vector3D(1,0,0),roll));
            matrix.Rotate(new Quaternion(new Vector3D(0,1,0),Angle));
            matrix.Translate((Vector3D)Offset(x,y,0));
            return new(matrix);
        }
    }
    private sealed class Orbit
    {
        private const int Samples=768;
        private const double Step=Math.Tau/Samples;
        private readonly double rx,rz;
        private readonly bool followsShore;
        private readonly double[] cumulative=new double[Samples+1];
        public double Length=>cumulative[Samples];

        public Orbit(double x,double z,bool rail=false)
        {
            rx=x;rz=z;followsShore=rail;
            var prev=OnPath(0,0);
            for(int i=1;i<=Samples;i++)
            {
                var next=OnPath(i*Step,0);
                cumulative[i]=cumulative[i-1]+(next-prev).Length;
                prev=next;
            }
        }
        private Point3D OnPath(double angle,double y)
        {
            double offset=0;
            if(followsShore)
            {
                // 仅在水湾上方架设弯桥，避开车站、桥头、灯塔和吊臂。
                double sector=(120-angle*96/Math.Tau)%96;
                double Bend(double center,double width,double reach)
                {
                    double v=(sector-center)/width;
                    return Math.Abs(v)>=1?0:reach*.5*(1+Math.Cos(v*Math.PI));
                }
                offset=Bend(9.91,6.57,1.58)+Bend(58.45,5.64,1.27)+Bend(87.59,5.96,1.34);
            }
            return new((rx+offset)*Math.Sin(angle),y,(rz+offset)*Math.Cos(angle));
        }
        // 东西南北的四座门架需正对入城干道，各段按自身的实测弧长分配桥墩。
        public Pose Pier(double index,int count)
        {
            double v=index*4/count;
            int k=Math.Min(3,(int)v);
            double from=cumulative[k*Samples/4],to=cumulative[(k+1)*Samples/4];
            return At(from+(v-k)*(to-from),0);
        }
        public Pose At(double distance,double y)
        {
            var d=distance%Length;
            if(d<0)d+=Length;
            int i=Array.BinarySearch(cumulative,d);
            if(i<0)i=~i;
            double a=i==0?0:Step*(i-1+(d-cumulative[i-1])/(cumulative[i]-cumulative[i-1]));
            var direction=OnPath(a+.0001,0)-OnPath(a-.0001,0);
            return new(OnPath(a,y),Math.Atan2(-direction.Z,direction.X)*180/Math.PI);
        }
    }

    public static Point3D TrainAt(double trainTime)=>TrainPose(trainTime,0).Offset(0,.32,0);
    public static Point3D AirAt(double airTime)=>AirPose(airTime,0).Point;

    public static void Build(CityScene s)
    {
        Navigation(s);
        if(!s.CityBuilt)return;
        if(s.Levels[3]>0)
        {
            Viaduct(s);
            Train(s);
        }
        Aerodrome(s);
    }

    private static void Viaduct(CityScene s)
    {
        var bridge=s.Batch(3);
        int level=s.Levels[3];
        const int spans=24,sub=7;
        // 轨道按连续断面缝合。相邻桥节共用端面，弯道外缘不留缺口。
        for(int i=0;i<spans*sub;i++)
        {
            var p=Track.Pier(i,spans*sub);
            var q=Track.Pier(i+1,spans*sub);
            void Seam(double side,double half,double bottom,double top,string edge,string surface)
            {
                double l=side-half,r=side+half;
                var a=p.Offset(0,bottom,l);var b=p.Offset(0,bottom,r);
                var c=q.Offset(0,bottom,l);var d=q.Offset(0,bottom,r);
                var f=p.Offset(0,top,l);var g=p.Offset(0,top,r);
                var j=q.Offset(0,top,l);var k=q.Offset(0,top,r);
                bridge.Quad(f,g,k,j,surface);
                bridge.Quad(b,a,c,d,edge);
                bridge.Quad(a,f,j,c,edge);
                bridge.Quad(b,d,k,g,edge);
            }
            Seam(0,.395,.91,1.125,Blue,Deep);
            foreach(int side in new[]{-1,1})
            {
                Seam(side*.40,.025,1.078,1.134,Brass,Gold);
                Seam(side*.206,.026,1.18,RailY,Steel,"#BBCCD4");
                if(level>=2)Seam(side*.399,.019,.906,.941,Gold,Brass);
            }
            bridge.Box(p.Point.X,1.153,p.Point.Z,.116,.060,.67,i%3==0?Wood:"#8A674B",p.Angle);
            if(i%sub!=0)continue;
            int span=i/sub;
            // 四条进城干道下换用双肩门架，中心不落墩。斜撑也移到通行净空以外。
            if(span%6==0)
            {
                foreach(int d in new[]{-1,1})
                {
                    var leg=p.Offset(1.03*d,.47,0);
                    bridge.Box(leg.X,.409,leg.Z,.172,.83,.495,Steel,p.Angle);
                    bridge.Box(leg.X,.085,leg.Z,.265,.155,.586,Brass,p.Angle);
                    bridge.Rod(p.Offset(1.03*d,.45,0),p.Offset(.741*d,.905,0),.078,Steel,6);
                }
                bridge.Box(p.Point.X,.844,p.Point.Z,2.285,.111,.599,Brass,p.Angle);
                continue;
            }
            // 岩岸后退形成几道潮沟，桥柱在水面下独立落桩。
            bridge.Box(p.Point.X,-.378,p.Point.Z,.391,.804,.626,Steel,p.Angle);
            bridge.Box(p.Point.X,-.118,p.Point.Z,.447,.098,.723,Brass,p.Angle);
            bridge.Box(p.Point.X,.08,p.Point.Z,.49,.16,.83,Steel,p.Angle);
            bridge.Box(p.Point.X,.18,p.Point.Z,.39,.066,.73,Brass,p.Angle);
            bridge.Box(p.Point.X,.53,p.Point.Z,.305,.67,.65,Blue,p.Angle);
            bridge.Box(p.Point.X,.81,p.Point.Z,.45,.08,.79,Brass,p.Angle);
            bridge.Box(p.Point.X,.89,p.Point.Z,.62,.083,.81,Iron,p.Angle);
            var middle=Track.Pier(span+.5,spans);
            var next=Track.Pier(span+1,spans);
            foreach(int side in new[]{-1,1})
            {
                var foot=p.Offset(0,.54,.33*side);
                bridge.Box(foot.X,.5,foot.Z,.16,.5,.028,Steel,p.Angle);
                bridge.Box(foot.X,.5,foot.Z,.045,.5,.032,Brass,p.Angle);
                if(span%6==5)continue;
                var spanA=p.Offset(.08,.42,.27*side);
                var spanB=middle.Offset(-.43,.813,.27*side);
                var spanC=middle.Offset(.43,.813,.27*side);
                var spanD=next.Offset(-.08,.42,.27*side);
                bridge.Rod(spanA,spanB,.088,Steel,5);
                bridge.Rod(spanB,spanC,.089,Steel,5);
                bridge.Rod(spanC,spanD,.088,Steel,5);
                if(level>=2)
                {
                    var lamp=p.Offset(0,.757,side*.379);
                    bridge.Box(lamp.X,lamp.Y,lamp.Z,.135,.09,.051,s.Lamp,p.Angle);
                }
            }
            // 站台入口处不设立柱，避开旅客通道。
            if(span%4==1 || (level>=3 && span%4==3))
            {
                var post=p.Offset(0,0,.482);
                bridge.Cyl(post.X,1.515,post.Z,.028,.88,Iron,6);
                bridge.Cyl(post.X,1.18,post.Z,.064,.18,Brass,6);
                bridge.Box(post.X,1.921,post.Z,.12,.32,.16,Iron,p.Angle);
                bridge.Box(post.X,2.095,post.Z,.195,.044,.208,Brass,p.Angle);
                for(int j=0;j<2;j++)
                {
                    var signal=p.Offset(-.058,1.855+j*.128,.482);
                    bridge.Ball(signal.X,signal.Y,signal.Z,.048,.048,.048,
                        j==0?"!#55FFD6":"#8E332C",6);
                }
            }
        }
    }
}
