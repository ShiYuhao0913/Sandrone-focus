using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

namespace Atelier;

internal sealed partial class Residence
{
    // 室内只有一张地面。投影静态家具时使用低分辨率蒙版，离地越近的结构阴影越深。
    // 不参与拾取，也不在齿轮、唱片和行星转动时重复绘制。
    public static void Shadows(CityScene s)
    {
        const int w=380,h=288;
        var mask=new byte[w*h];
        static Point Project(Point3D v)=>new(w*(.5+(v.X+.28*v.Y)/10),h*(.5+(v.Z-.18*v.Y)/7.56));
        foreach(var group in s.Root.Children.OfType<Model3DGroup>().Where(x=>x.IsFrozen))
        foreach(var part in group.Children.OfType<GeometryModel3D>())
        {
            if(s.Picks.GetValueOrDefault(part)<500 || part.Geometry is not MeshGeometry3D mesh ||
                mesh.Bounds.Y+mesh.Bounds.SizeY<.11)continue;
            var positions=mesh.Positions;
            var indices=mesh.TriangleIndices;
            for(int i=0;i<indices.Count;i+=3)
            {
                var a=positions[indices[i]];var b=positions[indices[i+1]];var c=positions[indices[i+2]];
                byte shade=(byte)Math.Clamp(163-(a.Y+b.Y+c.Y)*26,89,155);
                var p=Project(a);var q=Project(b);var r=Project(c);
                if(p.Y>q.Y)(p,q)=(q,p);
                if(q.Y>r.Y)(q,r)=(r,q);
                if(p.Y>q.Y)(p,q)=(q,p);
                if(r.Y-p.Y<.01)continue;
                int end=Math.Min(h,(int)Math.Ceiling(r.Y-.5));
                for(int row=Math.Max(0,(int)Math.Ceiling(p.Y-.5));row<end;row++)
                {
                    double y=row+.5;
                    double left=p.X+(y-p.Y)*(r.X-p.X)/(r.Y-p.Y);
                    double right=y<q.Y?p.X+(y-p.Y)*(q.X-p.X)/(q.Y-p.Y):
                        q.X+(y-q.Y)*(r.X-q.X)/(r.Y-q.Y);
                    if(left>right)(left,right)=(right,left);
                    int first=Math.Max(0,(int)Math.Ceiling(left-.5)),last=Math.Min(w,(int)Math.Ceiling(right-.5));
                    for(int col=first;col<last;col++)
                    {
                        int at=row*w+col;
                        if(mask[at]<shade)mask[at]=shade;
                    }
                }
            }
        }
        var scratch=new byte[mask.Length];
        var pixels=new int[mask.Length];
        for(int pass=0;pass<2;pass++)
        {
            for(int y=0;y<h;y++)
            {
                int sum=0;
                for(int x=-3;x<w;x++)
                {
                    int start=y*w;
                    if(x+3<w)sum+=mask[start+x+3];
                    if(x>=4)sum-=mask[start+x-4];
                    if(x>=0)scratch[start+x]=(byte)(sum/7);
                }
            }
            for(int x=0;x<w;x++)
            {
                int sum=0;
                for(int y=-3;y<h;y++)
                {
                    if(y+3<h)sum+=scratch[(y+3)*w+x];
                    if(y>=4)sum-=scratch[(y-4)*w+x];
                    if(y>=0)mask[y*w+x]=(byte)(sum/7);
                }
            }
        }
        for(int i=0;i<mask.Length;i++)
        {
            int a=Math.Max(mask[i],79-4*Math.Min(i%w,i/w));
            pixels[i]=(a<<24)|((a/10)<<16)|((a/17)<<8)|(a/8);
        }
        var bitmap=BitmapSource.Create(w,h,96,96,PixelFormats.Pbgra32,null,pixels,w*4);
        bitmap.Freeze();
        var plane=new MeshGeometry3D
        {
            Positions=[new(-5,.039,-3.78),new(-5,.039,3.78),new(5,.039,3.78),new(5,.039,-3.78)],
            TextureCoordinates=[new(0,0),new(0,1),new(1,1),new(1,0)],
            TriangleIndices=[0,1,2,0,2,3]
        };
        var result=new GeometryModel3D(plane,new DiffuseMaterial(new ImageBrush(bitmap)));
        result.Freeze();s.Root.Children.Add(result);
    }
}
