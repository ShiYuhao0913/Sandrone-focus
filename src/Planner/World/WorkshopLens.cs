using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Atelier;

internal sealed partial class CityViewport
{
    // 镜头变化时投影工位灯光。遮罩与三维实体分开，齿轮旋转不需要刷新整张图层。
    private sealed class WorkshopLens(CityViewport view):FrameworkElement
    {
        private static Color Hex(string value)=>(Color)ColorConverter.ConvertFromString(value);
        private static Brush Halo(string near,string mid,string far)
        {
            var b=new RadialGradientBrush();
            b.GradientStops.Add(new(Hex(near),0));b.GradientStops.Add(new(Hex(mid),.42));b.GradientStops.Add(new(Hex(far),1));
            b.Freeze();return b;
        }
        private static readonly Brush Fire=Halo("#65FFDF74","#32FF913E","#00FA6330");
        private static readonly Brush Glass=Halo("#509AF9F0","#1A79D6FF","#0054A6CF");
        private static readonly Brush Shade=Halo("#000D2137","#000D2137","#5108162B");
        protected override void OnRender(DrawingContext dc)
        {
            if(view.scene is not {} scene || ActualWidth<10 || ActualHeight<10)return;
            var rect=new Rect(RenderSize);
            var (f,r,u,k)=view.Frame();
            var eye=view.camera.Position;
            if(scene.Night && !scene.Estate.Inside && !scene.Estate.Solo)
            {
                void Glow(Point3D spot,double radius,Brush light)
                {
                    var delta=spot-eye;
                    double ahead=Vector3D.DotProduct(f,delta);
                    if(ahead<3)return;
                    double scale=k/ahead;
                    double x=ActualWidth*.5+scale*Vector3D.DotProduct(r,delta);
                    double y=ActualHeight*.5-scale*Vector3D.DotProduct(u,delta);
                    double size=radius*scale;
                    if(x< -size || y< -size || x>ActualWidth+size || y>ActualHeight+size || size>ActualHeight*.45)return;
                    dc.DrawEllipse(light,null,new Point(x,y),size,size);
                }
                foreach(var c in scene.Map.Cells)
                {
                    if(!c.Operating)continue;
                    if(c.Kind==5)Glow(new(c.CX,1.32+c.Level*.36,c.CZ),1.98,Fire);
                    if(c.Kind==8)Glow(new(c.CX,1.3,c.CZ),1.15,Glass);
                }
                if(scene.Levels[1]>0)Glow(new(0,3+scene.Levels[1]*.36,-.55),2.54,Fire);
                if(scene.Levels[2]>0)Glow(CityMap.Plots[scene.Layout[2]]+new Vector3D(0,1.3,0),1.74,Glass);
            }
            var veil=new LinearGradientBrush(Hex(scene.Night?"#492A4B77":"#36F9DAA3"),Hex("#004C6C7D"),90);
            veil.EndPoint=new(.5,.4);veil.StartPoint=new(.5,0);
            dc.DrawRectangle(veil,null,rect);
            dc.PushOpacity(scene.Night?.86:.59);
            dc.DrawRectangle(Shade,null,rect);dc.Pop();
            if(!view.tracking)view.SiteLabels(dc);
        }
    }
}
