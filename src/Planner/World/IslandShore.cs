using System.Windows.Media.Media3D;
using static System.Math;

namespace Atelier;

internal static partial class Island
{
    // 从东桥起顺时针。港岬与侵蚀湾逐段定形，四个桥位、四座码头和两处灯塔留平地。
    // 内圈承载高架轨道，岩尖收在外航道内侧，给船舷和拖尾保留转弯余量。
    static readonly double[] Headlands=[
        .54,.54,.69,.96,.85,.94,.71,.36,.23,.06,.10,.29,.24,.61,.94,.80,.60,.51,.46,.40,.22,.12,.33,.45,
        .49,.46,.35,.18,.31,.65,.88,.75,.52,.45,.46,.41,.38,.17,.57,.79,.93,.96,.70,.46,.65,.81,.64,.57,
        .54,.54,.45,.22,.29,.41,.73,.80,.62,.87,.69,.47,.12,.05,.27,.31,.53,.59,.47,.63,.94,.83,.48,.47,
        .48,.44,.25,.12,.45,.62,.75,.63,.49,.48,.45,.49,.71,.91,.69,.56,.14,.23,.19,.49,.71,.76,.69,.60
    ];
    static bool Dock(int n)=>n%24 is 0 or 1 or 23 || n%48 is >=16 and <=19 or >=32 and <=36 or >=44 and <=46;

    static double Inlet(int i)=>i switch
    {
        7 or 13 or 50 or 54 or 56 or 63 or 84 or 91=>.31,
        8 or 12 or 51 or 53 or 57 or 61 or 85 or 87 or 90=>.78,
        9 or 10 or 11 or 52 or 58 or 59 or 60 or 62 or 86 or 88 or 89=>.968,
        _=>0
    };

    static void Shoreline(CityScene s,MeshKit m,int stage)
    {
        var stone=new[]{"#3F555D","#5C6F6C","#46525E","#627877","#4C605F"};
        var moss=new[]{"#407571","#59917D","#3C6969","#39726A"};
        Point3D Place(int i,double h,double y)=>Polar(10.77+2.20*h-1.43*Inlet(i),6.95+1.64*h-.93*Inlet(i),y,Tau*i/Sectors);
        var line=new Point3D[Sectors,5];
        for(int i=0;i<Sectors;i++)
        {
            bool dock=Dock(i);
            double w=Headlands[i]*(1-.86*Inlet(i));
            double y=dock?0:Clamp(w*(.97+.26*Sin(i*17.1))-.24,-.19,.738);
            line[i,0]=Place(i,0,0);
            line[i,1]=Place(i,w*.24,dock?0:Max(.015,y*.39));
            line[i,2]=Place(i,w*(dock?1:.78),y);
            line[i,3]=Place(i,w,-.23-.085*Sin(i*6.7));
            line[i,4]=Place(i,Min(1.03,w+(dock?0:.13)),-.795);
        }
        for(int i=0;i<Sectors;i++)
        {
            int j=(i+1)%Sectors;
            bool dock=Dock(i)&&Dock(j);
            m.Quad(Polar(9.34,6.02,0,Tau*i/Sectors),Polar(9.34,6.02,0,Tau*j/Sectors),
                line[j,0],line[i,0],Iron);
            for(int k=0;k<4;k++)
            {
                var a=line[i,k];var b=line[j,k];var c=line[j,k+1];var d=line[i,k+1];
                if(dock)
                {
                    m.Quad(a,b,c,d,k==0?Iron:k==1?Pave:k==2?Stone:Dark);
                    continue;
                }
                bool earth=k<=1 && d.Y>.075;
                var rock=earth?moss:stone;
                m.Tri(a,b,c,rock[(7*i+k)%rock.Length]);
                m.Tri(a,c,d,rock[(3*i+2*k+1)%rock.Length]);
            }
            if(dock && i%24 is not (0 or 23) && !(s.Estate.Occupied>0 && i is 65 or 66))
            {
                // 只在石砌驳岸安装分度齿与系缆桩，每段按岸线切向定向。
                var a=line[i,2];var b=line[j,2];var p=a+(b-a)*.5;
                double yaw=Atan2(a.Z-b.Z,b.X-a.X)*180/PI;
                m.Box(p.X,-.32,p.Z,(b-a).Length,.72,.14,Iron,yaw);
                m.Box(p.X,.05,p.Z,(b-a).Length+.04,.089,.151,stage>0?Gold:Stone,yaw);
                for(int k=0;k<3;k++)
                {
                    var t=a+(b-a)*((k+.5)/3);
                    m.Box(t.X,-.267,t.Z,(b-a).Length*.18,.39,.213,Bronze,yaw);
                    m.Box(t.X,-.267,t.Z,(b-a).Length*.11,.27,.23,stage>2?s.Lamp:Iron,yaw);
                }
                m.Cyl(a.X,.083,a.Z,.084,.211,Dark,7);
                m.Cyl(a.X,.198,a.Z,.098,.046,Gold,7);
            }
            if(Dock(i)||Headlands[i]<.59||Inlet(i)>0||i is 6 or 14 or 15)continue;
            var crown=line[i,2];
            var foot=line[i,3];
            double r=.19+.10*Cos(i*3.27);
            m.Cyl(foot.X,-.396,foot.Z,r+.085,.76+.16*Sin(i*4),stone[i%stone.Length],5,r,i*23);
            if(i%24 is 2 or 22)continue;
            double scale=.84+.37*Sin(i*1.86);
            if(i%3!=0)Fir(crown,scale);
            if(Headlands[i]>.74)
            {
                var inner=crown+(line[i,1]-crown)*.56;
                Fir(inner,.56+.15*Cos(i*2.1));
            }
            void Fir(Point3D p,double size)
            {
                m.Cyl(p.X,p.Y+.098*size,p.Z,.044,.564*size,Bronze,5);
                for(int k=0;k<3;k++)
                    m.Cyl(p.X,p.Y+size*(.51+.271*k),p.Z,size*(.381-.065*k),size*.691,
                        k==2?"#60A389":k==1?Green:Pine,7,0,k*19+i);
            }
        }
        // 吊灯和装卸平台随工坊开工陆续安装。
        if(stage>=3)foreach(int i in new[]{16,32,64,80})
        {
            var p=line[i,1];
            Lamp(s,m,p.X,p.Z);
        }
        Skerries(s,stage);
        if(stage<5)return;
        foreach(int sign in Signs)
        {
            if(sign>0||s.Estate.Occupied==0)
            {
                Pier(m,sign*4.82,sign*6.84,sign);
                if(stage>=6)QuayCrane(s,m,sign);
            }
            if(stage>=7)Pier(m,-sign*6.84,sign*6.07,sign);
            if(stage>=8)Beacon(s,m,sign*11.04,-sign*1.62,sign);
        }
    }

    static void QuayCrane(CityScene s,MeshKit m,int side)
    {
        // 吊钩正对木栈桥的空位，吊臂和配重均留在航道以内。
        Point3D P(double x,double y,double z)=>new(x*side,y,z*side);
        var root=P(5.772,0,6.534);
        var boom=P(4.471,1.55,7.54);
        var head=P(5.728,1.931,6.572);
        var lower=P(5.728,.753,6.572);
        var counter=P(6.113,1.046,6.265);
        m.Cyl(root.X,.144,root.Z,.281,.317,Dark,10,.243);
        m.Cyl(root.X,.292,root.Z,.27,.077,Gold,10);
        m.Cyl(root.X,.592,root.Z,.149,.562,Iron,8);
        m.Rod(lower,head,.091,Bronze,6,.051);
        m.Rod(counter,head,.023,Ink,5);
        m.Rod(counter,lower,.071,Bronze,6);
        m.Box(counter.X,counter.Y,counter.Z,.316,.322,.322,Brick);
        m.Box(counter.X,counter.Y,counter.Z,.325,.085,.329,Gold);
        m.Rod(boom,head,.023,Ink,5);
        m.Rod(boom,lower,.064,Gold,6);
        m.Rod(boom,lower+new Vector3D(0,.32,0),.048,Bronze,5);
        m.Ball(head.X,head.Y,head.Z,.083,.083,.083,s.Lamp,6);
        m.Ball(boom.X,boom.Y,boom.Z,.081,.081,.081,Iron,6);
        m.Rod(boom,P(4.471,.877,7.54),.021,Ink,5);
        m.Torus(boom.X,.807,boom.Z,.087,.024,Gold,2,10,4);
    }
}
