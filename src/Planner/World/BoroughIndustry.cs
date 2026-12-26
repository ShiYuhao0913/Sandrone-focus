using System.Windows.Media.Media3D;
using static System.Math;

namespace Atelier;
internal static partial class Borough
{
    sealed partial class Lot
    {
        // 两根平行轴按 2:1 速比啮合。偏心销和滑块由同一相位驱动。
        void Mill()
        {
            double side=(V&1)==0?1:-1;
            double h=1.73+L*.178;
            double x=-.469*side;
            M.Box(0,.399,-.276,2.968,.454,2.287,Ink);
            M.Box(0,.706,-.276,2.745,.192,2.197,Bronze);
            M.Box(0,1.079,-.442,2.581,.612,1.752,Enamel);
            M.Box(0,1.391,-.442,2.693,.168,1.939,Iron);
            for(int i=-4;i<=4;i++)
            {
                Panel(.297*i,.445,.883,.183,.27,Fire);
                if(D)Panel(.297*i,.453,.897,.115,.172,Lamp);
            }
            foreach(int t in Signs)
            {
                double q=x*1.323+t*.609;
                Beam(P(q,1.403,-.649),P(x,h,.432),.087,Gold);
            }
            M.Box(x,h*.5+.671,.139,.342,h-1.261,.483,Steel);
            M.Rod(P(x,h,-.437),P(x,h,1.059),.185,Iron,8);
            double pitch=.959;
            var wheel=Cog(x,h,.826,pitch,14,30,Gold,false,0,.224);
            wheel.Rod(P(x+.59,h,.893),P(x+.59,h,1.185),.129,Brass,7);
            wheel.Rod(P(x+.59,h,1.147),P(x+.59,h,1.241),.091,Ink,7);
            if(L>=2)
            {
                double b=x+side*pitch*1.5;
                M.Box(b,(h+1.357)*.5,.165,.317,h-1.21,.357,Brass);
                M.Rod(P(b,h,-.224),P(b,h,1.098),.128,Iron,7);
                Cog(b,h,.826,pitch*.5,7,-60,Clay,false,side<0?180d/7:0,.217);
            }
            if(L>=3)
            {
                // 偏心销在横向槽中滑动，通过轭架将旋转变成直线运动。
                var yoke=Slider(.59,0,30);
                foreach(int t in Signs)yoke.Box(x,h+t*.148,1.16,1.581,.085,.103,Steel);
                yoke.Box(x,h-.772,1.273,.132,1.43,.128,Gold);
                M.Box(x,.783,1.266,.42,1.196,.381,Iron);
                M.Box(x,1.362,1.266,.496,.204,.466,Brass);
                Panel(x,.771,1.466,.256,.763,Fire);
                if(D)
                {
                    Panel(x,.771,1.475,.147,.723,Lamp);
                    for(int k=-1;k<=1;k++)Panel(x,.771+k*.209,1.482,.282,.053,Steel);
                }
            }
            for(int i=0;i<(L>1?2:1);i++)
            {
                double cx=side*(.9-.813*i),z=-.914;
                double height=1.881+.322*L-i*.774+V%3*.19;
                int n=D?10:6;
                Drum(cx,1.392,z,.321,.251,height,n,i==0?Mahogany:Petrol,false);
                Drum(cx,1.594,z,.364,.351,.148,n,Gold);
                Drum(cx,1.16+height,z,.298,.316,.156,n,Brass);
                Drum(cx,1.321+height,z,.254,.254,.14,n,Fire,false);
                Drum(cx,1.461+height,z,.319,.352,.184,n,Ink);
                Drum(cx,1.645+height,z,.335,.31,.049,n,Glow);
                Drum(cx,1.694+height,z,.236,.253,.022,n,Fire);
                if(D)
                {
                    Drum(cx,1.904,z,.319,.317,.076,n,Brass);
                    for(int k=0;k<4;k++)
                    {
                        double a=k*PI*.5;
                        Beam(P(cx+.315*Cos(a),1.94,z+.315*Sin(a)),
                            P(cx+.263*Cos(a),1.181+height,z+.263*Sin(a)),.03,Brass);
                    }
                }
            }
        }

        // 锅炉中心采用宽发光带，开放式高压笼和外侧供汽管让夜景仍然能读出轮廓。
        void Power()
        {
            double h=1.726+L*.622+V%3*.333;
            int n=D?16:10;
            Drum(0,.174,0,1.421,1.233,.364,n,Petrol);
            Drum(0,.538,0,1.22,1.319,.133,n,Brass);
            Drum(0,.671,0,.801,.64,h-.671,n,Ink);
            Drum(0,1.04,0,.852,.68,h-1.395,n,Fire);
            for(int i=0;i<n;i++)
            {
                double a=i*Tau/n,x=Sin(a),z=Cos(a);
                Beam(P(.933*x,.611,.933*z),P(.731*x,h,.731*z),.064,i%2==0?Steel:Gold);
                if((i&1)==0 && D)
                    Beam(P(.84*x,1.051,.84*z),P(.684*x,h-.372,.684*z),.036,Lamp);
            }
            Drum(0,h-.392,0,.919,.984,.271,n,Iron);
            Drum(0,h-.13,0,.994,.827,.282,n,Bronze);
            Drum(0,h+.152,0,.803,.496,.364,n,Enamel);
            var rotor=Cog(0,h+.203,0,1.32,14,-18,Gold,true,0,.266,false);
            for(int i=0;i<6;i++)
            {
                double a=i*PI/3;
                Beam(P(.576*Cos(a),h+.203,.576*Sin(a)),P(.996*Cos(a),h+.203,.996*Sin(a)),.094,Brass,rotor);
            }
            Drum(0,h+.516,0,.512,.607,.131,n,Gold);
            Drum(0,h+.647,0,.336,.173,.432,8,Aqua);
            Drum(0,h+1.079,0,.226,.025,.378,7,Brass);
            for(int k=0;k<6;k++)
            {
                double a=Tau*k/6;
                double x=1.147*Cos(a),z=1.147*Sin(a);
                double y=1.086+L*.231;
                Pipe(P(x,.537,z),P(x,y,z),.127,k%2==0?Clay:Brass);
                Pipe(P(x*1.02,y,z*1.02),P(x*.64,y,z*.64),.126,Gold);
                if(D)Drum(x,.891,z,.161,.162,.171,7,Iron);
            }
            if(L>=2)Drum(0,h*.566,0,1.001,.995,.174,n,Gold);
            if(L>=3)
            {
                Drum(0,h*.566-.207,0,.979,.979,.136,n,Steel);
                Drum(0,h*.566+.212,0,.971,.971,.135,n,Steel);
                foreach(int t in Signs)
                {
                    M.Box(t*1.289,.79,1.189,.287,1.25,.287,Petrol);
                    M.Box(t*1.289,1.387,1.189,.354,.128,.354,Gold);
                    M.Box(t*1.289,1.587,1.189,.187,.281,.194,Aqua);
                }
            }
        }

        void Waterworks()
        {
            double h=1.657+L*.372+.183*(V%3);
            int n=D?14:8;
            M.Box(0,.277,0,2.935,.214,2.872,Steel);
            Mat(0,.391,.705,2.732,1.302,Teal);
            for(int i=-2;i<=2;i++)Mat(i*.461,.397,.607+(i%3)*.246,.44,.052,Aqua);
            double x=-.562,z=-.698;
            Drum(x,.38,z,.713,.732,.279,n,Bronze);
            Drum(x,.659,z,.698,.698,h-.659,n,Enamel);
            Drum(x,h-.554,z,.723,.723,.186,n,Aqua);
            Drum(x,h-.383,z,.751,.732,.119,n,Gold);
            Drum(x,h,z,.801,.55,.293,n,Steel);
            Drum(x,h+.293,z,.536,.175,.199,n,Brass);
            for(int i=0;i<(D?8:4);i++)
            {
                double a=i*Tau/(D?8:4);
                double x1=x+.702*Cos(a),z1=z+.702*Sin(a);
                Beam(P(x1,.611,z1),P(x1,h,z1),.032,Brass);
            }
            double axis=1.592;
            M.Box(0,.821,-.022,1.297,.935,.52,Ink);
            M.Rod(P(0,axis,-.459),P(0,axis,1.067),.154,Brass,8);
            var impeller=Cog(0,axis,.789,1.093,12,22,Gold,false,0,.257);
            for(int i=0;i<8;i++)
            {
                double a=Tau*i/8;
                var outwards=new Vector3D(Cos(a),Sin(a),0);var along=new Vector3D(-Sin(a),Cos(a),0);
                var mid=P(0,axis,.652)+outwards*1.087;
                Skin(impeller,mid,along*.196,MeshKit.Axis(2)*.307,Teal);
                Skin(impeller,mid+outwards*.016,along*.136,MeshKit.Axis(2)*.322,Turquoise);
            }
            foreach(int t in Signs)
                Beam(P(t*.772,.382,1.216),P(t*.035,axis,1.205),.061,Iron);
            M.Rod(P(0,axis,1.016),P(0,axis,1.313),.143,Bronze,7);
            M.Rod(P(0,axis,1.315),P(0,axis,1.389),.098,Aqua,7);
            if(L>=2)
            {
                double p=.817;
                Drum(p,.386,z,.49,.37,h-.499,n,Petrol);
                Drum(p,h-.121,z,.424,.497,.184,n,Gold);
                Pipe(P(p,h+.403,z),P(p,h-.101,z),.166,Clay);
                Pipe(P(p+.07,h+.403,z),P(x+.056,h+.403,z),.158,Gold);
                if(L>=3)
                {
                    Drum(p,h+.401,z,.193,.124,.438,7,Ink);
                    Drum(p,h+.802,z,.226,.212,.171,7,Aqua);
                    Drum(p,h+.941,z,.227,.194,.152,7,Brass);
                }
            }
        }
    }
}
