using System.Windows.Media.Media3D;
using static System.Math;

namespace Atelier;

internal static partial class Island
{
    static void Quarter(CityScene s,MeshKit m)
    {
        int stage=Stage(s);
        foreach(int side in Signs)
        {
            // 内外轨之间容纳两列无罩齿轮组，背面通过横置主轴相连。
            SmallDrive(s,m,7.46*side,-1.718,side);
            Transmission(s,m,side,stage);
            foreach(int dir in Signs)
            {
                double x=side*3.48,z=dir*4.855;
                m.Box(x,.069,z,1.88,.127,.932,Dark);
                m.Box(x,.161,z,1.674,.091,.913,Bronze);
                m.Rod(new(x-.732,.45,z),new(x+.732,.45,z),.263,dir>0?TealTone:Iron,10);
                foreach(int d in Signs)
                {
                    m.Rod(new(x+d*.633,.45,z),new(x+d*.747,.45,z),.321,Gold,10);
                    m.Rod(new(x+d*.747,.45,z),new(x+d*.809,.45,z),.188,Dark,8);
                }
                if(stage>=4)
                {
                    m.Cyl(x,.67,z,.115,.306,Iron,8);
                    m.Torus(x,.862,z,.196,.047,Gold,1,10,5);
                    m.Box(x,.86,z,.399,.042,.044,Bronze);
                }
                if(stage>=5)
                {
                    double px=side*5.014;
                    Tank(m,px,dir*4.505,dir<0?.983:.683);
                    m.Rod(new(px,.255,dir*4.505),new(x,.255,z),.055,Gold,7);
                }
            }
            if(stage>=7)
            {
                for(int i=0;i<3;i++)
                    Tank(m,side*(6.19+.458*i),-3.44,.82+.38*(i%2));
            }
        }
    }

    const string TealTone="#2C7F7B";
    static void SmallDrive(CityScene s,MeshKit m,double x,double z,int side)
    {
        m.Cyl(x,.075,z,1.182,.15,Dark,24);
        m.Cyl(x,.171,z,1.084,.06,Iron,24);
        m.Torus(x,.218,z,1.032,.038,Bronze,1,24,5);
        var pinion=s.Batch();
        pinion.Gear(x,.347,z,.997,.18,19,Gold,1);
        pinion.Cyl(x,.488,z,.176,.066,Ink,8);
        pinion.Cyl(x,.544,z,.131,.058,Edge,6);
        s.Spin(pinion,new(x,.347,z),1,side*16);
        foreach(int j in Signs)
        {
            m.Cyl(x+j*.947,.15,z-.843,.164,.31,Bronze,8);
            m.Cyl(x+j*.947,.33,z-.843,.091,.077,s.Lamp,6);
        }
    }
    static void Transmission(CityScene s,MeshKit m,int side,int stage)
    {
        double x=7.471*side;
        const double z=1.872;
        m.Box(x,.09,z,2.468,.16,2.198,Dark);
        m.Box(x,.195,z,2.296,.104,2.087,Iron);
        m.Box(x,.244,z,2.224,.072,1.909,Bronze);
        m.Box(x,.316,z,2.148,.08,1.859,Ink);
        foreach(int j in Signs)
        {
            double tx=x+j*.902;
            m.Box(tx,.855,z-.061,.228,1.133,1.267,Iron);
            m.Box(tx,1.319,z-.061,.286,.119,1.358,Bronze);
            m.Box(tx,.521,z-.061,.269,.115,1.357,Bronze);
            m.Rod(new(tx,.61,z+.477),new(tx,1.315,z-.541),.065,Edge,5);
        }
        double radius=stage>=5?1.104:.849;
        double y=radius+.461;
        double shaft=z+.647;
        m.Rod(new(x,y,z-.852),new(x,y,shaft),.429,Iron,12);
        m.Rod(new(x,y,z-.689),new(x,y,z-.568),.573,Gold,12);
        m.Rod(new(x,y,z+.257),new(x,y,z+.404),.559,Gold,12);
        m.Rod(new(x,y,z-.883),new(x,y,z-.802),.298,Dark,10);
        foreach(int j in Signs)
        {
            var pivot=new Point3D(x,y,z+.692*j);
            var wheel=s.Batch();
            wheel.Gear(pivot.X,pivot.Y,pivot.Z,radius,.194,18,s.Night?"!#AC693B":j>0?Gold:Bronze);
            wheel.Torus(x,y,pivot.Z+j*.098,radius*.779,.03,s.Night?"!#F3AF51":Edge,2,24,5);
            wheel.Rod(pivot,pivot+new Vector3D(0,0,.168*j),.23,Ink,10);
            wheel.Rod(pivot+new Vector3D(0,0,.168*j),pivot+new Vector3D(0,0,.211*j),.162,Gold,6);
            for(int k=0;k<6;k++)
            {
                double a=k*PI/3;
                var p=pivot+new Vector3D(radius*.523*Cos(a),radius*.523*Sin(a),.092*j);
                wheel.Rod(p,p+new Vector3D(0,0,.052*j),.042,Bronze,6);
            }
            s.Spin(wheel,pivot,2,side*13.3);
        }
        if(stage<5)return;
        // 18 齿主轮带动 12 齿从轮，转速比取齿数的倒数，支座藏在两轮背后。
        double small=radius*2/3;
        double hubY=y+(small+radius)*.932;
        m.Box(x,hubY-.687,z,.42,1.854,.55,Iron);
        m.Box(x,hubY,z,.592,.308,.713,Bronze);
        m.Rod(new(x,hubY,z-.41),new(x,hubY,shaft),.167,Dark,8);
        var pinion=s.Batch();
        pinion.Gear(x,hubY,z+.692,small,.164,12,Bronze);
        pinion.Torus(x,hubY,z+.779,small*.75,.036,Gold,2,20,4);
        pinion.Rod(new(x,hubY,z+.74),new(x,hubY,z+.838),.157,Dark,8);
        pinion.Rod(new(x,hubY,z+.84),new(x,hubY,z+.882),.088,s.Lamp,6);
        s.Spin(pinion,new(x,hubY,z+.692),2,-side*19.95,12.6);
        if(stage>=7)
        {
            foreach(int j in Signs)
            {
                var p=new Point3D(x+j*.87,.37,z-.335);
                m.Cyl(p.X,1.436,p.Z,.126,2.317,TealTone,8);
                m.Cyl(p.X,2.451,p.Z,.194,.139,Gold,8);
                m.Rod(p+new Vector3D(0,2.15,0),new(x,hubY,z-.164),.111,Bronze,6);
                m.Cyl(p.X,2.654,p.Z,.083,.174,s.Lamp,8);
            }
        }
    }
    static void Tank(MeshKit m,double x,double z,double h)
    {
        m.Cyl(x,h*.474,z,.207,h*.948,Green,10);
        m.Cyl(x,.131,z,.239,.21,Dark,10,.221);
        m.Cyl(x,h*.872,z,.217,.084,Gold,10);
        m.Cyl(x,h+.018,z,.224,.168,Gold,10,.126);
        m.Cyl(x,h+.137,z,.077,.124,Dark,8);
    }
}
