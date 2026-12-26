using System.Windows.Media.Media3D;
using static System.Math;

namespace Atelier;

internal static partial class Island
{
    // 地坪取局部高度，折算到港区后约高出城市铺面 2 厘米。
    const double Lawn=-.513;
    static void Court(CityScene s,MeshKit m)
    {
        // 岩岬南缘顺着外港航道回收，北沿退到已批地块的边线以内。
        (double x,double z)[] rim=[
            (-4.96,-1.36),(-4.15,-1.828),(-2.88,-1.819),(-1.73,-1.99),(.35,-1.99),
            (1.58,-1.852),(3.18,-1.887),(4.41,-1.62),(4.89,-.915),(4.66,.167),
            (4.71,1.023),(4.08,1.831),(3.09,2.016),(2.33,2.42),(1.571,2.58),
            (.36,2.847),(-.985,2.793),(-1.91,2.96),(-3.259,2.77),(-4.359,2.508),
            (-4.843,1.941),(-5.196,.831),(-4.917,-.112)
        ];
        Point3D Rock(int index,int ring)
        {
            var p=rim[index];
            double w=ring==0?1:ring==1?1.019:1.052+.031*Sin(index*17.3);
            double depth=ring==0?0:ring==1?.413+.09*Cos(index*11):1.422;
            return new(p.x*w,Lawn-depth,p.z*w);
        }
        for(int i=0;i<rim.Length;i++)
        {
            int j=(i+1)%rim.Length;
            m.Tri(Rock(i,0),new(0,Lawn,0),Rock(j,0),"#46725C");
            for(int k=0;k<2;k++)
            {
                var a=Rock(i,k);var b=Rock(j,k);var c=Rock(j,k+1);var d=Rock(i,k+1);
                m.Tri(a,b,c,k==0?"#4A6159":Dark);
                m.Tri(a,c,d,k==0?"#435D56":Iron);
            }
            if(i is 12 or 13 or 14)continue;
            m.Rod(Rock(i,0),Rock(j,0),.05,Stone,5);
        }
        m.Box(0,-.267,-.21,1.509,.539,3.27,Stone);
        m.Box(0,-.345,-.21,1.555,.12,3.281,Iron);
        // 整翼空置时保留庭院的分度盘，开工后由地基或承重廊替换。
        foreach(int side in Signs)
        {
            if(WingHeight(s.Estate,side)>0)continue;
            var court=Masonry(s,side<0?800:801);
            court.Origin=ManorPoint(side*2.097,0,0);
            court.Box(0,Lawn+.037,-.018,2.42,.072,2.252,Stone);
            court.Box(0,Lawn+.07,-.018,2.306,.06,2.116,Pave);
            for(int j=0;j<4;j++)
            {
                double x=j<2?-.982:.982,z=j%2==0?.894:-.894;
                court.Cyl(x,Lawn+.275,z,.069,.395,Bronze,6);
                court.Ball(x,Lawn+.495,z,.079,.08,.079,Gold,6);
            }
            court.Cyl(0,Lawn+.181,0,.716,.151,Ink,12);
            court.Gear(0,Lawn+.331,0,.622,.112,14,Bronze,1);
            court.Cyl(0,Lawn+.422,0,.122,.113,Gold,8);
        }
        // 入口庭院和步桥由一条连续的浅色石径连接。
        for(int j=0;j<10;j++)
            m.Box(-.342+.243*j,Lawn+.038,2.397,.232,.074,.398,j%2==0?Ivory:"#CBA77C");
        for(int j=0;j<11;j++)
            m.Box(-.597-j*.322,Lawn+.024,2.236,.304,.046,.311,j%3==0?Stone:"#BD9972");
        for(int j=0;j<9;j++)
            m.Box(-3.567,Lawn+.026,2.083-j*.396,.45,.051,.369,j%2==0?Stone:"#D6BE93");
        foreach(int side in Signs)
        {
            double x=side*3.117;
            m.Box(x,Lawn+.113,1.793,1.419,.213,.411,Walnut);
            m.Box(x,Lawn+.225,1.793,1.455,.055,.454,Bronze);
            for(int k=0;k<7;k++)
            {
                double u=x+(k-3)*.192;
                m.Ball(u,Lawn+.314,1.793,.153,.154,.133,Pine,6);
                m.Ball(u,Lawn+.433+(k%2)*.034,1.795,.086,.097,.083,k%2==0?Silk:Ivory,6);
            }
            double tx=side*4.188;
            m.Cyl(tx,Lawn+.466,-.566,.088,.966,Walnut,7);
            for(int i=0;i<4;i++)
                m.Cyl(tx,Lawn+.931+.345*i,-.566,.594-i*.092,.94,i%2==0?Pine:Green,8,0,i*27);
            m.Cyl(tx,Lawn+.097,1.157,.302,.235,Stone,8,.367);
            m.Ball(tx,Lawn+.42,1.157,.315,.438,.303,Pine,8);
        }
        for(int j=0;j<6;j++)
        {
            double x=-3.693+.551*j;
            m.Cyl(x,Lawn+.179,2.531,.028,.368,Dark,6);
            m.Ball(x,Lawn+.392,2.531,.057,.053,.057,Gold,6);
        }
        m.Box(-2.317,Lawn+.325,2.531,2.761,.046,.045,Gold);
        Footbridge(s);
    }

    static void Footbridge(CityScene s)
    {
        // 从北岸院门跨过货船通道，南端接入旧港的高架下通道。桥跨中间不落柱。
        var m=s.Batch(406);
        const double x=-4.55,west=x-.199,east=x+.199;
        static Point3D Top(double x,int i)
        {
            double t=(i-12)/12d;
            return new(x,.783-.741*t*t,-9.072+1.027*t);
        }
        for(int i=0;i<24;i++)
        {
            m.Quad(Top(west,i),Top(west,i+1),Top(east,i+1),Top(east,i),i%2==0?Ivory:Stone);
            foreach(double u in new[]{west,east})
            {
                var a=Top(u,i);var b=Top(u,i+1);
                var step=new Vector3D(0,.112,0);
                m.Quad(a,b,b-step,a-step,Dark);
                m.Rod(a-step,b-step,.023,Bronze,5);
                m.Rod(a+step*1.46,b+step*1.46,.014,Gold,5);
                if(i%3==0)m.Rod(a,a+step*1.63,.016,Iron,5);
            }
        }
        foreach(double u in new[]{west,east})
        {
            foreach(int t in new[]{0,24})
            {
                var p=Top(u,t);
                m.Cyl(u,-.318,p.Z,.077,.778,Ink,7);
                m.Cyl(u,.168,p.Z,.028,.261,Bronze,6);
                m.Cyl(u,.33,p.Z,.051,.115,s.Lamp,6);
                m.Cyl(u,.414,p.Z,.078,.062,Dark,6,.016);
            }
            foreach(double z in new[]{-7.69,-7.051})m.Cyl(u,-.399,z,.056,.811,Iron,6);
        }
        // 以木梁铺到岸上。高架南北的旅客可从同一处下桥。
        for(int j=0;j<11;j++)
            m.Box(x,.006,-7.998+j*.109,.431,.069,.106,j%2==0?"#BC8C59":"#986743");
    }

    static void Entry(CityScene s,MeshKit m)
    {
        m.Box(0,.659,1.382,1.179,1.362,.25,Dark);
        m.Box(0,.554,1.517,.863,1.109,.046,Walnut);
        m.Rod(new(0,.813,1.532),new(0,.813,1.573),.432,Walnut,18);
        for(int j=0;j<12;j++)
        {
            Point3D Arch(int k,double r)=>new(r*Cos(k*PI/12),.805+r*Sin(k*PI/12),1.581);
            m.Rod(Arch(j,.469),Arch(j+1,.469),.059,j%2==0?Gold:Ivory,5);
            m.Tri(Arch(j,.328),Arch(j+1,.328),new(0,.805,1.581),s.Lamp);
            if(j%3==0)m.Rod(new(0,.805,1.592),Arch(j,.351),.022,Dark,5);
        }
        m.Box(0,.803,1.588,.846,.043,.053,Gold);
        m.Box(0,.414,1.564,.038,.818,.061,Bronze);
        m.Box(0,-.061,1.538,1.156,.126,.297,Plaster);
        for(int j=0;j<5;j++)
        {
            double h=.455-.086*j;
            m.Box(0,Lawn+h*.5,1.715+.119*j,1.101+.056*j,h,.135,j%2==0?Ivory:"#CBAB7F");
            m.Box(0,Lawn+h-.017,1.781+.119*j,1.112+.056*j,.031,.024,Bronze);
        }
        foreach(int sign in Signs)
        {
            m.Box(sign*.458,.413,1.576,.099,.879,.105,Gold);
            m.Box(sign*.206,.401,1.562,.315,.658,.043,Brick);
            m.Box(sign*.206,.402,1.589,.236,.568,.026,Walnut);
            m.Ball(sign*.081,.437,1.628,.043,.046,.037,Gold,6);
            double x=sign*.633;
            m.Rod(new(x,.971,1.211),new(x,.971,1.593),.036,Bronze,6);
            m.Cyl(x,.788,1.551,.086,.251,s.Lamp,6);
            m.Cyl(x,.65,1.551,.111,.063,Dark,6,.123);
            m.Cyl(x,.937,1.551,.141,.112,Dark,6,.048);
            m.Cyl(x,.62,1.551,.045,.085,Gold,6,0);
            m.Cyl(x,-.234,2.186,.042,.548,Dark,6);
            m.Ball(x,.066,2.186,.069,.077,.069,Gold,6);
            m.Rod(new(x,.391,1.593),new(x,.033,2.186),.033,Gold,5);
        }
        // 西翼砖烟道从屋脊后侧伸出，最低一层也能看见黄铜防雨帽。
        int west=WingHeight(s.Estate,-1);
        if(west==0)return;
        double roof=Storey*west;
        m.Box(-2.701,roof+.477,-1.111,.327,1.011,.384,Brick);
        for(int i=0;i<5;i++)
            m.Box(-2.701,roof+.186+i*.179,-1.111,.339,.022,.396,Stone);
        m.Box(-2.701,roof+.954,-1.111,.418,.119,.478,Walnut);
        m.Cyl(-2.701,roof+1.082,-1.111,.163,.174,Bronze,8,.192);
        m.Cyl(-2.701,roof+1.179,-1.111,.122,.028,Ink,8);
    }
}
