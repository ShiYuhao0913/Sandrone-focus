using System.Windows.Media.Media3D;

namespace Atelier;

internal static partial class Monuments
{
    static void RailStation(Plot b)
    {
        var m=b.M;
        m.Box(0,.109,.014,3.285,.228,2.09,Iron);
        m.Box(0,.231,.014,3.17,.065,2.009,Stone);
        if(b.L==0)
        {
            Yard(m,.09,-.449,2.31,.957,.711);
            m.Box(.076,1.24,-.496,2.641,.106,.864,Teal);
            m.Box(.076,1.224,-.072,2.656,.123,.035,Gold);
            m.Box(.191,.761,-.368,1.31,.804,.295,Blue);
            for(int j=-1;j<=1;j++)m.Box(.18+j*.339,.881,-.209,.261,.315,.051,b.Light);
            for(int j=-3;j<=3;j++)m.Box(.373*j,.314,.47,.162,.133,.743,Wood);
            foreach(double z in new[]{.241,.716})m.Box(0,.422,z,2.93,.079,.085,Gold);
            Crate(m,-.943,.269,-.249);Crate(m,.477,.269,-.249);
            return;
        }
        for(int j=-2;j<=2;j++)
        {
            double x=.718*j;
            for(int side=-1;side<=1;side+=2)
            {
                double z=.747*side;
                m.Box(x,.711,z,.197,.919,.325,Brick);
                m.Box(x,.464,z,.31,.398,.39,Iron);
                m.Box(x,1.017,z,.438,.203,.412,Brass);
                foreach(int sign in new[]{-1,1})
                {
                    if(Math.Abs(j+sign)>2)continue;
                    Bar(m,P(x,.75,z),P(x+sign*.317,1.071,z),Copper,.09);
                }
            }
        }
        m.Box(0,1.107,0,3.314,.18,2.089,Iron);
        m.Box(0,1.211,0,3.334,.088,2.133,Gold);
        m.Box(0,1.267,0,3.296,.043,2.089,Stone);
        m.Box(0,1.293,.951,3.274,.017,.077,Gilt);
        // 北侧的阶梯压在首层地面上，南侧站台给环线机车留出净空。
        for(int i=0;i<7;i++)
        {
            double h=.18*(i+1);
            m.Box(1.242,h*.5,-1.748+.106*i,.592,h,.14,i%2==0?Stone:Wood);
        }
        foreach(double x in new[]{.957,1.513})Bar(m,P(x,.39,-1.762),P(x,1.529,-1.067),Gold,.043);
        foreach(int side in new[]{-1,1})
        {
            for(int j=-1;j<=1;j++)
            {
                double x=j*1.272;
                double z=.603*side-.104;
                Pin(m,x,1.29,z,1.077,DarkTeal,.071);
                Pin(m,x,1.32,z,.20,Brass,.111);
                Bar(m,P(x,2.009,z),P(x,2.32,z-.333*side),Gold,.039);
            }
            m.Box(0,2.34,.722*side-.104,3.133,.103,.118,Gold);
            m.Box(0,2.212,.637*side-.104,2.82,.073,.114,Teal);
        }
        m.Box(.04,1.701,-.299,1.659,.841,.667,Blue);
        for(int j=-2;j<=2;j++)
        {
            m.Box(.304*j,1.762,.046,.236,.404,.057,b.Light);
            m.Box(.304*j,1.762,-.635,.236,.404,.036,b.Light);
            m.Box(.304*j,1.835,.081,.262,.041,.036,Gold);
            m.Box(.304*j,1.835,-.664,.262,.041,.036,Gold);
        }
        foreach(int side in new[]{-1,1})
        {
            m.Box(.04+side*.838,1.718,-.296,.052,.64,.438,Iron);
            m.Box(.04+side*.867,1.785,-.296,.039,.477,.28,b.Light);
            m.Box(.04+side*.884,1.836,-.296,.027,.048,.352,Brass);
            m.Box(.04,1.508,-.308+side*.416,1.73,.057,.146,Brass);
            m.Box(.04,2.03,-.308+side*.416,1.747,.051,.143,DarkTeal);
        }
        m.Box(.04,2.121,-.299,1.791,.078,.832,Gold);
        if(b.L==1)
            m.Box(0,2.436,-.104,3.062,.131,1.522,Teal);
        else
        {
            // 拱券顶沿站台长度展开，由若干扇形玻璃和纵桁装配。
            Point3D Rib(double x,int i)=>P(x,2.385+.498*Math.Sin(i*Math.PI/8),-.104+.752*Math.Cos(i*Math.PI/8));
            for(int i=0;i<8;i++)
            {
                m.Quad(Rib(-1.576,i),Rib(1.576,i),Rib(1.576,i+1),Rib(-1.576,i+1),i%2==0?Teal:Glass);
                foreach(double x in new[]{-1.566,-.801,0,.801,1.566})
                    Bar(m,Rib(x,i),Rib(x,i+1),Gold,.041);
            }
            foreach(double x in new[]{-1.55,1.55})
            {
                Bar(m,P(x,2.408,-.864),P(x,2.408,.653),Gold,.037);
                for(int i=2;i<=6;i+=2)
                {
                    var rim=Rib(x,i);Bar(m,P(x,2.423,rim.Z),rim,Gold,.026);
                }
            }
            Bar(m,Rib(-1.604,4),Rib(1.604,4),Gold,.077);
            foreach(int side in new[]{-1,1})
                m.Box(side*.94,1.552,.518,.459,.076,.222,Copper);
        }
        if(b.L>=3)
        {
            double x=-1.265;
            m.Box(x,2.951,-.598,.683,.702,.725,Blue);
            m.Box(x,2.992,-.598,.724,.364,.752,b.Light);
            m.Box(x,3.293,-.598,.866,.148,.869,Brass);
            m.Cyl(x,3.576,-.598,.572,.496,Teal,4,.053,45);
            Flag(m,x,3.777,-.598,.814);
            m.Box(0,2.311,.68,.986,.297,.151,Iron);
            for(int k=-2;k<=2;k++)m.Box(.161*k,2.33,.767,.095,.126,.032,k==2?Cold:Signal);
        }
        if(b.A)
        {
            m.Box(-2.009,.613,-.08,.792,1.222,1.218,Iron);
            m.Box(-2.041,1.240,-.08,.961,.115,1.362,Brass);
            for(int j=0;j<=1;j++)
            for(int k=-1;k<=1;k++)
                Crate(m,-1.86-.397*j,1.301,.399*k-.07,.365);
            Crate(m,-2.253,1.672,-.464,.356);
            Crate(m,-1.855,1.672,-.069,.356);
        }
    }

    static void AirDock(Plot b)
    {
        var m=b.M;
        m.Cyl(0,.442,0,1.327,.409,DarkTeal,8,1.119,22.5);
        m.Cyl(0,.672,0,1.202,.107,Gold,8,-1,22.5);
        if(b.L==0)
        {
            Yard(m,-.146,-.114,1.286,1.244,.839);
            m.Cyl(0,1.237,0,.463,1.028,Teal,8,.364);
            m.Cyl(0,1.627,0,.504,.254,b.Light,8);
            m.Cyl(0,1.818,0,.567,.167,Brass,8,.377);
            m.Cyl(0,1.508,0,.171,1.603,Iron,8,.063);
            m.Torus(0,2.16,0,.264,.044,Gold,2,12,5);
            Crate(m,.57,.754,.42,.349);
            Flag(m,0,2.236,0,.83);return;
        }
        double h=b.L==1?2.379:b.L==2?2.978:3.231;
        m.Cyl(0,(h+.598)/2,0,.318,h-.598,Ink,8,.227);
        for(int k=0;k<4;k++)
        {
            double a=45+90*k;
            Point3D Node(int j,double angle)=>Polar(.996-.144*j,.709+(h-.709)*j/3,angle);
            Bar(m,Node(0,a),Node(3,a),Brass,.094,8);
            for(int j=0;j<3;j++)
            {
                Bar(m,Node(j,a),Node(j+1,a+90),Gold,.045);
                Bar(m,Node(j+1,a),Node(j,a+90),Copper,.042);
                Bar(m,Node(j+1,a),Node(j+1,a+90),Iron,.054);
            }
            Bar(m,Node(1,a),Polar(1.089,h-.11,a),DarkTeal,.065);
        }
        m.Cyl(0,h-.119,0,.799,.268,Brass,8,1.193,22.5);
        m.Cyl(0,h+.043,0,1.27,.161,Iron,8,-1,22.5);
        m.Cyl(0,h+.156,0,1.29,.068,Gold,8,-1,22.5);
        Rail(m,1.178,h+.189,12);
        // 升降笼沿两根独立导轨往返，行程随主塔高度改变。
        m.Box(0,.826,-.872,1.004,.234,.314,DarkTeal);
        foreach(int i in new[]{-1,1})
        {
            Pin(m,.299*i,.714,.831,h-.717,Gold,.045);
            m.Box(.279*i,1.086,-.921,.295,.352,.214,Wood);
        }
        var cage=b.Part();
        cage.Box(0,1.06,.849,.492,.508,.409,Teal);
        cage.Box(0,1.106,.849,.503,.236,.431,b.Light);
        cage.Box(0,1.106,1.082,.051,.288,.042,Brass);
        cage.Box(0,.779,.849,.636,.095,.546,Iron);
        cage.Box(0,1.336,.849,.617,.086,.506,Gold);
        b.S.Move(cage,scene=>new TranslateTransform3D(0,(h-1.504)*(.5-.485*Math.Cos(scene.GearTime*.82)),0));
        foreach(int sign in new[]{-1,1})
        {
            m.Box(.23*sign,h+.265,.87,.349,.088,.327,Stone);
            Crate(m,.629*sign,.724,.277,.32);
        }
        if(b.L>=2)
        {
            Gallery(b,.737,h+.232,.552,8,Blue,b.Light);
            m.Cyl(0,h+.958,0,.866,.269,Teal,8,.307,22.5);
            for(int i=0;i<8;i++)
                Bar(m,Polar(.868,h+.833,22.5+i*45),Polar(.317,h+1.108,22.5+i*45),Gold,.025);
            m.Cyl(0,h+1.114,0,.299,.069,Gold,8);
        }
        else m.Cyl(0,h+.438,0,.332,.574,Brass,8,.126);
        double mast=h+(b.L>=2?1.127:.71);
        Pin(m,0,mast,0,.385,Brass,.061);
        m.Ball(0,mast+.369,0,.118,.141,.118,Signal,8);
        if(b.L>=3)
        {
            var turbine=b.Rotor(0,mast+.251,0,1,7.7);
            for(int k=0;k<3;k++)
            {
                double a=120*k;
                var p=Polar(.52,mast+.236,a);
                Bar(turbine,P(0,mast+.236,0),p,Gold,.032);
                Block(turbine,.474,mast+.299,a,.23,.17,.154,Red);
            }
            Pin(m,.817,h+.17,-.662,.506,Gold,.051);
            Flag(m,.817,h+.578,-.662,.823);
        }
        if(b.A)
        {
            const double x=-1.124;
            m.Cyl(x,.54,0,.375,.789,Iron,8,.254);
            Pin(m,x,.83,0,h-.531,Brass,.109);
            var a=P(x,h+.36,0);var c=P(-2.25,h+.918,0);var d=P(x,h+1.205,0);
            Bar(m,a,c,Brass,.083);Bar(m,d,c,Gold,.04);Bar(m,a,d,Iron,.066);
            Bar(m,d,P(-.759,h+.332,0),Copper,.064);
            m.Box(-.759,h+.327,0,.224,.35,.329,Ink);
            m.Torus(c.X,c.Y,0,.125,.053,Gilt,2,10,4);
            Bar(m,c,P(c.X,h-.249,0),Iron,.024);
            foreach(int side in new[]{-1,1})
                Bar(m,P(c.X,h-.244,0),P(c.X+.167*side,h-.474,0),Iron,.024);
            Crate(m,c.X,h-.853,0,.404);
        }
    }
}
