using System.Windows.Media.Media3D;
using static System.Math;

namespace Atelier;

internal static partial class Island
{
    static void Terrain(CityScene s,MeshKit m)
    {
        // 内城地基直到高架轨道为止。外围单独接驳起伏的岩岸，让渠壁低于街道。
        var cuts=Enumerable.Range(0,49).Select(i=>6.02*Sin(-PI/2+PI*i/48)).Concat([-4.82,-2.38,1.26,3.48]).Order().ToArray();
        static double Width(double z)=>9.34*Sqrt(Max(0,1-z*z/(6.02*6.02)));
        for(int i=1;i<cuts.Length;i++)
        {
            double z0=cuts[i-1],z1=cuts[i];
            double lo=Width(z0),hi=Width(z1);
            bool gap=z0>=-4.82 && z1<=-2.38 || z0>=1.26 && z1<=3.48;
            double inside=gap?.83:0;
            foreach(int side in Signs)
            {
                if(side>0)m.Quad(new(inside,0,z0),new(inside,0,z1),new(hi,0,z1),new(lo,0,z0),Pave);
                else m.Quad(new(-inside,0,z1),new(-inside,0,z0),new(-lo,0,z0),new(-hi,0,z1),Pave);
            }
        }
        Basin(m,-4.82,-2.38);
        Basin(m,1.26,3.48);
        Bridge(m,2.385);
        Bridge(m,-2.87);
        Pump(s,m);
        // 城墙巡检步道留出桥墩和门廊的基座。
        Rim(m,9.34,6.02,.011,9.25,5.96,.011,Stone);
        PlotShadows(s,m);
    }

    static void PlotShadows(CityScene s,MeshKit m)
    {
        // 地脚阴影跟随机械城的换址比例。双层软边只落在广场，街道和水渠保留原有高度。
        double[] radii=[1.97,1.5,1.88,1.35,1.73,1.69];
        for(int i=0;i<CityMap.Plots.Length;i++)
        {
            if(s.Levels[i]==0 && s.Levels.Sum()<3)continue;
            int slot=s.Layout[i];
            var p=CityMap.Plots[slot];
            if(slot==3)
            {
                m.Box(p.X+.064,.003,p.Z-.085,3.61,.006,2.48,"#30434E");
                m.Box(p.X,.006,p.Z,3.47,.006,2.315,"#1E323B");
                continue;
            }
            var r=Min(radii[i],radii[slot]);
            m.Cyl(p.X+.113,.001,p.Z-.071,r+.182,.008,"#30434E",12,-1,15);
            m.Cyl(p.X+.041,.003,p.Z-.022,r+.101,.011,"#1E323B",12,-1,15);
            // 基座边缘伸出一段浅色石阶，连向最近的步行道。
            // 北区接入干线管道，石阶斜出一面，避免和输送管相交。
            var facing=slot switch{0 or 2=>PI,4=>PI/6,5=>-PI/6,_=>0};
            for(int j=0;j<3;j++)
            {
                double reach=r-.07+.094*j;
                var rise=.184-.054*j;
                m.Box(p.X+Sin(facing)*reach,rise/2,p.Z+Cos(facing)*reach,.66+j*.039,rise,.155,j%2==0?Stone:Ivory,facing*180/PI);
            }
        }
    }
    static void Basin(MeshKit m,double from,double to)
    {
        double z=(from+to)*.5,length=to-from;
        m.Box(0,-.479,z,1.68,.10,length,"#177377");
        foreach(int side in Signs)
        {
            m.Box(side*.868,-.222,z,.097,.522,length,Iron);
            m.Box(side*.883,.056,z,.196,.089,length,Ivory);
            m.Box(side*.812,.096,z,.034,.021,length,Gold);
            m.Box(0,-.212,z+side*length/2,1.68,.495,.09,Dark);
            m.Box(0,.058,z+side*length/2,1.689,.078,.16,Ivory);
            foreach(double u in new[]{-.37,.37})
            {
                m.Box(side*.812,-.178,z+length*u,.14,.62,.14,Stone);
                m.Box(side*.812,.16,z+length*u,.156,.072,.156,Gold);
            }
        }
        for(int j=0;j<9;j++)
        {
            var x=Cos(4.4*j)*.46;
            m.Box(x,-.42,from+.17+j*(length-.35)/8,.20+.135*Sin(2*j),.01,.029,"#7BC3BD");
        }
    }
    static void Bridge(MeshKit m,double z)
    {
        static double Lift(double a)=>.06+.20*Max(0,1-a*a);
        for(int j=0;j<12;j++)
        {
            double a=-1.16+j*(2.32/12),b=a+2.32/12;
            double y=Lift(a),y2=Lift(b);
            m.Quad(new(a,y,z-.237),new(a,y,z+.237),new(b,y2,z+.237),new(b,y2,z-.237),j%2==0?Stone:Ivory);
            foreach(int side in Signs)
            {
                var k=z+side*.237;
                m.Quad(new(a,y,k),new(a,y-.135,k),new(b,y2-.135,k),new(b,y2,k),Brick);
                m.Rod(new(a,y+.193,k),new(b,y2+.193,k),.023,Gold,5);
                if(j%2==0)m.Box(a,y+.05,k,.045,.32,.045,Dark);
            }
        }
    }
    static void Pump(CityScene s,MeshKit m)
    {
        // 回水渠的桨叶轮和齿圈共轴，动力依赖工坊的传动时钟。
        const double z=-3.98;
        const double y=.266;
        var wheel=s.Batch();
        foreach(int side in Signs)
        {
            m.Box(side*.89,.207,z,.17,.406,.26,Brick);
            m.Box(side*.89,.425,z,.24,.085,.33,Dark);
            wheel.Torus(side*.333,y,z,.542,.038,Gold,0,20,5);
        }
        wheel.Rod(new(-1.032,y,z),new(1.032,y,z),.096,Dark);
        wheel.Gear(.42,y,z,.47,.089,12,Bronze,0);
        for(int i=0;i<12;i++)
        {
            double a=i*Tau/12;
            wheel.Rod(new(-.37,y+.585*Cos(a),z+.585*Sin(a)),new(.37,y+.585*Cos(a),z+.585*Sin(a)),.084,Brick,5);
            foreach(int side in Signs)
                if(i%2==0)wheel.Rod(new(side*.332,y,z),new(side*.332,y+.57*Cos(a),z+.57*Sin(a)),.035,Bronze,5);
        }
        s.Spin(wheel,new(0,y,z),0,-23);
    }
    static void Streets(CityScene s,MeshKit m)
    {
        int stage=Stage(s);
        foreach(int side in Signs)
        {
            Avenue(m,side*2.0,0,10.65,.614,true);
            Avenue(m,side*5.28,-.326,5.94,.4,false);
            Avenue(m,side*9.657,-.114,2.95,.748,false);
            Avenue(m,0,side*6.224,2.01,1.03,true);
            Avenue(m,side*1.006,side*5.36,2.012,.634,false);
            m.Cyl(side*8.342,.017,-.326,.424,.025,Ivory,12);
            m.Cyl(side*8.342,.025,-.326,.383,.018,"#1A303B",12);
            m.Cyl(side*8.342,.057,-.326,.141,.069,Stone,10);
            m.Cyl(side*8.342,.099,-.326,.101,.073,Pine,10,.078);
            // 枢纽旁的短巷连通站台和两侧货场。
            Avenue(m,side*2.98,4.228,1.90,.39,false);
            Avenue(m,side*1.53,2.38,.81,.385,false);
            Avenue(m,side*1.53,-2.87,.81,.385,false);
            foreach(double z in new[]{-4.84,-1.236,.863,3.655})
                for(int k=0;k<4;k++)m.Box(side*2.0,.025,z+k*.093,.53,.014,.048,"#E5B765");
            foreach(double z in new[]{-4.61,-2.24,.45,2.05,3.44})Lamp(s,m,side*1.617,z);
            foreach(double x in new[]{3.25,5.95,7.14})Lamp(s,m,side*x,-.526);
            if(stage<6)continue;
            Pipe(m,new(side*2.38,.139,-4.19),new(side*2.38,.139,3.77));
            Pipe(m,new(side*2.38,.139,-.67),new(side*6.63,.139,-.67));
            Pipe(m,new(side*2.38,.139,3.77),new(side*3.37,.139,3.77));
            foreach(double z in new[]{-4.19,-.67,3.77})
            {
                m.Cyl(side*2.38,.10,z,.16,.326,Dark,8);
                m.Cyl(side*2.38,.278,z,.172,.049,Gold,8);
                m.Cyl(side*2.38,.327,z,.11,.061,s.Levels[0]>=2?s.Lamp:Brick,8);
            }
        }
        Avenue(m,0,-5.18,4.25,.47,false);
    }
    static void Avenue(MeshKit m,double x,double z,double length,double width,bool north)
    {
        double a=north?90:0;
        double y=north?.021:.029;
        m.Box(x,y-.01,z,length,.02,width,Ink,a);
        foreach(int side in Signs)
        {
            double move=width*.247*side;
            m.Box(x+(north?move:0),y+.025,z+(north?0:move),length,.02,.045,Gold,a);
        }
        int count=(int)(length/.28);
        for(int i=0;i<count;i++)
        {
            double move=.28*(i-(count-1)*.5);
            m.Box(x+(north?0:move),y+.007,z+(north?move:0),.081,.011,width*.829,Stone,a);
        }
    }
    static void Lamp(CityScene s,MeshKit m,double x,double z)
    {
        if(s.Night)
        {
            m.Cyl(x,.012,z,.225,.009,"#E0B779",8);
            m.Cyl(x,.016,z,.15,.008,"#FFE2A2",8);
        }
        m.Cyl(x,.086,z,.083,.172,Dark,6,.072);
        m.Cyl(x,.34,z,.034,.409,Dark,6);
        m.Cyl(x,.569,z,.087,.062,Bronze,6,.113);
        m.Cyl(x,.66,z,.072,.159,s.Lamp,6,.101);
        m.Cyl(x,.785,z,.133,.108,Dark,6,0);
    }
    static void Pipe(MeshKit m,Point3D from,Point3D to)
    {
        m.Rod(from,to,.069,Bronze,7);
        var v=to-from;
        int count=(int)(v.Length/.92);
        for(int j=1;j<=count;j++)
        {
            var p=from+v*(j/(count+1d));
            m.Box(p.X,.079,p.Z,.145,.133,.145,Iron);
            m.Rod(p-v*.005,p+v*.005,.091,Edge,7);
        }
    }
}
