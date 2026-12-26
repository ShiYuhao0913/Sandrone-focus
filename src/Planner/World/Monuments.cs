using System.Windows.Media.Media3D;

namespace Atelier;

// 地标共用地块局部坐标，装配的每组运动件都以世界坐标为转轴。
// 附件始终有自己的安装位置，主体升到下一级时不拆掉已安装的机器。
internal static partial class Monuments
{
    const string Iron="#263957",Ink="#182B43",Slate="#395779",Blue="#27628A",
        Brass="#CF8540",Gold="#F6BD61",Gilt="#FFD687",Copper="#B75A39",
        Brick="#964233",Clay="#D77A49",Wood="#996044",Ivory="#F9E4B8",Stone="#DEB785",
        Cyan="#5FBEB9",Teal="#257F86",DarkTeal="#215D6A",Glass="#6FB7C9",
        Red="#BB3F34",Signal="!#FFBE53",Cold="!#82F0EF";
    const double Rad=Math.PI/180;
    static Point3D P(double x,double y,double z)=>new(x,y,z);
    static Point3D Polar(double r,double y,double a)=>P(r*Math.Sin(a*Rad),y,r*Math.Cos(a*Rad));

    private sealed class Plot
    {
        public readonly CityScene S;
        public readonly int Id,L;
        public readonly MeshKit M;
        public bool A=>(S.Parts[Id]&1)!=0;
        public bool B=>(S.Parts[Id]&2)!=0;
        public string Light=>S.Lamp;
        public Point3D World(double x,double y,double z)=>CityMap.Plots[Id]+new Vector3D(x,y,z);
        public Plot(CityScene s,int i)
        {
            S=s;Id=i;L=s.Levels[i];M=Part();
        }
        public MeshKit Part()
        {
            var batch=S.Batch(Id);
            batch.Origin=CityMap.Plots[Id];
            return batch;
        }
        public MeshKit Rotor(double x,double y,double z,int axis,double rpm,double phase=0)
        {
            var batch=Part();
            S.Spin(batch,World(x,y,z),axis,rpm*6,phase);
            return batch;
        }
    }

    public static void Build(CityScene scene)
    {
        for(int i=0;i<6;i++)
        {
            if(scene.Levels[i]==0 && scene.Levels.Sum()<3)continue;
            var b=new Plot(scene,i);
            var m=b.M;
            if(i!=3)
            {
                double r=i switch{0=>1.97,1=>1.5,2=>1.88,4=>1.73,_=>1.69};
                m.Cyl(0,.08,0,r,.17,Iron,12,r-.05,15);
                m.Cyl(0,.175,0,r-.055,.05,Brass,12,-1,15);
                m.Cyl(0,.223,0,r-.1,.054,b.L==0?Slate:Stone,12,-1,15);
                m.Cyl(0,.254,0,r-.20,.017,b.L==0?Blue:Slate,12,-1,15);
                for(int k=0;k<12;k++)
                    Block(m,r-.14,.25,k*30,.13,.03,.085,b.L==0?Gilt:Gold);
            }
            switch(i)
            {
                case 0:Factory(b);break;
                case 1:ClockTower(b);break;
                case 2:Conservatory(b);break;
                case 3:RailStation(b);break;
                case 4:Observatory(b);break;
                case 5:AirDock(b);break;
            }
        }
    }
    static void Block(MeshKit m,double r,double y,double a,double w,double h,double d,string paint)
    {
        var p=Polar(r,y,a);
        m.Box(p.X,p.Y,p.Z,w,h,d,paint,a);
    }
    static void Bar(MeshKit m,Point3D p,Point3D q,string color=Gold,double radius=.035,int sides=6)
        =>m.Rod(p,q,radius,color,sides);
    static void Pin(MeshKit m,double x,double y,double z,double h,string c=Gold,double r=.05)
        =>m.Cyl(x,y+h*.5,z,r,h,c,8);
    static void Flag(MeshKit m,double x,double y,double z,double size=1)
    {
        Pin(m,x,y,z,.70*size,Gold,.023*size);
        m.Ball(x,y+.70*size,z,.05*size,.05*size,.05*size,Gilt,6);
        var a=P(x,y+.64*size,z);var b=P(x,y+.35*size,z);
        var c=P(x+.58*size,y+.53*size,z+.09*size);
        var d=P(x+.40*size,y+.48*size,z+.062*size);
        m.Tri(a,b,c,Red);m.Tri(a,c,b,Red);
        var t=P(x+.17*size,y+.62*size,z+.031*size);
        var u=P(x+.17*size,y+.402*size,z+.031*size);
        Bar(m,t,u,Ivory,.012*size,4);
        Bar(m,d,c,Gilt,.012*size,4);
    }
    static void Crate(MeshKit m,double x,double y,double z,double w=.40)
    {
        m.Box(x,y+w*.47,z,w,.94*w,w,Wood);
        foreach(int i in new[]{-1,1})m.Box(x+i*.33*w,y+w*.47,z,.11*w,.99*w,1.03*w,Gold);
        m.Box(x,y+w*.47,z,1.03*w,.13*w,1.045*w,Iron);
    }
    // 在空地保留可识别的先导装置和交叉支撑，未开工的地块也可以从背面检视。
    static void Yard(MeshKit m,double x,double z,double w,double h,double d)
    {
        for(int i=0;i<4;i++)
        {
            int sx=i<2?1:-1,sz=i%2==0?1:-1;
            double px=x+sx*w*.5,pz=z+sz*d*.5;
            Pin(m,px,.23,pz,h+.14,Wood,.052);
            Pin(m,px,h+.27,pz,.12,Gold,.064);
            var foot=P(px,.32,pz);var head=P(px,h+.2,pz);
            if(sx>0)
            {
                Bar(m,foot,P(x-.5*w,h+.2,pz),Gold,.027);
                Bar(m,head,P(x-.5*w,.32,pz),Brass,.027);
                m.Box(x,h+.22,pz,w+.2,.09,.13,Wood);
            }
            if(sz>0)
            {
                Bar(m,foot,P(px,h+.2,z-.5*d),Gold,.031);
                m.Box(px,h+.22,z,.14,.08,d+.2,Wood);
            }
        }
        Flag(m,x+w*.5,h+.34,z+d*.5,.83);
    }
    // 一层圆形柱廊。窄竖梃和发光窗只贴在外表面，不用透明材质，避免旋转时排序闪烁。
    static void Gallery(Plot b,double r,double y,double h,int n,string wall,string pane)
    {
        var m=b.M;
        m.Cyl(0,y+h*.5,0,r,h,wall,n,-1,180d/n);
        double outer=r*Math.Cos(Math.PI/n);
        double width=2*r*Math.Sin(Math.PI/n);
        for(int j=0;j<n;j++)
        {
            double a=j*360d/n;
            Block(m,outer,y+.5*h,a,width*.71,h*.76,.065,Ink);
            Block(m,outer+.032,y+.50*h,a,width*.51,h*.59,.034,pane);
            Block(m,outer+.053,y+.54*h,a,width*.55,.036,.031,Gold);
            Block(m,r,y+.50*h,a+180d/n,.072,h,.082,Brass);
        }
        foreach(double v in new[]{y,y+h})
        {
            m.Cyl(0,v,0,r+.075,.105,Iron,n,-1,180d/n);
            m.Cyl(0,v+.042,0,r+.086,.036,Gold,n,-1,180d/n);
        }
    }
    static void Rail(MeshKit m,double r,double y,int sides,int gap=0)
    {
        for(int j=gap;j<sides-gap;j++)
        {
            double a=360d*j/sides;
            var p=Polar(r,y+.25,a);
            Pin(m,p.X,y,p.Z,.28,Iron,.025);
            Bar(m,p,Polar(r,y+.25,a+360d/sides),Gold,.025);
        }
    }
    // 多边形穹顶按母线分段，瓦片共边。弧面肋条保留金属轮廓。
    static void Dome(MeshKit m,double r,double y,double h,int sides,int rows,string[] colors,int ribStep=2)
    {
        Point3D At(int j,int k)
        {
            double theta=(Math.PI*.5)*j/rows;
            return Polar(r*Math.Cos(theta),y+h*Math.Sin(theta),k*360d/sides);
        }
        for(int j=0;j<rows;j++)
        for(int k=0;k<sides;k++)
        {
            var a=At(j,k);var b=At(j,k+1);var c=At(j+1,k+1);var d=At(j+1,k);
            string color=colors[(k+j/2)%colors.Length];
            if(j==rows-1)m.Tri(a,b,c,color);else m.Quad(a,b,c,d,color);
            if(k%ribStep==0)Bar(m,a,d,Gold,.030,5);
            if(j==0 || j==rows/2)Bar(m,a,b,j==0?Gold:Brass,.028,5);
        }
    }
}
