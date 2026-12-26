using System.Windows.Media.Media3D;
using static System.Math;

namespace Atelier;

internal static partial class RailJourney
{
    private sealed class Train
    {
        private const double Axle=-.43+Wheel;
        private readonly TranslateTransform3D motion=new();
        private readonly AxisAngleRotation3D rotation=new(MeshKit.Axis(2),0);
        private readonly TranslateTransform3D[] doors=[new(),new()],rods=[new(),new()],shades=[new(),new()];

        internal Train(CityScene scene,Model3DGroup root,int direction)
        {
            var train=new Model3DGroup{Transform=motion};
            root.Children.Add(train);
            var coach=new MeshKit(-1);
            Saloon(coach,scene.Lamp);
            Engine(coach,direction,scene.Lamp);
            Attach(scene,train,coach);
            foreach(double x in new[]{-1.11,1.11,1.95*direction,2.38*direction,2.81*direction})
            {
                var wheels=new MeshKit(-1);
                Wheels(wheels,x);
                Attach(scene,train,wheels,new RotateTransform3D(rotation,new(x,Axle,0)));
            }
            for(int i=0;i<2;i++)
            {
                int sign=Sides[i];
                // 观景篷分两片收进软座上方的导槽，正中没有横梁遮挡乘客。
                var shade=new MeshKit(-1);
                shade.Box(sign*.406,1.351,0,.812,.066,1.49,Jade);
                shade.Box(sign*.406,1.352,.752,.812,.092,.028,Gold);
                shade.Box(sign*.024,1.39,0,.041,.029,1.482,Gold);
                shade.Box(sign*.264,1.351,.768,.314,.062,.012,Blue);
                for(int j=0;j<3;j++)shade.Box(sign*(.166+.097*j),1.351,.779,.047,.031,.012,j==0?Signal:scene.Lamp);
                Attach(scene,train,shade,shades[i]);
                var gate=new MeshKit(-1);
                gate.Box(sign*.287,.333,Gate,.571,.036,.032,Gold);
                gate.Box(sign*.287,.079,Gate,.571,.044,.031,Brass);
                gate.Box(sign*.026,.203,Gate,.041,.269,.031,Gold);
                gate.Box(sign*.531,.203,Gate,.037,.269,.031,Gold);
                gate.Box(sign*.286,.205,Gate,.463,.188,.018,Jade);
                gate.Box(sign*.286,.205,Gate+.014,.255,.057,.011,Gold);
                gate.Box(sign*.286,.205,Gate+.024,.188,.021,.01,Signal);
                Attach(scene,train,gate,doors[i]);
                var link=new MeshKit(-1);
                link.Box(direction*2.38,Axle,sign*.612,.948,.037,.031,Brass);
                for(int n=-1;n<=1;n++)
                {
                    double pin=direction*(2.38+n*.43);
                    link.Rod(new(pin,Axle,sign*.527),new(pin,Axle,sign*.642),.031,Gold,8);
                }
                Attach(scene,train,link,rods[i]);
            }
        }

        // 从路程直接解算轮相位，暂停、加速或中途跟随都不会让连杆和轮毂脱节。
        internal void Position(double x,double open,double skylight)
        {
            motion.OffsetX=x;
            double phase=-x/Wheel;
            rotation.Angle=phase*180/PI%360;
            for(int i=0;i<2;i++)
            {
                doors[i].OffsetX=Sides[i]*open*.565;
                shades[i].OffsetX=Sides[i]*skylight*.803;
                double crank=phase+i*PI/2;
                rods[i].OffsetX=.091*Cos(crank);rods[i].OffsetY=.091*Sin(crank);
            }
        }

        private static void Wheels(MeshKit m,double x)
        {
            m.Rod(new(x,Axle,-.48),new(x,Axle,.48),.056,Iron,10);
            foreach(int side in Sides)
            {
                m.Rod(new(x,Axle,.411*side),new(x,Axle,.499*side),Wheel,Iron,18);
                m.Torus(x,Axle,.506*side,.137,.016,Gold,2,16,5);
                m.Rod(new(x,Axle,.501*side),new(x,Axle,.549*side),.046,Gold,10);
                for(int i=0;i<7;i++)
                {
                    double a=i*Tau/7;
                    m.Rod(new(x,Axle,.509*side),new(x+.13*Cos(a),Axle+.13*Sin(a),.509*side),.013,Brass,5);
                }
            }
        }

        private static void Saloon(MeshKit m,string lamp)
        {
            m.Box(0,-.132,0,3.11,.124,.761,Iron);
            m.Box(0,-.074,0,3.16,.092,1.494,Blue);
            m.Box(0,-.041,0,3.17,.031,1.503,Gold);
            m.Box(0,-.013,0,3.102,.026,1.48,Timber);
            for(int i=-4;i<=4;i++)m.Box(i*.331,.001,0,.009,.002,1.46,Brass);
            m.Box(0,.171,-.692,3.016,.342,.066,Jade);
            m.Box(0,.355,-.692,3.018,.043,.079,Gold);
            m.Box(0,1.248,-.692,3.018,.068,.079,Gold);
            foreach(int side in Sides)
            {
                double x=side*1.471;
                m.Box(x,.198,0,.084,.396,1.416,Jade);
                m.Box(x,.402,0,.094,.048,1.432,Gold);
                m.Box(side*1.058,.203,.665,.902,.409,.081,Blue);
                m.Box(side*1.058,.403,.666,.927,.041,.087,Gold);
                m.Box(side*1.058,.081,.665,.926,.036,.084,Brass);
                m.Box(side*1.058,.238,.705,.754,.216,.017,Lacquer);
                m.Box(side*1.058,.244,.716,.692,.03,.014,Gold);
                m.Gear(side*1.283,.244,.733,.116,.023,12,Gold);
                m.Box(side*.551,.759,-.687,.054,.923,.064,Brass);
                m.Box(side*.551,.448,-.687,.097,.163,.085,Gold);
                // 两侧软座留出正中的贯通通道。低门收纳进侧板外槽，开门后净宽超过一个身高。
                m.Box(side*1.23,.165,0,.355,.33,1.194,Timber);
                m.Box(side*1.23,.347,0,.393,.089,1.231,Lacquer);
                m.Box(side*1.417,.514,0,.093,.355,1.228,Lacquer);
                m.Box(side*1.417,.71,0,.112,.047,1.251,Gold);
                for(int i=-3;i<=3;i++)
                {
                    m.Box(side*1.366,.548,i*.166,.019,.289,.012,Timber);
                    m.Ball(side*1.351,.561,i*.166,.017,.017,.017,Gold,6);
                }
                foreach(int end in Sides)
                {
                    double z=end*.671;
                    m.Cyl(x,.642,z,.054,1.284,Jade,8);
                    m.Cyl(x,.468,z,.058,.193,Brass,8);
                    m.Cyl(x,1.178,z,.078,.165,Gold,8,.119);
                    m.Rod(new(x,1.033,z),new(x-side*.259,1.284,z),.025,Gold,6);
                    m.Cyl(side*1.26,1.227,end*.528,.056,.123,lamp,8);
                    m.Cyl(side*1.26,1.161,end*.528,.067,.034,Gold,8);
                }
            }
            m.Box(0,1.281,-.69,3.152,.058,.126,Brass);
            foreach(int side in Sides)
            {
                double x=side*1.213;
                m.Box(x,1.278,0,.86,.049,1.543,Gold);
                m.Box(x,1.455,0,.875,.076,1.619,Blue);
                m.Box(x,1.498,0,.841,.023,1.576,Brass);
                m.Box(side*1.637,1.371,0,.039,.179,1.543,Blue);
                foreach(int end in Sides)m.Box(x,1.364,end*.798,.871,.155,.031,Blue);
                m.Rod(new(x-.378,1.56,0),new(x+.378,1.56,0),.126,Jade,12);
                for(int j=-1;j<=1;j++)
                {
                    m.Box(x+.296*j,1.525,0,.048,.037,1.413,Gold);
                    m.Torus(x+.296*j,1.56,0,.126,.014,Gold,0,12,4);
                    m.Box(x+.191*j,1.365,.821,.122,.045,.019,j==0?Signal:lamp);
                }
            }
        }

        private static void Engine(MeshKit m,int dir,string lamp)
        {
            m.Box(dir*1.694,-.121,0,.352,.043,.138,Brass);
            m.Box(dir*2.42,-.123,0,1.346,.126,.733,Iron);
            m.Box(dir*2.42,-.033,0,1.326,.069,1.086,Gold);
            m.Box(dir*2.42,.072,0,1.286,.161,1.021,Jade);
            m.Rod(new(dir*1.864,.386,0),new(dir*2.968,.386,0),.371,Blue,16);
            foreach(double x in new[]{1.886,2.213,2.627,2.909})
                m.Rod(new(dir*x,.386,0),new(dir*(x+.041),.386,0),.382,Gold,16);
            m.Rod(new(dir*2.968,.386,0),new(dir*3.044,.386,0),.356,Brass,16);
            m.Rod(new(dir*3.044,.386,0),new(dir*3.08,.386,0),.245,Iron,16);
            m.Rod(new(dir*3.08,.386,0),new(dir*3.128,.386,0),.151,lamp,14);
            foreach(int side in Sides)
            {
                m.Rod(new(dir*1.886,.245,side*.407),new(dir*2.908,.245,side*.407),.032,Gold);
                m.Rod(new(dir*1.886,.431,side*.407),new(dir*2.908,.431,side*.407),.024,Brass);
                m.Box(dir*2.402,.387,side*.385,.29,.115,.075,Lacquer);
                m.Box(dir*2.402,.387,side*.427,.213,.042,.016,Cream);
                m.Cyl(dir*1.975,.284,side*.43,.06,.413,Brass,8);
                m.Cyl(dir*1.975,.558,side*.43,.06,.135,Honey,8);
                m.Cyl(dir*1.975,.658,side*.43,.093,.065,Gold,8,.037);
            }
            m.Cyl(dir*2.682,.857,0,.117,.312,Iron,12,.152);
            m.Cyl(dir*2.682,1.039,0,.16,.149,Brass,12,.208);
            m.Cyl(dir*2.682,1.127,0,.213,.045,Gold,12);
            m.Cyl(dir*2.682,1.153,0,.156,.016,Iron,12);
            m.Cyl(dir*2.135,.765,0,.161,.2,Brass,12);
            m.Ball(dir*2.135,.88,0,.161,.112,.161,Gold,12);
        }
    }
}
