using System.Windows.Media.Media3D;

namespace Atelier;

internal static partial class Monuments
{
    static void Factory(Plot b)
    {
        var m=b.M;
        if(b.L==0){Yard(m,0,-.35,1.8,1.45,.92);Crate(m,.9,.26,.54);return;}
        m.Box(0,.42,-.02,2.83,.34,1.97,Brick);
        m.Box(0,.59,-.02,2.93,.12,2.05,Gold);
        m.Box(0,1.32,-.02,2.62,1.54,1.80,Blue);
        for(int i=-1;i<=1;i+=2)
        {
            for(int j=-1;j<=1;j+=2)
            {
                m.Box(1.255*i,1.27,.87*j,.16,1.69,.17,Copper);
                m.Box(1.255*i,1.95,.87*j,.21,.20,.22,Gilt);
            }
            for(int j=-1;j<=1;j++)
            {
                m.Box(1.32*i,1.35,j*.485,.09,1.15,.405,Iron);
                m.Box(1.37*i,1.38,j*.485,.045,.80,.28,b.Light);
                m.Box(1.4*i,1.34,j*.485,.035,.055,.30,Gold);
            }
            for(int j=-2;j<=2;j++)
            {
                m.Box(.47*j,1.34,.886*i,.42,1.135,.12,Ink);
                if(i==1 && j<1)continue;
                m.Box(.47*j,1.35,.96*i,.265,.86,.055,b.Light);
                m.Box(.47*j,1.39,.999*i,.293,.045,.044,Brass);
            }
        }
        m.Box(0,2.07,0,2.95,.17,2.06,Brass);
        m.Box(0,2.16,0,3,.12,2.15,Iron);
        for(int sign=-1;sign<=1;sign+=2)
        {
            double x=sign*.675;
            foreach(int side in new[]{-1,1})
            {
                var a=P(x+side*.715,2.22,1.02);
                var c=P(x,2.80,1.02);
                var d=P(x,2.80,-1.02);
                var e=P(x+side*.715,2.22,-1.02);
                if(side>0)m.Quad(e,d,c,a,Teal);else m.Quad(a,c,d,e,DarkTeal);
                Bar(m,a,c,Gold,.048);Bar(m,d,e,Gold,.048);
                for(int j=-1;j<=1;j++)
                    Bar(m,P(x+side*.715,2.235,.54*j),P(x,2.815,.54*j),Brass,.024);
            }
            foreach(int j in new[]{-1,1})
            {
                var a=P(x-.70*j,2.21,j*1.018);var c=P(x+.70*j,2.21,j*1.018);
                m.Tri(a,c,P(x,2.8,j*1.018),Ink);
                m.Box(x,2.415,j*1.024,.338,.19,.035,b.Light);
                m.Box(x,2.415,j*1.044,.04,.205,.023,Iron);
            }
            Bar(m,P(x,2.80,-1.075),P(x,2.80,1.075),Gold,.06);
        }
        // 两轮节圆半径及角速度均按 2:1 配对。
        double mainX=-.36;
        b.Rotor(mainX,1.36,1.145,2,2.8).Gear(mainX,1.36,1.145,.852,.22,18,Gold);
        b.Rotor(.862,1.36,1.145,2,-5.6).Gear(.862,1.36,1.145,.426,.22,9,Clay);
        Bar(m,P(mainX,1.36,.93),P(mainX,1.36,1.35),Brass,.104,10);
        Bar(m,P(.862,1.36,.93),P(.862,1.36,1.35),Gold,.05);
        void Stack(double x,double z,double top,double r)
        {
            m.Cyl(x,(top+2.31)*.5,z,r*1.24,top-2.31,Brick,10,r*.9);
            for(int j=0;j<=3;j++)
            {
                double t=j/3d;
                m.Cyl(x,2.57+t*(top-2.62),z,(1.33-.3*t)*r,.084,j%2==0?Gold:Iron,10);
            }
            m.Cyl(x,top,z,r*1.19,.17,Brass,10,r*1.36);
            m.Cyl(x,top+.091,z,r,.018,Ink,10);
        }
        Stack(-.75,-.55,3.53,.215);
        Steam(b,-.75,3.61,-.55,0);
        Steam(b,-.75,3.61,-.55,.5);
        for(int j=0;j<4;j++)
        {
            double y=.32+j*.126;
            m.Box(-.81,y,1.028,.598,.076,.169,Copper);
            m.Box(.387,y,-1.023,.666,.054,.233,Iron);
        }
        m.Box(.47,.554,-1.009,1.524,.221,.337,Gold);
        for(int i=-1;i<=1;i+=2)
        {
            m.Box(.48+.629*i,.943,-1.117,.043,.711,.039,Iron);
            m.Box(.48+.629*i,.754,-1.117,.047,.111,.047,Gold);
        }
        m.Box(.48,1.296,-1.117,1.294,.046,.042,Brass);
        if(b.L>=2)
        {
            Stack(-1.17,-.21,3.09,.132);
            m.Cyl(.68,2.77,-.16,.41,.73,Brass,12);
            m.Ball(.68,3.12,-.16,.409,.33,.409,Copper,12);
            foreach(double h in new[]{2.87,3.11})m.Cyl(.68,h,-.16,.452,.082,Gold,12);
            Bar(m,P(.68,3.1,-.16),P(.68,3.10,.615),Gold,.108);
            Bar(m,P(.68,3.10,.615),P(.68,2.53,.615),Gold,.108);
            m.Ball(.68,3.1,.615,.136,.136,.136,Copper,8);
            Bar(m,P(.68,3,-.16),P(-.75,3,-.16),Brass,.09);
        }
        if(b.L>=3)
        {
            Stack(-.12,-.53,4,.143);
            Steam(b,-.12,4.09,-.53,.222);
            var fly=b.Rotor(.05,2.87,.565,2,-3.8);
            fly.Gear(.05,2.87,.565,.595,.13,14,Gold);
            Bar(m,P(.05,2.87,.76),P(.05,2.87,-.53),Copper,.082);
            for(int i=-1;i<=1;i+=2)
                Bar(m,P(.05,2.87,.73),P(.05+.47*i,2.21,.73),Iron,.069);
            Flag(m,.68,3.37,-.16,.86);
        }
        if(b.A)
        {
            var wheel=b.Rotor(1.59,1.35,-.04,0,2.8);
            wheel.Gear(1.59,1.35,-.04,.776,.24,15,Brass,0);
            wheel.Torus(1.715,1.35,-.04,.583,.045,Gold,0,18,5);
            Bar(m,P(1.26,1.35,-.04),P(1.819,1.35,-.04),Copper,.094);
        }
        if(b.B)
        {
            double x=-1.74;
            m.Cyl(x,.21,.29,.476,.42,Iron,12);
            m.Cyl(x,1.29,.29,.374,1.76,Teal,12);
            m.Ball(x,2.14,.29,.376,.325,.376,Brass,10);
            foreach(double y in new[]{.52,1.3,2.081})m.Cyl(x,y,.29,.411,.12,Gold,12);
            Pin(m,x,2.44,.29,.27,Brass,.082);
            m.Torus(x,2.725,.29,.172,.036,Red,1,12,5);
            Bar(m,P(x,1.88,.29),P(-1.31,1.88,.29),Gold,.098);
        }
    }

    static void Steam(Plot b,double x,double y,double z,double seed)
    {
        var steam=b.Part();
        var pivot=b.World(x,y,z);
        steam.Ball(x,y,z,.148,.139,.15,"#DBE5DF",7);
        steam.Ball(x+.108,y-.031,z-.084,.101,.093,.103,"#ADCAD5",7);
        b.S.Move(steam,scene=>{
            double u=(scene.GearTime*.347+seed)%1;
            double size=Math.Max(.001,Math.Pow(Math.Max(0,Math.Sin(u*Math.PI)),.71));
            var move=Matrix3D.Identity;
            move.ScaleAt(new Vector3D(size,size,size),pivot);
            move.Translate(new Vector3D(.68*u*u,u*1.53,-.24*u+.105*Math.Sin(u*Math.Tau)));
            return new MatrixTransform3D(move);
        });
    }

    static void ClockTower(Plot b)
    {
        var m=b.M;
        m.Cyl(0,.44,0,1.18,.36,Iron,8,1.05,22.5);
        m.Cyl(0,.63,0,1.15,.12,Gold,8,-1,22.5);
        if(b.L==0)
        {
            Yard(m,0,-.19,1.46,1.93,1.1);
            m.Cyl(0,.894,-.079,.486,.418,DarkTeal,8);
            m.Box(0,1.63,-.547,1.717,.092,.688,Teal);
            m.Box(0,1.671,-.547,1.734,.035,.739,Gold);
            m.Gear(.119,1.127,-.529,.429,.171,11,Brass);
            m.Box(0,1.935,-.131,.71,.228,.067,b.Light);
            m.Box(0,1.22,.31,1.24,1.16,.23,Iron);
            ClockFace(b,1.3,.435,.52,false);
            m.Gear(-.52,.72,.78,.346,.15,10,Gold);
            Crate(m,.76,.26,.78,.37);
            return;
        }
        double dial=b.L switch{1=>3.25,2=>3.70,_=>4.07};
        m.Box(0,(dial-.35)*.5,0,1.303,dial-1,1.303,Stone);
        for(int k=0;k<4;k++)
        {
            double a=k*90;
            Block(m,.645,(dial-.08)*.5,a,.83,dial-1.41,.127,Iron);
            Block(m,.732,1.24,a,.597,1.077,.113,Ink);
            Block(m,.797,1.235,a,.397,.881,.044,b.Light);
            Block(m,.835,1.24,a,.061,.967,.057,Brass);
            Block(m,.829,1.342,a,.437,.056,.036,Iron);
            Block(m,.819,1.569,a,.508,.066,.081,Gold);
            Block(m,.819,.815,a,.517,.114,.081,Gold);
            Block(m,.726,1.256,a,.971,.843,.092,Ink);
            Block(m,.864,1.72,a,.671,.11,.203,Gold);
            Block(m,.888,(dial-.35)*.5,a+45,.21,dial-1,.226,Brick);
            Block(m,.991,(dial-.35)*.5,a+45,.113,dial-.92,.095,Brass);
            if(b.L>1)
            {
                Block(m,.734,(dial+.90)*.5,a,.555,dial-2.91,.081,b.Light);
                Block(m,.787,(dial+.90)*.5,a,.057,dial-2.91,.08,Gold);
                Block(m,.811,(dial+.90)*.5,a,.612,.062,.057,Brass);
                for(int side=-1;side<=1;side+=2)
                {
                    var p=Polar(.875,1.958,a+side*25);
                    Pin(m,p.X,p.Y,p.Z,dial-2.832,Gold,.042);
                }
            }
        }
        if(b.L>=2)
        {
            m.Box(0,1.86,0,1.86,.174,1.86,Slate);
            m.Box(0,1.94,0,1.92,.066,1.92,Gold);
            var drive=b.Rotor(0,2.43,.862,2,1.66);
            drive.Gear(0,2.43,.862,.39,.108,12,Gold);
            Bar(m,P(0,2.43,.68),P(0,2.43,1.03),Brass,.08);
        }
        m.Box(0,dial,0,1.77,1.76,1.77,Blue);
        foreach(int i in new[]{-1,1})
        {
            m.Box(0,dial+i*.842,0,2.035,.154,2.035,Iron);
            m.Box(0,dial+i*.898,0,2.107,.072,2.107,Gold);
        }
        for(int k=0;k<4;k++)
        {
            double a=45+k*90;
            Block(m,1.199,dial,a,.204,1.716,.237,Brass);
            var p=Polar(1.212,dial+.926,a);
            m.Cyl(p.X,p.Y+.194,p.Z,.147,.379,Gold,6,.016);
        }
        ClockFace(b,dial,.89,.776,true);
        // 四角攒尖顶的屋面和压脊，主楼保持独立的天际线。
        double roof=dial+.94;
        m.Cyl(0,roof+.4,0,1.537,.80,DarkTeal,4,.546,45);
        m.Cyl(0,roof+.825,0,.577,.079,Gold,4,.544,45);
        for(int k=0;k<4;k++)
        {
            var a=45+k*90;
            Bar(m,Polar(1.526,roof+.01,a),Polar(.531,roof+.865,a),Gold,.049);
            var v=Polar(.932,roof+.211,a-45);
            var left=Polar(1.069,roof+.026,a-58);
            var right=Polar(1.069,roof+.026,a-32);
            var peak=Polar(.896,roof+.362,a-45);
            m.Tri(left,right,peak,Blue);
            Bar(m,left,peak,Gold,.03);Bar(m,peak,right,Gold,.03);
            m.Ball(v.X,v.Y-.06,v.Z,.075,.074,.075,b.Light,6);
        }
        m.Cyl(0,roof+.481,0,.98,.039,Brass,4,.931,45);
        m.Cyl(0,roof+1.011,0,.435,.33,Teal,8,.065);
        m.Ball(0,roof+1.206,0,.157,.157,.157,Gold,8);
        if(b.L>=3)
        {
            var star=b.Rotor(0,roof+1.22,0,1,2.15);
            star.Torus(0,roof+1.22,0,.427,.047,Gilt,2,18,5);
            star.Torus(0,roof+1.22,0,.356,.037,Brass,0,16,5);
            Pin(m,0,roof+1.22,0,.659,Gold,.03);
            m.Ball(0,roof+1.87,0,.083,.083,.083,Signal,7);
        }
        if(b.A)
        {
            for(int sign=-1;sign<=1;sign+=2)
            {
                double x=1.18*sign;
                m.Box(x*.85,dial-1.125,0,.733,.124,.202,Brass);
                m.Cyl(x,dial-1.44,0,.287,.51,Gold,10,.155);
                m.Cyl(x,dial-1.685,0,.346,.12,Brass,12);
                m.Ball(x,dial-1.78,0,.112,.11,.112,Ink,8);
            }
        }
        if(b.B)
        {
            Pin(m,.80,roof,-.8,1.448,Brass,.047);
            foreach(double h in new[]{.74,1.018,1.25})
                m.Box(.80,roof+h,-.8,1.41-h*.82,.038,.065,Gilt);
            m.Ball(.80,roof+1.49,-.8,.11,.109,.11,"!#FF6143",8);
        }
    }

    static void ClockFace(Plot b,double y,double d,double r,bool four)
    {
        var m=b.M;
        for(int i=0;i<(four?4:1);i++)
        {
            var a=i*90d;
            var p=Polar(d+.049,y,a);
            Bar(m,Polar(d-.046,y,a),Polar(d+.07,y,a),Gold,r,24);
            Bar(m,p,Polar(d+.092,y,a),b.S.Night?b.Light:Ivory,.872*r,24);
            double sn=Math.Sin(a*Rad),cs=Math.Cos(a*Rad);
            Point3D Face(double x,double h,double z)=>P(x*cs+z*sn,y+h,-x*sn+z*cs);
            for(int j=0;j<12;j++)
            {
                double t=j*Math.PI/6;
                Point3D Mark(double f)=>Face(f*r*Math.Sin(t),f*r*Math.Cos(t),d+.1);
                Bar(m,Mark(j%3==0?.593:.66),Mark(.811),Iron,j%3==0?.038:.025,5);
            }
            if(four)
            {
                m.Torus(p.X+sn*.055,p.Y,p.Z+cs*.055,.553*r,.014,Brass,i%2==0?2:0,20,4);
                for(int j=0;j<4;j++)
                {
                    double dx=(j%2==0?-.69:.69);
                    double dy=(j<2?.666:-.666);
                    var point=Face(dx,dy,d+.038);
                    m.Ball(point.X,point.Y,point.Z,.059,.059,.059,Gilt,6);
                }
            }
            // 对面表盘观察方向相反，两根针仍由同一组轴心传动。
            var center=Face(0,0,d+.138);
            for(int h=0;h<2;h++)
            {
                int side=i<=1?1:-1;
                var hand=four?b.Rotor(center.X,center.Y,center.Z,i%2==0?2:0,-side*(h==0?.33:3.96),side*(h==0?56:-63)):m;
                var to=four?Face(0,(h==0?.46:.68)*r,d+.138):Face((h==0?-.3:.41)*r,.43*r,d+.138);
                Bar(hand,center,to,h==0?Iron:Brick,h==0?.056:.037);
            }
            m.Ball(center.X,center.Y,center.Z,.073,.073,.073,Iron,7);
        }
    }
}
