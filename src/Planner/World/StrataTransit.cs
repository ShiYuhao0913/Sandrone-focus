using System.Windows.Media.Media3D;
using static System.Math;

namespace Atelier;

internal static partial class Strata
{
    // 所有桥都按两端的世界坐标定向。轨顶、拱肋与运行包络分开，桥端留出缓冲器长度。
    private static void Connect(CityScene s,int level,int a,int b)
    {
        var (ax,y,az)=SpirePlan.Point(a);
        var (bx,_,bz)=SpirePlan.Point(b);
        double dx=bx-ax,dz=bz-az;
        double span=Sqrt(dx*dx+dz*dz);
        double ux=dx/span,uz=dz/span;
        var origin=new Point3D((ax+bx)/2,y,(az+bz)/2);
        double yaw=-Atan2(dz,dx)*180/PI;
        var m=s.Batch(100+a);
        m.Origin=origin;m.Yaw=yaw;
        double half=span*.5-3.71;
        int line=level%3;
        string paint=line switch{0=>Clay,1=>Teal,_=>Deep};
        string signal=line switch{0=>Ember,1=>Cyan,_=>s.Lamp};
        m.Box(0,-.145,0,2*half,.3,1.21,Steel);
        m.Box(0,-.46,0,2*half,.35,.64,Coal);
        m.Box(0,-.69,0,2*half,.12,.43,Brass);
        foreach(int sign in Signs)
        {
            m.Box(0,.051,sign*.263,2*half,.092,.085,Gold);
            m.Box(0,-.197,sign*.603,2*half,.214,.083,paint);
            m.Box(0,-.074,sign*.608,2*half,.058,.082,Gold);
            m.Box(0,.13,sign*.582,2*half,.082,.061,Steel);
            m.Box(sign*(half-.35),.19,0,.25,.36,.89,Bronze);
            m.Box(sign*(half-.35),.37,0,.19,.061,.72,signal);
        }
        int segments=2*(int)Clamp(Ceiling(half/2.4),1,8);
        for(int i=0;i<=segments;i++)
        {
            double x=half*(i*2d/segments-1);
            m.Box(x,-.45,0,.094,.59,.97,Bronze);
            foreach(int sign in Signs)m.Box(x,.093,sign*.582,.11,.215,.11,signal);
        }
        if(half>3.9 && line==1)Suspension(m,half-.35,signal);
        else if(half>2.45 && line==2)Arcade(m,half-.35,signal);
        else
        {
            foreach(int sign in Signs)
            {
                var start=new Point3D(-half,-.303,sign*.55);
                for(int i=1;i<=segments;i++)
                {
                    var end=new Point3D(half*(i*2d/segments-1),i%2==0?-.303:-.78,sign*.55);
                    m.Rod(start,end,.06,Brass,4);start=end;
                }
            }
        }

        // 两端都使用同一段轨道的边界，缩短短跨车辆；加减速连续，车辆停靠时不会越过止挡。
        double scale=Clamp((half-.75)/2.7,.55,1);
        double run=half-.57-1.31*scale;
        if(run<.1)return;
        var car=s.Batch(100+b);
        car.Origin=origin;car.Yaw=yaw;
        car.Box(0,.176,0,2.52*scale,.145,.64,Coal);
        car.Box(0,.34,0,2.45*scale,.21,.77,paint);
        if(line==0)
        {
            foreach(int sign in Signs)
            {
                car.Box(sign*.58*scale,.682,0,1.09*scale,.489,.721,sign<0?Bronze:Teal);
                foreach(int offset in Signs)car.Box((sign*.58+offset*.36)*scale,.68,0,.078*scale,.52,.75,Gold);
            }
        }
        else
        {
            car.Box(0,.614,0,2.36*scale,.35,.733,signal);
            car.Box(0,.832,0,2.44*scale,.122,.801,Brass);
            car.Box(0,.929,0,2*scale,.078,.685,paint);
            for(int i=-2;i<=2;i++)car.Box(i*.492*scale,.621,0,.078*scale,.379,.757,Coal);
        }
        foreach(int sign in Signs)car.Box(sign*1.237*scale,.364,0,.057*scale,.117,.41,s.Lamp);
        s.Move(car,c=>{
            double offset=run*Cos(c.TrainTime*Min(1.23,(line+3.9)/run)+.76*a+.49*b);
            return new TranslateTransform3D(ux*offset,0,uz*offset);
        });
    }

    private static void Suspension(MeshKit m,double half,string signal)
    {
        double peak=Min(3.21,1+half*.34);
        foreach(int sign in Signs)
        {
            foreach(int side in Signs)
            {
                double x=sign*(half-1),z=side*.57;
                m.Box(x,peak/2,z,.209,peak,.156,Teal);
                m.Box(x,peak,z,.19,.39,.183,signal);
                m.Rod(new(x,peak-.17,z),new(sign*half,.19,z),.058,Brass,4);
            }
            m.Box(sign*(half-1),peak-.235,0,.22,.17,1.35,Gold);
            var start=new Point3D(-half+1,peak-.17,sign*.57);
            for(int i=1;i<=6;i++)
            {
                double u=(i-3)/3d;
                var end=new Point3D((half-1)*u,.57+(peak-.74)*u*u,sign*.57);
                m.Rod(start,end,.054,Gold,4);
                if(i!=6)m.Rod(end,new(end.X,.137,end.Z),.029,Brass,4);
                start=end;
            }
        }
    }

    private static void Arcade(MeshKit m,double half,string signal)
    {
        m.Box(0,1.65,0,half*2,.114,.12,Brass);
        int portals=(int)Clamp(Ceiling(half*.67),2,6);
        for(int i=0;i<=portals;i++)
        {
            double x=half*(i*2d/portals-1);
            foreach(int sign in Signs)
            {
                m.Box(x,.61,sign*.59,.123,1.22,.108,Deep);
                m.Rod(new(x,1.18,sign*.59),new(x,1.64,0),.079,Gold,4);
            }
            m.Box(x,1.49,0,.23,.15,.19,signal);
        }
    }
}
