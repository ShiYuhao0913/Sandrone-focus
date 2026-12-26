using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

namespace Atelier;

// 沿主光方向投影静态机架。只在工位变化时烘焙一次，运动部件与车辆不参与投影。
internal sealed class WorkshopLight
{
    const int Res=1536;
    const double Span=160;
    private readonly byte[] mask=new byte[Res*Res];
    private readonly int opacity;
    public WorkshopLight(bool night)=>opacity=night?100:133;
    private static Point Project(Point3D v)=>new(Res*(.5+(v.X+v.Y*.55)/Span),Res*(.5+(v.Z-v.Y*.4)/Span));
    public void Add(MeshKit kit)
    {
        foreach(GeometryModel3D part in kit.Root.Children)
        {
            if(part.Geometry is not MeshGeometry3D mesh || mesh.Bounds.Y+mesh.Bounds.SizeY<.24)continue;
            var v=mesh.Positions;var t=mesh.TriangleIndices;
            for(int i=0;i<t.Count;i+=3)
            {
                var a=v[t[i]];var b=v[t[i+1]];var c=v[t[i+2]];
                if(Math.Max(a.Y,Math.Max(b.Y,c.Y))<.24)continue;
                var p=Project(a);var q=Project(b);var r=Project(c);
                if(p.Y>q.Y)(p,q)=(q,p);
                if(q.Y>r.Y)(q,r)=(r,q);
                if(p.Y>q.Y)(p,q)=(q,p);
                if(r.Y-p.Y<.01)continue;
                int end=Math.Min(Res,(int)Math.Ceiling(r.Y-.5));
                for(int y=Math.Max(0,(int)Math.Ceiling(p.Y-.5));y<end;y++)
                {
                    double h=y+.5;
                    double left=p.X+(h-p.Y)*(r.X-p.X)/(r.Y-p.Y);
                    double right=h<q.Y?p.X+(h-p.Y)*(q.X-p.X)/(q.Y-p.Y):
                        q.X+(h-q.Y)*(r.X-q.X)/(r.Y-q.Y);
                    if(left>right)(left,right)=(right,left);
                    int lo=Math.Max(0,(int)Math.Ceiling(left-.5)),hi=Math.Min(Res,(int)Math.Ceiling(right-.5));
                    if(hi>lo)Array.Fill(mask,(byte)opacity,y*Res+lo,hi-lo);
                }
            }
        }
    }
    public void Install(CityScene scene)
    {
        // 水面、钢板、路床和工位分开接收阴影，避免跨水时阴影悬空。
        var pixels=new int[mask.Length];
        for(int i=Res+1;i<mask.Length-Res-1;i++)
        {
            var a=(mask[i]*4+mask[i-1]+mask[i+1]+mask[i-Res]+mask[i+Res])/8;
            pixels[i]=(a<<24) | ((a/44)<<16) | ((a/18)<<8) | (a/9);
        }
        var bmp=BitmapSource.Create(Res,Res,96,96,PixelFormats.Pbgra32,null,pixels,Res*4);bmp.Freeze();
        var m=new MeshGeometry3D();
        foreach(var c in scene.Map.Cells)
        {
            if(c.Mountain)continue;
            double y=c.Kind<0?.079:c.Water?-.67:c.Kind>=2?.188:c.Kind==1?.113:.063;
            var p=m.Positions.Count;
            void Corner(double dx,double dz)
            {
                double x=c.CX+dx,z=c.CZ+dz;
                m.Positions.Add(new(x,y,z));m.TextureCoordinates.Add(new(.5+x/Span,.5+z/Span));
            }
            double s=MetroMap.Span/2;
            Corner(-s,-s);Corner(-s,s);Corner(s,s);Corner(s,-s);
            m.TriangleIndices.Add(p);m.TriangleIndices.Add(p+1);m.TriangleIndices.Add(p+2);
            m.TriangleIndices.Add(p);m.TriangleIndices.Add(p+2);m.TriangleIndices.Add(p+3);
        }
        var material=new DiffuseMaterial(new ImageBrush(bmp));
        var ground=new GeometryModel3D(m,material);ground.Freeze();scene.Root.Children.Add(ground);
    }
}
