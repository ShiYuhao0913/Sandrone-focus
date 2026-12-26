using System.Windows;
using System.Windows.Media;

namespace Atelier;

/// <summary>每日生成一条街景，专注时间决定建筑规模，完成任务点亮灯火。</summary>
internal sealed class DayDistrict : FrameworkElement
{
    private const string Navy="#1A324A",Brass="#DCA263",Gold="#FFDC92",Pearl="#FFF4C8";
    private sealed record Scheme(string Zenith,string Horizon,string Hill,string Haze,string Wall,string Tile,string Accent)
    {
        public Brush Sky {get;}=Art.Gradient(Zenith,Horizon);
    }
    private static readonly Scheme Quiet=new("#C5D3D9","#F1ECE0","#A6B4BB","#798F9F","#708999","#435A70","#8FA7A7");
    private static readonly Scheme[] Weather=[
        new("#4887AF","#FFE9B2","#BD9F90","#747F93","#E7B781","#2D5871","#9D4933"),
        new("#633F70","#FEB88D","#A36D80","#614C6A","#C68C69","#314161","#AD493D"),
        new("#1B355B","#92BDD3","#66839E","#38556F","#BA936E","#284760","#B85142"),
        new("#32778A","#FFE7AE","#8CAC9F","#517B7E","#E2BC8A","#266461","#AA5D42"),
        new("#8E7385","#FFCF88","#CA9277","#8A636B","#DB9E69","#40536D","#8C3934"),
        new("#637F9D","#E2EFF0","#9EB1BD","#617F98","#D3AE87","#455F7B","#7E3E44")
    ];
    private readonly int seed,stage,done;
    private readonly Scheme palette;

    public DayDistrict(DateTime day,long seconds,int done)
    {
        seed=unchecked(DateOnly.FromDateTime(day).DayNumber*7919);
        stage=seconds switch{<=0=>0,<900=>1,<1800=>2,<3600=>3,<7200=>4,<10800=>5,_=>6};
        this.done=Math.Max(0,done);
        palette=stage==0 && done<=0?Quiet:Weather[(uint)seed%Weather.Length];
        IsHitTestVisible=false;
        ClipToBounds=true;
    }

    protected override void OnRender(DrawingContext dc)
    {
        if(ActualWidth<=0 || ActualHeight<=0)return;
        double zoom=Math.Min(ActualHeight/112,ActualWidth/220);
        double w=ActualWidth/zoom,h=ActualHeight/zoom;
        var a=new Art(dc);
        // 以画面下沿固定地平线，卡片变宽时月亮仍保持圆形。
        a.At(0,0,zoom);
        a.Box(0,0,w,h,palette.Sky);
        var plan=new Random(seed^54321);
        int style=plan.Next(5),side=plan.Next(2)*2-1;
        double origin=w*.5+side*plan.Next(-12,13),baseY=h-17;
        Atmosphere(a,w,h,side,style);

        // 固定地块位置和屋顶，升级或新完成任务时维持原有布局。
        int count=stage switch{0=>0,1=>1,2=>2,3=>3,4=>5,5=>7,_=>9};
        int pitch=Math.Min(33,(int)(w/8.2));
        for(int i=0;i<9;i++)
        {
            double x=origin+(i%2==1?side:-side)*((i+1)/2)*pitch;
            if(x< -20 || x>w+20)continue;
            double width=i==0?pitch+1:pitch-3;
            if(i>=count)
            {
                Footing(a,x,baseY,width,i);
                continue;
            }
            var lot=new Random(unchecked(seed+i*347+19));
            int kind=i==0?style:(style+lot.Next(1,5))%5;
            int floors=i==0?(stage>=4?4:3):lot.Next(1,4);
            Structure(a,x,baseY,width,floors,kind,i,side);
        }
        Promenade(a,w,baseY,origin);
        if(stage==6)Dirigible(a,w*(side==1?.24:.76),h-91);
        a.Pop();
    }

    private void Atmosphere(Art a,double w,double h,int side,int style)
    {
        var sky=new Random(seed^19335);
        double sunX=w*(side==1?.77:.23),sunY=h-sky.Next(70,90),r=sky.Next(11,17);
        if(stage!=0 || done!=0)
        {
            a.Glow(sunX,sunY,76,63,"#BAFFECAB");
            a.O(sunX,sunY,r,r,Pearl);
            a.O(sunX,sunY,r+3,r+3,null,"#BDFFFADB",.8);
            a.O(sunX,sunY,r+14,r+14,null,"#6EFFFADB",.6);
            a.At(sunX,sunY);a.Rotate(-17*side);
            a.O(0,0,92,24,null,"#6AFFEEBA",.8);a.O(92,0,1.8,1.8,Pearl);
            a.Pop();a.Pop();
            for(int i=0;i<4;i++)
            {
                double x=sky.NextDouble()*w,y=h-103+sky.Next(31);
                a.Spark(x,y,sky.Next(2,4),"#DDFFF7D1");
                a.L(x-28,y+9,x+18,y+9,"#79FFF4CA",.7);
            }
        }
        for(int row=0;row<2;row++)
        {
            string shade=row==0?palette.Hill:palette.Haze;
            var ridge=new List<double>{-1,h};
            for(double x=-1;x<w+54;x+=sky.Next(17,42))
            {
                double y=h-(row==0?36:28)-sky.Next(5,28)+4*Math.Sin(x*.07+style);
                ridge.Add(x);ridge.Add(y);
            }
            ridge.Add(w+52);ridge.Add(h);a.Poly(shade,null,0,ridge.ToArray());
        }
        if(stage==0 && done==0)return;
        for(double x=-4;x<w;)
        {
            double width=sky.Next(8,18),top=h-29-sky.Next(5,23);
            a.Box(x,top,width,h-top,"#6B243E56");
            a.Poly("#6B243E56",null,0,x,top,x+.5*width,top-sky.Next(4,16),x+width,top);
            if(done>0)a.Box(x+3,top+5,2,3,"#AEFCD988");
            x+=width+1;
        }
    }

    private void Footing(Art a,double x,double y,double width,int i)
    {
        a.At(x,y);
        a.Box(-width*.44,-6,width*.88,6,palette.Tile,Navy,.8);
        a.L(-width*.45,-6,width*.45,-6,stage==0 && done==0?"#B0BBC0":Gold,1.4);
        if(done>0 || stage>0)
        {
            a.Box(-width*.28,-4,width*.56,2,done>i?Pearl:Brass);
            if(done>i)
            {
                a.L(0,-6,0,-24,Navy,1.5);
                a.Box(-2,-25,4,6,Pearl,Brass,.8,1);
                a.Glow(0,-21,15,17,"#DBFFC05A");
            }
        }
        a.Pop();
    }

    private void Structure(Art a,double x,double y,double width,int floors,int kind,int i,int side)
    {
        int top=-floors*10-6;
        double r=width*.5;
        a.At(x,y);
        a.Box(-r,top,width,-top,palette.Wall,Navy,1);
        a.Box(r*.46,top,r*.54,-top,"#524F2C36");
        a.L(-r+2,top,-r+2,-2,"#BBFFE2AD",1.2);
        for(int f=0;f<floors;f++)
        {
            int beam=-10-f*10;
            a.L(-r,beam-2,r,beam-2,Navy,.7);
            for(int k=-1;k<=1;k++)
            {
                double center=k*r*.52;
                bool lit=done>((i*3+f*4+k+1)%9);
                a.Box(center-2,beam,4,7,lit?Pearl:Navy,Navy,.7,1.2);
                if(lit)a.Glow(center,beam+4,6,7,"#A8FFAD45");
            }
        }
        a.At(0,top);
        double apex;
        switch(kind)
        {
            case 0: // 斜屋顶与三角天窗。
                a.Poly(palette.Tile,Navy,1,-r-2,0,-r*.6,-14,r*.6,-14,r+2,0);
                a.Poly(palette.Wall,Navy,1,-6,0,0,-11,6,0);
                a.Box(-1.5,-6,3,5,Navy);apex=-14;
                break;
            case 1: // 铜穹顶。
                a.O(0,0,r,r,palette.Tile,Navy,1.3);
                a.O(0,0,r*.5,r,null,Brass,.9);a.L(0,0,0,-r-5,Gold,1);
                a.Box(-r,0,width,r,palette.Wall);
                for(int p=-1;p<=1;p++)a.Box(p*r*.52-1.8,3,3.6,7,done>1?Pearl:Navy);
                apex=-r-5;break;
            case 2: // 钟表屋。
                a.Box(-r+2,-16,width-4,16,palette.Tile,Navy,1);
                a.Poly(palette.Tile,Navy,1,-r,-16,0,-29,r,-16);
                a.O(0,-9,7,7,Pearl,Brass,1.5);
                a.L(-3,-12,0,-9,Navy,1.3);a.L(0,-9,4,-11,Navy,1.1);
                apex=-29;break;
            case 3: // 锯齿屋顶和条纹烟囱。
                for(int p=-1;p<=1;p+=2)
                {
                    double chimney=p*r*.48,stack=p==1?22:17;
                    a.Box(chimney-2.6,-stack,5.2,stack,palette.Accent,Navy,1);
                    a.L(chimney-3,-stack+2,chimney+3,-stack+2,Gold,1.5);
                    a.Poly(palette.Tile,Navy,1,chimney-r*.5,0,chimney+r*.5,-10,chimney+r*.5,0);
                }
                apex=-12;break;
            default: // 钟楼。
                a.Poly(palette.Tile,Navy,1,-r,0,-6,-8,0,-30,6,-8,r,0);
                a.L(0,-28,0,0,Brass,1);
                a.O(0,-7,3,3,Gold,Navy,1);apex=-30;break;
        }
        a.Box(-r-1,-1,width+2,3,Brass,Navy,.8);
        if(i<done && i<5)Pennant(a,0,apex,side);
        else a.Diamond(0,apex,2.1,Gold);
        a.Pop();a.Pop();
    }

    private void Pennant(Art a,double x,double y,int side)
    {
        a.L(x,y,x,y-12,Navy,1.2);
        a.Poly(palette.Accent,Gold,.6,x,y-11,x+side*12,y-13,x+side*9,y-10,x+side*12,y-8,x,y-6);
    }

    private void Promenade(Art a,double w,double y,double origin)
    {
        a.Box(0,y,w,17,Navy);
        a.L(0,y+2,w,y+2,stage==0 && done==0?palette.Hill:Brass,1.5);
        if(stage==0 && done==0)return;
        for(double x=origin%26-26;x<w+14;x+=26)
        {
            a.O(x,y+16,10,11,palette.Haze,Brass,1.3);
            a.Box(x+10,y+5,6,12,palette.Tile);
            if(done>0)a.Diamond(x+13,y+9,2,Gold);
        }
        if(stage==0 && done>0)
        {
            a.L(origin-39,y-35,origin-39,y,Navy,1.6);
            a.L(origin+39,y-35,origin+39,y,Navy,1.6);
            Pennant(a,origin-39,y-35,1);Pennant(a,origin+39,y-35,1);
            for(int i=0;i<=10;i++)
            {
                double x=origin-39+7.8*i,v=y-35+8*Math.Sin(i*Math.PI/10);
                if(i<10)a.L(x,v,x+7.8,y-35+8*Math.Sin((i+1)*Math.PI/10),Navy);
                a.O(x,v,1.8,1.8,Gold);
            }
        }
    }

    private static void Dirigible(Art a,double x,double y)
    {
        a.At(x,y);
        a.Poly("#A84935",Navy,.8,-12,-1,-21,-8,-19,0,-21,6);
        a.O(0,0,17,7,Gold,Navy,1);
        a.O(0,0,17,2.7,Navy);a.L(0,-7,0,7,Brass,1.2);
        a.Box(-6,7,12,3,Navy);a.Pop();
    }

    // 复盘和街区图册共用画笔缓存，绘图上下文只在当前卡片绘制时使用。
    private sealed class Art(DrawingContext dc)
    {
        private static readonly Dictionary<string,Brush> Inks=new();
        private static readonly Dictionary<(string,double),Pen> Pens=new();
        private static Brush B(string hex)
        {
            if(Inks.TryGetValue(hex,out var known))return known;
            var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)!);b.Freeze();return Inks[hex]=b;
        }
        private static Pen? P(string? stroke,double width=1)
        {
            if(stroke==null || width<=0)return null;
            if(Pens.TryGetValue((stroke,width),out var known))return known;
            var p=new Pen(B(stroke),width){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
            p.Freeze();return Pens[(stroke,width)]=p;
        }
        private static Color Colour(string hex)=>((SolidColorBrush)B(hex)).Color;
        public static Brush Gradient(string first,string last)
        {
            var b=new LinearGradientBrush(Colour(first),Colour(last),90);
            b.Freeze();return b;
        }
        private static readonly Dictionary<string,Brush> Halos=new();
        public void Glow(double x,double y,double w,double h,string colour)
        {
            if(!Halos.TryGetValue(colour,out var b))
            {
                var c=Colour(colour);
                var r=new RadialGradientBrush(c,Color.FromArgb(0,c.R,c.G,c.B));
                r.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(c.A*.36),c.R,c.G,c.B),.45));
                r.Freeze();b=Halos[colour]=r;
            }
            dc.DrawEllipse(b,null,new Point(x,y),w,h);
        }
        public void L(double x,double y,double endX,double endY,string ink,double width=1)=>
            dc.DrawLine(P(ink,width),new Point(x,y),new Point(endX,endY));
        public void O(double x,double y,double rx,double ry,object? fill,string? stroke=null,double w=1)=>
            dc.DrawEllipse(Fill(fill),P(stroke,w),new Point(x,y),rx,ry);
        public void Box(double x,double y,double w,double h,object? fill,string? stroke=null,double width=1,double rad=0)=>
            dc.DrawRoundedRectangle(Fill(fill),P(stroke,width),new Rect(x,y,w,h),rad,rad);
        private static Brush? Fill(object? obj)=>obj is string s?B(s):obj as Brush;
        public void Poly(object? fill,string? stroke,double width,params double[] xy)
        {
            var shape=new StreamGeometry();
            using(var g=shape.Open())
            {
                g.BeginFigure(new Point(xy[0],xy[1]),fill!=null,true);
                for(int i=2;i<xy.Length;i+=2)g.LineTo(new Point(xy[i],xy[i+1]),true,false);
            }
            shape.Freeze();dc.DrawGeometry(Fill(fill),P(stroke,width),shape);
        }
        public void Diamond(double x,double y,double r,string c,string? stroke=null,double line=1)=>
            Poly(c,stroke,line,x,y-r,x+r,y,x,y+r,x-r,y);
        public void Spark(double x,double y,double r,string c)
        {
            L(x-r*.6,y,x+r*.6,y,c,.9);L(x,y-r,x,y+r,c,1.1);O(x,y,r*.26,r*.26,c);
        }
        public void At(double x,double y,double z=1)=>dc.PushTransform(new MatrixTransform(z,0,0,z,x,y));
        public void Rotate(double degrees,double x=0,double y=0)=>dc.PushTransform(new RotateTransform(degrees,x,y));
        public void Pop()=>dc.Pop();
    }
}
