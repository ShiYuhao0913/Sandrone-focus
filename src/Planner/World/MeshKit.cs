using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Atelier;

// 统一用右手坐标系和米制比例。把同一刚体内相同材质的三角面合并，动画只更新变换。
internal sealed class MeshKit
{
    private readonly Dictionary<string,MeshGeometry3D> meshes=[];
    public Model3DGroup Root {get;}=new();
    public int Site {get;}
    public Point3D Origin {get;set;}
    public double Scale {get;set;}=1;
    private double yaw,cos=1,sin;
    public double Yaw
    {
        get=>yaw;
        set{yaw=value;cos=Math.Cos(yaw*Math.PI/180);sin=Math.Sin(yaw*Math.PI/180);}
    }
    public MeshKit(int site)=>Site=site;
    private MeshGeometry3D Geometry(string color)
    {
        if(!meshes.TryGetValue(color,out var mesh))meshes.Add(color,mesh=new());
        return mesh;
    }
    public int Seal(CityScene scene,bool pick=true)
    {
        int count=0;
        foreach(var (color,mesh) in meshes)
        {
            if(mesh.Positions.Count<3)continue;
            mesh.Freeze();
            var material=scene.Paint(color);
            var model=new GeometryModel3D(mesh,material){BackMaterial=material};
            model.Freeze();
            Root.Children.Add(model);
            if(pick)scene.Picks.Add(model,Site);
            count+=mesh.TriangleIndices.Count/3;
        }
        meshes.Clear();
        return count;
    }
    private Point3D At(Point3D p)=>Origin+Rotate((Vector3D)p)*Scale;
    private Vector3D Rotate(Vector3D p)=>new(p.X*cos+p.Z*sin,p.Y,p.Z*cos-p.X*sin);
    private static Vector3D Unit(Vector3D v){v.Normalize();return v;}
    public static Vector3D Axis(int axis)=>axis==0?new(1,0,0):axis==1?new(0,1,0):new(0,0,1);

    private void Face(Point3D a,Point3D b,Point3D c,Point3D? d,string color)
    {
        var normal=Vector3D.CrossProduct(b-a,c-a);
        if(normal.LengthSquared<1e-17)return;
        normal.Normalize();normal=Rotate(normal);
        var m=Geometry(color);
        var v=m.Positions;var n=m.Normals;var t=m.TriangleIndices;
        var start=v.Count;
        v.Add(At(a));v.Add(At(b));v.Add(At(c));
        n.Add(normal);n.Add(normal);n.Add(normal);
        t.Add(start);t.Add(start+1);t.Add(start+2);
        if(d.HasValue)
        {
            v.Add(At(d.Value));n.Add(normal);
            t.Add(start);t.Add(start+2);t.Add(start+3);
        }
    }
    public void Tri(Point3D a,Point3D b,Point3D c,string color)=>Face(a,b,c,null,color);
    public void Quad(Point3D a,Point3D b,Point3D c,Point3D d,string color)=>Face(a,b,c,d,color);

    public void Box(double x,double y,double z,double width,double height,double depth,string color,double yaw=0)
    {
        double angle=yaw*Math.PI/180;
        var right=new Vector3D(Math.Cos(angle),0,-Math.Sin(angle))*(width/2);
        var front=new Vector3D(Math.Sin(angle),0,Math.Cos(angle))*(depth/2);
        var up=new Vector3D(0,height/2,0);
        var p=new Point3D(x,y,z);
        void Pair(Vector3D a,Vector3D b,Vector3D c)
        {
            Quad(p+c-a-b,p+c+a-b,p+c+a+b,p+c-a+b,color);
            Quad(p-c+a-b,p-c-a-b,p-c-a+b,p-c+a+b,color);
        }
        Pair(right,up,front);Pair(up,front,right);Pair(front,right,up);
    }
    public void Cyl(double x,double y,double z,double radius,double height,string color,int sides=16,double top=-1,double yaw=0)=>
        Tube(new(x,y-height/2,z),new(x,y+height/2,z),radius,color,sides,top,yaw);
    public void Rod(Point3D a,Point3D b,double radius,string color,int sides=8,double top=-1)=>Tube(a,b,radius,color,sides,top,0);
    private void Tube(Point3D a,Point3D b,double radius,string color,int sides,double top,double yaw)
    {
        if((b-a).LengthSquared<1e-16)return;
        if(top<0)top=radius;
        var w=Unit(b-a);
        var u=Unit(Vector3D.CrossProduct(w,Math.Abs(w.Y)>.96?Axis(2):Axis(1)));
        var v=Vector3D.CrossProduct(w,u);
        var turn=yaw*Math.PI/180;
        Vector3D Radial(int i)
        {
            double t=Math.Tau*i/sides+turn;
            return u*Math.Cos(t)+v*Math.Sin(t);
        }
        var current=Radial(0);
        for(int i=1;i<=sides;i++)
        {
            var next=Radial(i);
            if(radius>0)Tri(a,a+next*radius,a+current*radius,color);
            if(top>0)Tri(b,b+current*top,b+next*top,color);
            if(top==0)Tri(a+current*radius,a+next*radius,b,color);
            else if(radius==0)Tri(a,b+next*top,b+current*top,color);
            else Quad(a+current*radius,a+next*radius,b+next*top,b+current*top,color);
            current=next;
        }
    }
    public void Ball(double x,double y,double z,double rx,double ry,double rz,string color,int sides=12)
    {
        int bands=Math.Max(4,sides/2);
        var m=Geometry(color);int start=m.Positions.Count;
        for(int r=0;r<=bands;r++)
        {
            var angle=Math.PI*r/bands-Math.PI/2;
            for(int i=0;i<sides;i++)
            {
                double u=Math.Tau*i/sides;
                double a=Math.Cos(u)*Math.Cos(angle),b=Math.Sin(angle),c=-Math.Sin(u)*Math.Cos(angle);
                m.Positions.Add(At(new(x+a*rx,y+b*ry,z+c*rz)));
                m.Normals.Add(Rotate(Unit(new(a/Math.Max(.0001,rx),b/Math.Max(.0001,ry),c/Math.Max(.0001,rz)))));
                if(r==bands)continue;
                int left=start+r*sides+i,right=start+r*sides+(i+1)%sides;
                var t=m.TriangleIndices;
                if(r>0){t.Add(left);t.Add(right);t.Add(left+sides);}
                if(r<bands-1){t.Add(right);t.Add(right+sides);t.Add(left+sides);}
            }
        }
    }
    private static (Vector3D u,Vector3D v,Vector3D w) Frame(int axis)
    {
        var w=Axis(axis);var u=axis==0?Axis(1):Axis(0);return (u,Vector3D.CrossProduct(w,u),w);
    }
    public void Torus(double x,double y,double z,double radius,double tube,string color,int axis=1,int sides=24,int rings=6)
    {
        var (u,v,w)=Frame(axis);
        var m=Geometry(color);
        int start=m.Positions.Count;
        var p=new Point3D(x,y,z);
        for(int i=0;i<sides;i++)
        {
            var a=i*Math.Tau/sides;var n=u*Math.Cos(a)+v*Math.Sin(a);
            for(int j=0;j<rings;j++)
            {
                var b=j*Math.Tau/rings;var normal=n*Math.Cos(b)+w*Math.Sin(b);
                m.Positions.Add(At(p+n*radius+normal*tube));m.Normals.Add(Rotate(normal));
                var l=start+i*rings;var r=start+((i+1)%sides)*rings;
                int k=(j+1)%rings;
                var t=m.TriangleIndices;
                t.Add(l+j);t.Add(r+j);t.Add(l+k);
                t.Add(r+j);t.Add(r+k);t.Add(l+k);
            }
        }
    }
    public void Gear(double x,double y,double z,double radius,double thickness,int teeth,string color,int axis=2)
    {
        var p=new Point3D(x,y,z);var (u,v,w)=Frame(axis);var half=w*(thickness/2);
        Point3D Polar(double angle,double r)=>p+radius*r*(Math.Cos(angle)*u+Math.Sin(angle)*v);
        void Segment(Point3D a,Point3D b,Point3D c,Point3D d)
        {
            Quad(a+half,b+half,c+half,d+half,color);
            Quad(d-half,c-half,b-half,a-half,color);
            Quad(a-half,b-half,b+half,a+half,color);Quad(c-half,d-half,d+half,c+half,color);
        }
        for(int i=0;i<teeth;i++)
        {
            double t=Math.Tau/teeth;var angle=t*i;
            double[] edges=[0,.12,.46,.58,1];
            double[] heights=[.865,1,1,.865,.865];
            for(int j=0;j<4;j++)
            {
                double a=angle+t*edges[j],b=angle+t*edges[j+1];
                Segment(Polar(a,heights[j]),Polar(b,heights[j+1]),Polar(b,.70),Polar(a,.70));
            }
        }
        for(int i=0;i<6;i++)
        {
            double a=i*Math.Tau/6;
            var k=(v*Math.Cos(a)-u*Math.Sin(a))*radius*.055;
            var d=Polar(a,.16);var e=Polar(a,.72);
            Segment(e-k,e+k,d+k,d-k);
            Quad(d-k-half,e-k-half,e-k+half,d-k+half,color);
            Quad(e+k-half,d+k-half,d+k+half,e+k+half,color);
        }
        Rod(p-half*1.25,p+half*1.25,radius*.24,color,12);
        Rod(p-half*1.4,p+half*1.4,radius*.12,"#314161",8);
    }
}
