using System.Windows.Media.Media3D;
using static System.Math;

namespace Atelier;

// 施工格只决定哪里是河流或山地。所有地表共享同一组边界点，消除水岸、山坡和可建用地之间的接缝。
internal sealed partial class Valley
{
    const double D=MetroMap.Span;
    const int Margin=5;
    const int Left=MetroMap.X+Margin,Back=MetroMap.Z+Margin;
    const double Sea=-.70;
    static readonly string[] Floor=["#253D47","#253D47","#324953","#314852","#344952","#293E4A"];
    static readonly string[] Crag=["#293743","#344755","#4B575B","#44585F","#506672"];
    static readonly string[] Peak=["#536975","#64808A","#789098","#92AAB0"];
    readonly record struct Node(bool River,bool Mountain,bool Paved,double Y);
    readonly record struct Edge(Point3D Top,Vector3D Normal);

    static double Noise(int x,int z,int seed=0)
    {
        var n=unchecked((uint)(x*90773+z*13313+seed*131927));
        n=unchecked((n^(n>>16))*0x7FEB352Du);
        n=unchecked((n^(n>>15))*0x846CA68Bu);
        return ((n^(n>>16))&0xffffff)/16777216d;
    }

    public static void Build(CityScene s)
    {
        var floor=s.Batch();
        Lake(s,floor);
        // 地板下沉到检修板的承重层，远摄时避免地形三角面与金属板竞争深度。
        floor.Origin=new(0,-.106,0);
        var points=new Node[2*Left+3,2*Back+3];
        Node Get(int i,int j)=>points[i+Left+1,j+Back+1];
        for(int x=-Left-1;x<=Left+1;x++)
        for(int z=-Back-1;z<=Back+1;z++)
        {
            var c=s.Map.At(Clamp(x,-MetroMap.X,MetroMap.X),Clamp(z,-MetroMap.Z,MetroMap.Z))!;
            bool water=c.Water || c.Kind<0;
            int beyond=Max(Abs(x)-MetroMap.X,Abs(z)-MetroMap.Z);
            bool mountain=!water && (c.Mountain || beyond>0);
            double y=0;
            if(mountain)
            {
                double edge=Max(Abs(z)-MetroMap.Z+4,Abs(x)-MetroMap.X+3);
                y=(2+Max(edge,0)*1.51)*(1+.18*Sin(x*.91+z*.32)+.18*Cos(z*1.41-x*.39))*(.68+.36*Noise(x,z));
                if(beyond>2)y+=3.7*Noise(x,z,4);
                if(beyond>Margin-1)y*=.44;
            }
            points[x+Left+1,z+Back+1]=new(water,mountain,c.Kind>0,y);
        }
        var plates=s.Batch();
        for(int x=-Left;x<=Left;x++)
        for(int z=-Back;z<=Back;z++)
        {
            var self=Get(x,z);if(self.River)continue;
            var centre=new Point3D(x*D,self.Y,z*D);
            double jitter=self.Mountain?1.05:.55;
            centre.X+=(Noise(x,z,9)-.5)*jitter*2;
            centre.Z+=(Noise(x,z,7)-.5)*jitter*2;
            var edge=new Edge[8];
            for(int k=0;k<4;k++)
            {
                var (dx,dz)=MetroMap.Directions[k];
                var (nx,nz)=MetroMap.Directions[(k+1)%4];
                var p=Get(x+dx,z+dz);
                var q=Get(x+nx,z+nz);
                var r=Get(x+dx+nx,z+dz+nz);
                var dir=new Vector3D(dx,0,dz);
                double move=p.River?(self.Paved?.038:-.16+.53*(Noise(x,z,k)-.5)):0;
                var mid=new Point3D(x*D+dx*(D*.5+move),Min(self.Y,p.Y)*.78+.22*(self.Y+p.Y)/2*(self.Mountain&&p.Mountain?1:0),
                    z*D+dz*(D*.5+move));
                edge[2*k]=new(mid,dir);
                int shore=(p.River?1:0)+(q.River?1:0)+(r.River?1:0);
                double y=Min(Min(self.Y,p.Y),Min(q.Y,r.Y));
                if(y>0)y=.62*y+.095*(self.Y+p.Y+q.Y+r.Y);
                int ix=2*x+dx+nx,iz=2*z+dz+nz;
                var corner=new Point3D(ix*D*.5,y,iz*D*.5);
                var drift=new Vector3D();
                if(shore>0)
                {
                    bool occupied=self.Paved||p.Paved||q.Paved||r.Paved;
                    var n=new Vector3D(nx,0,nz);
                    if(p.River && q.River)drift=dir+n;
                    else if(p.River)drift=dir;
                    else if(q.River)drift=n;
                    else drift=dir+n;
                    drift.Normalize();
                    // 三块陆地围住一块水时取一致的凹角法线，防止各自向水伸出而开裂。
                    if(shore==1)
                    {
                        if(p.River)drift=dir-n;
                        if(q.River)drift=n-dir;
                        drift.Normalize();
                    }
                    double offset=shore==1?.47:p.River && q.River?(self.Paved?-.088:-.693):
                        occupied?.018:-.17+.49*(Noise(ix,iz,5)-.5);
                    corner+=drift*offset;
                }
                else if(y>.01)
                {
                    corner.X+=(Noise(ix,iz,0)-.5)*1.43;
                    corner.Z+=(Noise(ix,iz,1)-.5)*1.43;
                }
                edge[2*k+1]=new(corner,drift);
            }
            for(int j=0;j<8;j++)
            {
                // 湾边向环港弧线收拢，已施工岸线则按原地块保留，不侵占建筑和桥头。
                if(edge[j].Normal.LengthSquared<.001)continue;
                var p=edge[j].Top;
                double radius=Sqrt(Pow(p.X/17.55,2)+Pow(p.Z/13.04,2));
                int cx=(int)Round(p.X/D),cz=(int)Round(p.Z/D);
                if(Abs(cx)>=Left-1||Abs(cz)>=Back-1)continue;
                bool fixedBank=false;
                for(int u=cx-1;u<=cx+1;u++)for(int v=cz-1;v<=cz+1;v++)
                    if(Get(u,v).Paved)fixedBank=true;
                if(fixedBank)continue;
                if(radius>=.69 && radius<=1.28)
                {
                    double factor=1+Clamp((1/radius-1)*.62,-.046,.052);
                    edge[j]=new(new Point3D(p.X*factor,p.Y,p.Z*factor),edge[j].Normal);
                    continue;
                }
                // 用临近水格的平滑密度线修正弯道，桥头仍严格服从道路网格。
                double density=0,gx=0,gz=0;
                for(int u=cx-2;u<=cx+2;u++)for(int v=cz-2;v<=cz+2;v++)
                {
                    double dx=u-p.X/D,dz=v-p.Z/D;
                    double influence=Exp(-1.45*(dx*dx+dz*dz))*(Get(u,v).River?-1:1);
                    density+=influence;gx+=influence*dx;gz+=influence*dz;
                }
                double scale=-density*D*.328/Max(.95,gx*gx+gz*gz);
                p.X+=Clamp(gx*scale,-.66,.66);
                p.Z+=Clamp(gz*scale,-.66,.66);
                edge[j]=new(p,edge[j].Normal);
            }
            for(int j=0;j<8;j++)
            {
                var a=edge[j];var b=edge[(j+1)%8];
                floor.Tri(centre,a.Top,b.Top,Tint(centre,a.Top,b.Top));
                var (dx,dz)=MetroMap.Directions[((j+1)/2)%4];
                if(Get(x+dx,z+dz).River)Bank(floor,a,b,Noise(x,z,j),s);
            }
            if(!self.Mountain && s.Map.At(x,z) is {} plot)Plate(s,plates,plot);
        }
        floor.Origin=new();
        Horizon(floor);EngineRoom(s);
    }

    static string Tint(Point3D a,Point3D b,Point3D c)
    {
        double h=(a.Y+b.Y+c.Y)/3;
        var normal=Vector3D.CrossProduct(b-a,c-a);
        if(h>.01)
        {
            normal.Normalize();
            var light=Clamp(.43-.26*normal.X+.32*normal.Z,.011,.999);
            if(h>8.38 || h>7.7 && a.Y>8.81)return Peak[(int)(light*4)];
            if(h>2.92 || normal.Y<.69)return Crag[(int)(light*5)];
            return light>.62?"#41535B":light>.37?"#344954":"#2F414D";
        }
        double x=(a.X+b.X+c.X)/3,z=(a.Z+b.Z+c.Z)/3;
        double hue=.51+.14*Sin(.152*x+.134*z)+.125*Sin(.179*z-.218*x)+.117*Cos(.39*z+.305*x)
            +.047*Cos(.52*z-.681*x);
        return Floor[Clamp((int)(hue*Floor.Length),0,Floor.Length-1)];
    }

    static void Bank(MeshKit m,Edge p,Edge q,double tone,CityScene s)
    {
        var a=p.Top;var b=q.Top;
        var c=a+.18*p.Normal;var d=b+.18*q.Normal;
        c.Y=d.Y=-.11;
        var e=a+.385*p.Normal;var f=b+.385*q.Normal;
        e.Y=f.Y=-.64;
        var g=a+.78*p.Normal;var h=b+.78*q.Normal;
        g.Y=h.Y=-.721;
        m.Quad(a,c,d,b,tone>.48?"#BA7640":"#9C754C");
        m.Quad(c,e,f,d,tone>.34?"#263844":"#35464F");
        m.Quad(e,g,h,f,"#49B2A1");
        // 岸壁随距离分配检修舱和水位灯，沿冷却渠外缘镶嵌导光条。
        bool lit=s.Night && s.CityBuilt;
        var l=a+.67*(c-a);var r=b+.67*(d-b);
        l.Y=r.Y=-.054;
        m.Quad(a,l,r,b,lit?"!#966034":"#D8A563");
        if(tone>.41)
        {
            Point3D Wall(double across,double down)
            {
                var point=c+(d-c)*across;
                return point+((e+(f-e)*across)-point)*down+(.02+.015*down)*(p.Normal+q.Normal);
            }
            m.Quad(Wall(.11,.19),Wall(.11,.86),Wall(.88,.86),Wall(.88,.19),"#142B38");
            m.Quad(Wall(.32,.26),Wall(.32,.432),Wall(.70,.432),Wall(.70,.26),lit?"!#FFA646":"#997248");
        }
        if(tone>.37)
        {
            var i=e+(f-e)*.15;var j=f+(e-f)*.14;
            i.Y=j.Y=-.632;
            var k=g+(h-g)*.48;k.Y=-.679;
            m.Tri(i,k,j,"#97D8BB");
        }
    }

    static void Lake(CityScene s,MeshKit m)
    {
        // 用连续共面的水网表现深浅变化。避免一整张超大平面与细小波纹的深度精度差。
        Point3D Ripple(int x,int z)=>new(x*6+2.55*Noise(x,z,9),Sea,z*6+2.55*Noise(x,z,22));
        string[] shades=["#126672","#167478","#1C7B7E","#258B8B"];
        for(int i=-18;i<18;i++)for(int j=-16;j<16;j++)
        {
            string color=shades[Clamp((int)(2+.92*Sin(i*.8+j*.3)+.73*Cos(j*1.63-i*.9)),0,3)];
            m.Quad(Ripple(i,j),Ripple(i,j+1),Ripple(i+1,j+1),Ripple(i+1,j),color);
        }
        var spray=s.Batch();
        foreach(var c in s.Map.Cells)
        {
            if(!c.Water || c.Kind>0)continue;
            var r=new Random(6735*c.X+5498*c.Z+713);
            bool bay=MetroMap.Radius(c.X,c.Z)<1.01;
            int count=bay?7:4;
            for(int j=0;j<count;j++)
            {
                var x=c.CX+(r.NextDouble()-.5)*D;
                var z=c.CZ+(r.NextDouble()-.5)*D;
                double v=.031+r.NextDouble()*.047,u=.12+r.NextDouble()*.32;
                double y=Sea+.052;
                spray.Quad(new(x-u,y,z),new(x,y,z+v),new(x+u,y,z),new(x,y,z-v),
                    j==2?"#90D8AE":j%2==0?"#409D97":"#185E6E");
            }
        }
        s.Move(spray,t=>new TranslateTransform3D(.146*Sin(t.Time*.86),.003*Cos(t.Time*.57),.046*Sin(t.Time)));
    }

    static void Horizon(MeshKit m)
    {
        // 远景向主地形下方延伸，山口与山脊交错。俯看时仍然是完整地貌，没有剪影切片。
        const int count=122;
        double[] distance=[-8,1,10,21,34,52,73,106];
        double[] height=[-1.34,3.5,12,5.1,17,8,18,-.93];
        var ridge=new Point3D[distance.Length,count+1];
        for(int j=0;j<distance.Length;j++)
        for(int i=0;i<=count;i++)
        {
            double a=Tau*(i%count)/count;
            double radius=1/Max(Abs(Cos(a))/91,Abs(Sin(a))/77);
            radius+=distance[j]+(Noise(i%count,j,66)-.5)*(j<4?6:9);
            double y=height[j];
            if(j>0 && j<distance.Length-1)
                y*=.57+.225*Sin(7*a-j*.31)+.214*Cos(9*a+j*.61)+.693*Noise(i%count,j,31);
            ridge[j,i]=new(radius*Cos(a),y,radius*Sin(a));
            if(j==0 || i==0)continue;
            var p=ridge[j-1,i-1];var q=ridge[j-1,i];
            var r=ridge[j,i-1];var s=ridge[j,i];
            void Slope(Point3D u,Point3D v,Point3D w)
            {
                var hue=Noise((int)(u.X+v.Z),(int)w.Z,8);
                string color=j<4?Crag[(int)(hue*5)]:j<6?(hue<.53?"#455C68":"#526E78"):
                    hue<.48?"#6F8290":"#637580";
                if((u.Y+v.Y+w.Y)/3>9.57)color=Peak[(int)(hue*4)];
                m.Tri(u,v,w,color);
            }
            Slope(p,q,r);Slope(r,q,s);
        }
    }
}
