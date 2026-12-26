using System.Windows;
using System.Windows.Media;

namespace Atelier;

// 沙盘背衬只在切换昼夜或调整窗口时重绘。留白处的星图与刻度取自机械制图的线条。
internal sealed class CityBackdrop:FrameworkElement
{
    private bool night;
    public void Configure(bool night){this.night=night;InvalidateVisual();}
    private static Brush Ink(string color)=>(Brush)new BrushConverter().ConvertFromString(color)!;
    private static Color C(string color)=>(Color)ColorConverter.ConvertFromString(color);
    protected override void OnRender(DrawingContext dc)
    {
        double w=ActualWidth,h=ActualHeight;
        var bg=new LinearGradientBrush{StartPoint=new(.48,0),EndPoint=new(.5,1)};
        bg.GradientStops.Add(new(C(night?"#0A172C":"#779BAE"),0));
        bg.GradientStops.Add(new(C(night?"#234363":"#BDD1D2"),.48));
        bg.GradientStops.Add(new(C(night?"#12273B":"#EFE1CD"),1));
        dc.DrawRectangle(bg,null,new Rect(RenderSize));
        if(h<180)return;
        var r=new Random(17);
        var pen=new Pen(Ink(night?"#38E6CCA0":"#40FFFBEC"),.8);
        var sketch=Ink(night?"#90FFDE9B":"#A5FFF9D7");
        foreach(int side in new[]{0,1})
        {
            var origin=new Point(side==0?w*.056:w*.938,side==0?h*.33:h*.18);
            double radius=Math.Min(w*.135,h*.3);
            dc.DrawEllipse(null,pen,origin,radius,radius);
            dc.DrawEllipse(null,pen,origin,radius*.94,radius*.94);
            dc.DrawEllipse(null,pen,origin,radius*.70,radius*.70);
            for(int i=0;i<72;i++)
            {
                double angle=i*Math.Tau/72;
                var v=new Vector(Math.Sin(angle),Math.Cos(angle))*radius;
                dc.DrawLine(pen,origin+v*.94,origin+v*(i%6==0?.859:.918));
                if(i%18==0)dc.DrawEllipse(sketch,null,origin+v*.94,2.4,2.4);
            }
        }
        for(int i=0;i<137;i++)
        {
            var p=new Point(r.NextDouble()*w,r.NextDouble()*h*.73);
            var radius=.36+r.NextDouble()*(night?1.22:.8);
            dc.DrawEllipse(sketch,null,p,radius,radius);
            if(i%14==0)
            {
                dc.DrawLine(pen,p-new Vector(4,0),p+new Vector(4,0));
                dc.DrawLine(pen,p-new Vector(0,6),p+new Vector(0,6));
            }
        }
        if(night)
        {
            Point moon=new(w*.785,h*.19);
            double size=Math.Min(h*.065,w*.032);
            var glow=new RadialGradientBrush(C("#69FFE9B9"),C("#00FFF9D3"));
            dc.DrawEllipse(glow,null,moon,size*3,size*3);
            dc.DrawEllipse(Ink("#FFF1CE"),null,moon,size,size);
            dc.DrawEllipse(null,pen,moon,size*1.3,size*1.3);
        }
    }
}
