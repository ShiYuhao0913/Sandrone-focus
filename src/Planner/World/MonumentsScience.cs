using System.Windows.Media.Media3D;

namespace Atelier;

internal static partial class Monuments
{
    static void Conservatory(Plot b)
    {
        var m=b.M;
        const string Green="#409667",Hedge="#255F55",Leaf="#89B758";
        void Bed(double x,double z,double y,double w)
        {
            m.Box(x,y+.12,z,w,.24,.398,Brick);
            m.Box(x,y+.255,z,w+.07,.073,.44,Stone);
            m.Box(x,y+.317,z,w,.16,.387,Hedge);
            for(int j=0;j<5;j++)
            {
                double u=x+w*(j-2)*.173;
                double v=y+.41+(j%2)*.118;
                m.Ball(u,v,z,.129,.157,.117,j%2==0?Green:Leaf,6);
                m.Ball(u,v+.116,z+.083,.072,.079,.078,j%2==0?"#F27C74":Gilt,6);
            }
        }
        m.Cyl(0,.36,0,1.31,.218,Copper,12);
        m.Cyl(0,.49,0,1.334,.087,Gold,12);
        if(b.L==0)
        {
            Yard(m,0,-.71,1.84,1.03,.59);
            m.Torus(0,.553,0,1.119,.057,Teal,1,16,5);
            m.Torus(0,1.296,0,.872,.054,Brass,1,16,5);
            m.Cyl(0,1.603,0,.172,.182,b.Light,8);
            for(int k=0;k<4;k++)
            {
                var a=Polar(1.23,.49,45+90*k);
                var c=Polar(.83,1.34,45+90*k);
                Bar(m,a,c,Teal,.055);Bar(m,c,P(0,1.67,0),Gold,.05);
            }
            Bed(0,.43,.53,1.09);
            Bed(-.075,-.401,.53,1.362);
            Crate(m,-1.18,.24,.55);
            return;
        }
        double y=b.L==1?1.29:1.59;
        Gallery(b,1.28,.53,y-.53,12,Teal,b.S.Night?"!#8EDCAE":"#57AB93");
        Dome(m,1.309,y,1.115,16,4,[DarkTeal,Teal,Cyan,Teal],1);
        m.Cyl(0,y+1.076,0,.41,.118,Gold,12,.345);
        m.Cyl(0,y+1.249,0,.282,.267,b.Light,8);
        for(int i=0;i<8;i++)
        {
            var p=Polar(.284,y+1.112,i*45);
            Pin(m,p.X,p.Y,p.Z,.304,DarkTeal,.027);
        }
        m.Cyl(0,y+1.48,0,.434,.265,Teal,8,.067);
        m.Ball(0,y+1.669,0,.113,.177,.113,Gilt,8);
        m.Box(0,.844,1.28,.765,1.18,.36,DarkTeal);
        m.Box(0,.832,1.472,.532,1.108,.05,Iron);
        m.Box(0,.86,1.514,.418,1.025,.047,b.Light);
        m.Box(0,.86,1.54,.042,1.025,.034,Gold);
        m.Box(0,1.433,1.294,1.03,.137,.59,Brass);
        foreach(int sign in new[]{-1,1})
        {
            var c=P(0,1.807,1.596);
            var a=P(sign*.514,1.493,1.596);
            var d=P(0,1.807,1.023);
            var e=P(sign*.514,1.493,1.023);
            if(sign>0)m.Quad(e,d,c,a,Teal);else m.Quad(a,c,d,e,Glass);
            Bar(m,a,c,Gilt,.047);
        }
        m.Box(0,.16,1.64,1.012,.24,.32,Stone);
        m.Tri(P(-.49,1.481,1.595),P(.49,1.481,1.595),P(0,1.798,1.595),DarkTeal);
        if(b.L>=2)
        {
            m.Torus(0,.717,0,1.389,.078,Brass,1,18,5);
            m.Torus(0,1.284,0,1.36,.056,Gold,1,18,5);
            for(int i=0;i<7;i++)
            {
                double a=i*45+45;
                var p=Polar(1.378,.715,a);
                Pin(m,p.X,p.Y,p.Z,.588,Gold,.051);
                m.Ball(p.X,1.286,p.Z,.069,.083,.069,Cold,6);
            }
        }
        if(b.L>=3)
        {
            for(int i=0;i<4;i++)
            {
                var p=Polar(1.455,.429,45+90*i);
                Pin(m,p.X,p.Y,p.Z,1.34,Wood,.071);
                m.Ball(p.X,1.368,p.Z,.277,.579,.277,Hedge,7);
                m.Ball(p.X,1.684,p.Z,.22,.473,.22,Green,7);
                m.Ball(p.X,1.957,p.Z,.178,.27,.178,Leaf,7);
            }
            var spray=b.Rotor(0,y+1.67,0,1,4.4);
            Bar(spray,P(-.645,y+1.716,0),P(.645,y+1.716,0),Gold,.037);
            foreach(int sign in new[]{-1,1})
            {
                Bar(spray,P(sign*.645,y+1.716,0),P(sign*.71,y+1.61,0),Gold,.041);
                spray.Ball(sign*.71,y+1.56,0,.047,.077,.047,Cold,6);
            }
        }
        if(b.A)
        {
            m.Box(-1.418,.54,.63,.521,.608,.62,Iron);
            m.Cyl(-1.43,1.02,.66,.206,.689,Copper,10);
            Bar(m,P(-1.43,1.34,.66),P(-1,1.34,.66),Gold,.095);
            var wheel=b.Rotor(-1.42,.8,1.03,2,-6.5);
            wheel.Gear(-1.42,.8,1.03,.446,.13,10,Gold);
            Bar(m,P(-1.42,.80,.67),P(-1.42,.80,1.199),Brass,.080);
        }
        if(b.B)
        {
            m.Box(1.734,.173,.354,1.017,.338,1.825,Iron);
            for(int i=-1;i<=1;i++)Bed(1.751,.33+i*.559,.337,.838);
        }
    }
    static void Observatory(Plot b)
    {
        var m=b.M;
        m.Cyl(0,.396,0,1.369,.234,Brick,12);
        m.Cyl(0,.537,0,1.402,.093,Gold,12);
        if(b.L==0)
        {
            Yard(m,.05,-.423,1.63,1.04,.579);
            m.Cyl(0,.612,0,1.086,.079,Blue,12);
            m.Torus(0,.655,0,1.018,.068,Brass,1,16,5);
            for(int i=0;i<12;i++)Block(m,.812,.655,30*i,.059,.032,.176,Gold);
            for(int i=0;i<3;i++)Bar(m,Polar(.593,.54,i*120),P(0,1.45,0),Gold,.04);
            Eye(m,P(0,1.432,0),.48);
            Crate(m,1.014,.58,.41,.4);
            return;
        }
        double y=b.L==1?1.38:1.774;
        Gallery(b,1.182,.58,y-.58,12,Blue,b.Light);
        m.Cyl(0,y+.092,0,1.486,.139,Brass,16);
        m.Cyl(0,y+.175,0,1.479,.065,Slate,16);
        Rail(m,1.423,y+.209,16);
        for(int i=0;i<6;i++)
        {
            double a=60*i+15;
            Bar(m,Polar(1.115,y-.459,a),Polar(1.39,y+.033,a),Brass,.062);
            var p=Polar(1.447,y+.103,a);
            m.Ball(p.X,p.Y,p.Z,.048,.039,.048,b.Light,6);
        }
        var top=b.Rotor(0,y,0,1,.441);
        top.Cyl(0,y+.323,0,1.143,.222,DarkTeal,16);
        Dome(top,1.14,y+.402,.866,16,4,[Blue,Slate,Iron,Blue]);
        top.Cyl(0,y+1.225,0,.468,.215,Brass,12,.336);
        if(b.L>=2)
        {
            top.Cyl(0,y+1.46,0,.189,.408,Gold,8);
            Eye(top,P(0,y+1.637,0),1.17);
        }
        else
        {
            top.Torus(0,y+1.674,0,.412,.04,Gilt,2,16,5);
            top.Torus(0,y+1.674,0,.412,.036,Brass,0,16,5);
            top.Ball(0,y+1.674,0,.159,.159,.159,Signal,8);
        }
        if(b.L>=3)
        {
            var ring=b.Rotor(0,y,0,1,-1.314);
            ring.Gear(0,y+.627,0,1.21,.097,21,Brass,1);
            for(int i=0;i<3;i++)
            {
                var p=Polar(1.331,y+.628,120*i);
                Bar(ring,P(0,p.Y,0),p,Gold,.036);
                ring.Ball(p.X,p.Y,p.Z,.136,.135,.136,i==0?Signal:i==1?Cold:Clay,8);
            }
            var arm=b.Rotor(0,y,0,1,.441);
            arm.Torus(0,y+1.633,0,.707,.035,Gilt,2,20,5);
            arm.Torus(0,y+1.633,0,.717,.035,Gold,0,20,5);
        }
        if(b.A)
        {
            m.Box(-1.148,y+.248,.86,.736,.143,.845,Iron);
            for(int i=0;i<3;i++)
            {
                var p=Polar(.338,y+.313,i*120);
                Bar(m,P(p.X-1.15,p.Y,p.Z+.853),P(-1.15,y+.811,.853),Gold,.042);
            }
            Eye(m,P(-1.149,y+.826,.853),.456);
        }
        if(b.B)
        {
            double x=1.518;
            m.Cyl(x,.351,0,.358,.607,Iron,8,.262);
            Pin(m,x,.64,0,2.228,Brass,.102);
            m.Cyl(x,2.82,0,.324,.219,Gold,8);
            m.Cyl(x,3.121,0,.217,.415,Cold,8);
            m.Cyl(x,3.517,0,.396,.402,Teal,8,.015);
            var ray=b.Rotor(x,3.2,0,1,6);
            for(int i=0;i<4;i++)
            {
                var p=Polar(.239,2.917,i*90);
                Pin(ray,p.X+x,p.Y,p.Z,.417,Iron,.035);
            }
        }
    }

    // 用同一条光轴连接目镜、筒身、调焦环和前端镜片。
    static void Eye(MeshKit m,Point3D center,double scale)
    {
        var dir=new Vector3D(.633,.608,.475);dir.Normalize();
        Point3D At(double k)=>center+dir*(k*scale);
        void Ring(double at,double w,double r,string color)=>Bar(m,At(at),At(at+w),color,r*scale,12);
        m.Rod(At(-.516),At(.898),.111*scale,Blue,12,.273*scale);
        Ring(-.607,.218,.118,Gold);Ring(-.376,.089,.183,Brass);
        Ring(-.140,.248,.221,Gold);Ring(.276,.106,.266,Brass);
        Ring(.586,.082,.288,Gilt);Ring(.764,.311,.318,Gold);
        Ring(1.069,.015,.281,Ink);Ring(1.080,.017,.235,Cold);
    }
}
