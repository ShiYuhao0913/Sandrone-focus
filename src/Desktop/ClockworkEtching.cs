using System.Windows;
using System.Windows.Media;

namespace Atelier;

// 在矢量坐标里刻出齿廓、轮辐和分度圈，跟随屏幕缩放而不依赖位图。
internal sealed class ClockworkEtching : FrameworkElement
{
    public bool Light {get;set;}
    protected override void OnRender(DrawingContext dc)
    {
        if(RenderSize.Width<=0 || RenderSize.Height<=0)return;
        var ink=(SolidColorBrush)new BrushConverter().ConvertFromString(Light?"#91622B":"#F4CB8A")!;
        var pen=new Pen(ink,1);
        var thin=new Pen(ink,.64);
        var mid=new Point(0,0);
        Point On(double r,double a)=>new(r*Math.Cos(a),r*Math.Sin(a));
        void Ring(double r,Pen p)=>dc.DrawEllipse(null,p,mid,r,r);
        void Wheel(double x,double y,double radius,int teeth,double tilt)
        {
            dc.PushTransform(new TranslateTransform(x,y));
            dc.PushTransform(new RotateTransform(tilt));
            var g=new StreamGeometry();
            using(var ctx=g.Open())
            {
                double step=Math.Tau/teeth;
                ctx.BeginFigure(On(radius,0),false,true);
                for(int n=0;n<teeth;n++)
                {
                    ctx.LineTo(On(radius,(n+.22)*step),true,false);
                    ctx.LineTo(On(radius*1.13,(n+.34)*step),true,false);
                    ctx.LineTo(On(radius*1.13,(n+.66)*step),true,false);
                    ctx.LineTo(On(radius,(n+.78)*step),true,false);
                }
            }
            dc.DrawGeometry(null,pen,g);
            Ring(radius*.83,pen);Ring(radius*.26,pen);Ring(radius*.16,thin);
            for(int n=0;n<6;n++)
            {
                double a=Math.Tau*n/6;
                dc.DrawLine(pen,On(radius*.26,a),On(radius*.83,a));
                dc.DrawLine(thin,On(radius*.26,a+.2),On(radius*.83,a+.065));
            }
            dc.Pop();dc.Pop();
        }
        dc.PushClip(new RectangleGeometry(new Rect(RenderSize)));
        dc.PushTransform(new TranslateTransform(ActualWidth*.65,ActualHeight*.57));
        Ring(114,thin);Ring(119,thin);Ring(124,thin);
        for(int i=0;i<96;i++)dc.DrawLine(thin,On(114,i*Math.PI/48),On(i%4==0?104:110,i*Math.PI/48));
        Wheel(0,0,69,24,9);
        Wheel(-87,-67,34,12,4);
        Wheel(-93,76,45,16,10);
        Wheel(65,-83,30,10,10);
        dc.Pop();
        dc.Pop();
    }
}
