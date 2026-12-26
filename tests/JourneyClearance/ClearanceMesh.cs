using System.Windows.Media.Media3D;
using static System.Math;

namespace Atelier;

// 按场景单位划分网格，人物经过时只计算相邻格子的三角面距离。
internal sealed class ClearanceMesh
{
    internal readonly record struct Face(Point3D A,Point3D B,Point3D C);
    private readonly Dictionary<(int,int,int),List<Face>> cells=new();
    private readonly List<(Model3D Model,MatrixTransform3D Parent)> moving=[];
    public void Clear()
    {
        cells.Clear();moving.Clear();
    }
    public void Include(Model3D model,bool animate=false)=>Index(model,Matrix3D.Identity,animate);

    // 室内梯门、轿厢以及车厢每一帧都有各自的变换，只在靠近人物后更新局部索引。
    public void SampleMotion(ClearanceMesh target,ResidentSpot spot)
    {
        if(moving.Count==0)throw new InvalidOperationException("未找到预期的活动网格。");
        target.Clear();
        var h=spot.Height;
        var area=new Rect3D(spot.Feet-new Vector3D(.2*h,0,.2*h),new Size3D(.4*h,1.1*h,.4*h));
        foreach(var (model,parent) in moving)
            if(parent.TransformBounds(model.Bounds).IntersectsWith(area))target.Index(model,parent.Value,false);
    }

    private void Index(Model3D model,Matrix3D t,bool animate)
    {
        if(animate && !model.Transform.IsFrozen)
        {
            moving.Add((model,new(t)));return;
        }
        var matrix=model.Transform.Value*t;
        if(model is Model3DGroup group)foreach(var child in group.Children)Index(child,matrix,animate);
        if(model is not GeometryModel3D g)return;
        var m=(MeshGeometry3D)g.Geometry;
        var pos=m.Positions.Select(p=>matrix.Transform(p)).ToArray();var idx=m.TriangleIndices;
        for(int i=0;i<idx.Count;i+=3)
        {
            var a=pos[idx[i]];var b=pos[idx[i+1]];var c=pos[idx[i+2]];
            int loX=(int)Floor(Min(a.X,Min(b.X,c.X)));
            int hiX=(int)Floor(Max(a.X,Max(b.X,c.X)));
            int loY=(int)Floor(Min(a.Y,Min(b.Y,c.Y)));
            int hiY=(int)Floor(Max(a.Y,Max(b.Y,c.Y)));
            int loZ=(int)Floor(Min(a.Z,Min(b.Z,c.Z)));
            int hiZ=(int)Floor(Max(a.Z,Max(b.Z,c.Z)));
            // 大片水面和地景只索引可建造范围，保护室外网格的内存上限。
            loX=Max(loX,-80);hiX=Min(hiX,80);loZ=Max(loZ,-66);hiZ=Min(hiZ,66);
            loY=Max(loY,-1);hiY=Min(hiY,62);
            for(int x=loX;x<=hiX;x++)for(int y=loY;y<=hiY;y++)for(int z=loZ;z<=hiZ;z++)
            {
                if(!cells.TryGetValue((x,y,z),out var bin))cells[(x,y,z)]=bin=[];
                bin.Add(new(a,b,c));
            }
        }
    }
    static double Edge(Point3D p,Point3D a,Point3D b)
    {
        var ab=b-a;var ap=p-a;
        return (ap-ab*Clamp(Vector3D.DotProduct(ab,ap)/Max(1e-20,ab.LengthSquared),0,1)).LengthSquared;
    }
    // 投影在三角形内部时取垂距，否则取三条边中最近的距离。
    static double Dist(Point3D p,Face f)
    {
        var ab=f.B-f.A;var ac=f.C-f.A;var ap=p-f.A;
        var n=Vector3D.CrossProduct(ab,ac);
        double s=Vector3D.DotProduct(ap,n);var n2=n.LengthSquared;
        double u=Vector3D.DotProduct(n,Vector3D.CrossProduct(ap,ac));
        double v=Vector3D.DotProduct(n,Vector3D.CrossProduct(ab,ap));
        if(u>=0 && v>=0 && u+v<=n2 && n2>0)return s*s/n2;
        return Min(Edge(p,f.A,f.B),Min(Edge(p,f.A,f.C),Edge(p,f.B,f.C)));
    }
    public (double d,Face f) Scan(Point3D p,double r)
    {
        double min=r*r;Face f=default;
        for(int x=(int)Floor(p.X-r);x<=Floor(p.X+r);x++)
        for(int z=(int)Floor(p.Z-r);z<=Floor(p.Z+r);z++)
        for(int y=(int)Floor(p.Y-r);y<=Floor(p.Y+r);y++)
            if(cells.TryGetValue((x,y,z),out var bin))foreach(var face in bin)
            {
                var d=Dist(p,face);
                if(d<min){min=d;f=face;}
            }
        return (Sqrt(min),f);
    }
}
