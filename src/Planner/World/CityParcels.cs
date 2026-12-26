using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Atelier;

internal sealed partial class CityViewport
{
    private readonly ParcelOverlay marks;
    private Cell? paintStart,hover;
    private int tool=-1;
    public int Layer {get;private set;}
    public void SetLayer(int kind)
    {
        Layer=kind;marks.InvalidateVisual();
    }
    public bool Planning {get;private set;}
    public event Action<string>? Hint;
    public event Action? RotatePlan;
    public event Action<List<(int x,int z)>>? Drawn;
    public void EnablePlan(bool active,int selected)
    {
        if(Planning==active && tool==selected)return;
        CancelDrawing();hover=null;Planning=active;tool=selected;marks.InvalidateVisual();
    }
    private void Pan(double x,double z)
    {
        if(Bench!=null){Bench=null;ViewChanged?.Invoke();}
        if(View is 2 or 3)SetView(5);
        if(scene?.Estate is {Shared:true,Section:EstateView.Whole})
            target+=new Vector3D(-Math.Cos(yaw)*x,z*Math.Cos(pitch),Math.Sin(yaw)*x);
        else target+=new Vector3D(-Math.Cos(yaw)*x+Math.Sin(yaw)*z,0,Math.Sin(yaw)*x+Math.Cos(yaw)*z);
        ClampTarget();PositionCamera();
    }
    private void ClampTarget()
    {
        if(scene?.Estate.Shared==true)
        {
            target.X=Math.Clamp(target.X,-12,12);
            target.Y=Math.Clamp(target.Y,0,scene.Estate.Storeys*CityScene.FloorHeight);
            target.Z=Math.Clamp(target.Z,-4,4);return;
        }
        if(scene?.Estate.Inside==true)
        {
            target.X=Math.Clamp(target.X,-5,5);target.Z=Math.Clamp(target.Z,-3.8,3.8);return;
        }
        target.X=Math.Clamp(target.X,-MetroMap.X*3.6,MetroMap.X*3.6);
        target.Z=Math.Clamp(target.Z,-MetroMap.Z*3.6,MetroMap.Z*3.6);
    }
    private (Vector3D forward,Vector3D right,Vector3D up,double focal) Frame()
    {
        var f=camera.LookDirection;f.Normalize();
        var r=Vector3D.CrossProduct(f,camera.UpDirection);r.Normalize();
        return (f,r,Vector3D.CrossProduct(r,f),ActualWidth*.5/Math.Tan(camera.FieldOfView*Math.PI/360));
    }
    private Point3D? Ground(Point screen)
    {
        var (f,r,u,k)=Frame();
        if(k<=0)return null;
        var ray=f+r*((screen.X-ActualWidth/2)/k)-u*((screen.Y-ActualHeight/2)/k);
        if(scene?.Estate is {Shared:true,Section:EstateView.Whole})
            return ray.Z<-.01?camera.Position+ray*(-camera.Position.Z/ray.Z):null;
        if(ray.Y>=-.001)return null;
        double plane=scene?.Estate.Sky==true?target.Y:scene?.Estate.Shared==true?scene.Estate.Section*CityScene.FloorHeight:0;
        return camera.Position+ray*((plane-camera.Position.Y)/ray.Y);
    }
    internal Point Screen(double x,double z,double y=0)
    {
        var (f,r,u,k)=Frame();
        var delta=new Point3D(x,y,z)-camera.Position;
        double scale=k/Math.Max(.01,Vector3D.DotProduct(f,delta));
        return new(ActualWidth/2+scale*Vector3D.DotProduct(r,delta),ActualHeight/2-scale*Vector3D.DotProduct(u,delta));
    }
    private Cell? Parcel(Point p)=>Ground(p) is {} hit?
        scene?.Map.At((int)Math.Round(hit.X/MetroMap.Span),(int)Math.Round(hit.Z/MetroMap.Span)):null;
    internal bool StartDrawing(Point p)
    {
        if(!Planning || tool<0 || View is 2 or 3 || Parcel(p) is not {} c)return false;
        paintStart=c;hover=null;ShowLot(p);return true;
    }
    internal static List<(int x,int z)> Region(int kind,Cell start,Cell end)
    {
        var result=new List<(int,int)>();
        int sx=start.X,sz=start.Z,ex=end.X,ez=end.Z;
        if(kind==1)
        {
            // 铁轨沿拖动的主轴先行，再沿另一轴接到终点，避免斜向断轨。
            result.Add((sx,sz));
            void X(){while(sx!=ex){sx+=Math.Sign(ex-sx);result.Add((sx,sz));}}
            void Z(){while(sz!=ez){sz+=Math.Sign(ez-sz);result.Add((sx,sz));}}
            if(Math.Abs(ex-sx)>=Math.Abs(ez-sz)){X();Z();}else{Z();X();}
        }
        else for(int x=Math.Min(sx,ex);x<=Math.Max(sx,ex);x++)
            for(int z=Math.Min(sz,ez);z<=Math.Max(sz,ez);z++)result.Add((x,z));
        return result;
    }
    private void ShowLot(Point p)
    {
        if(scene==null)return;
        var c=Parcel(p);
        if(c==hover)return;
        hover=c;marks.InvalidateVisual();
        if(c==null){Hint?.Invoke("已到山谷边界。");return;}
        if(c.Kind<0 && paintStart==null){Hint?.Invoke(c.Gate?"码头  ·  向外拖出铁轨即可搭桥":"核心区  ·  点击下方「营造」建设地标");return;}
        if(tool==-1 || c.Kind>0 && paintStart==null)
        {
            var name=c.Pier?"升降井 · 承重地基":c.Kind<=0?c.Water?"水域":c.Mountain?"山地":"空地":MetroMap.Names[c.Kind];
            Hint?.Invoke($"({c.X}, {c.Z})  {name}   "+(c.Kind==1?(c.Linked?"已通车":"轨道网未接通核心区"):
                c.Kind>=2?$"{c.Level} 级   ·   {c.State}":c.Waterfront?"滨水地块":""));
            return;
        }
        var map=scene.Map;
        var cells=Region(tool,paintStart??c,c).Select(v=>map.At(v.x,v.z)!).ToArray();
        var valid=cells.Where(l=>map.Restriction(l,tool)=="").ToArray();
        Hint?.Invoke(valid.Length==0?map.Restriction(c,tool):
            $"{MetroMap.Names[tool]}   {valid.Length} 格    ·    "+(tool==0?"返还 ":"造价 ")+
            valid.Sum(v=>MetroMap.Price(v,tool==0?v.Kind:tool))+" 枚"+(paintStart!=null?"   ·   松开确认，Esc 取消":""));
    }
    internal void FinishDrawing(Point p)
    {
        if(paintStart==null)return;
        var last=Parcel(p);
        var cells=last==null?null:Region(tool,paintStart,last);
        CancelDrawing();
        if(cells!=null)Drawn?.Invoke(cells);
    }
    private void CancelDrawing()
    {
        paintStart=null;hover=null;
        if(IsMouseCaptured)ReleaseMouseCapture();
        marks.InvalidateVisual();
    }
    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        if(paintStart!=null)CancelDrawing();
    }
    private sealed class ParcelOverlay(CityViewport world):FrameworkElement
    {
        private static SolidColorBrush Paint(string color)
        {
            var b=(SolidColorBrush)new BrushConverter().ConvertFromString(color)!;b.Freeze();return b;
        }
        private static readonly Pen GridLine=new(Paint("#63729BA7"),.8);
        private static readonly Brush Served=Paint("#8130E1CA"),Unserved=Paint("#B0FF7A28");
        private static readonly Brush Good=Paint("#AC49DFB5"),Bad=Paint("#B4E46C43"),Gate=Paint("#E2FFB244");
        protected override void OnRender(DrawingContext dc)
        {
            if(!world.Planning || world.scene==null || world.View is 2 or 3)return;
            var map=world.scene.Map;
            var (f,r,u,k)=world.Frame();
            Point? P(double x,double z)
            {
                var delta=new Point3D(x*MetroMap.Span,.013,z*MetroMap.Span)-world.camera.Position;
                double depth=Vector3D.DotProduct(f,delta);
                if(depth<.1)return null;
                return new Point(ActualWidth/2+k*Vector3D.DotProduct(r,delta)/depth,
                    ActualHeight/2-k*Vector3D.DotProduct(u,delta)/depth);
            }
            void Square(StreamGeometryContext draw,double x,double z,double h)
            {
                var a=P(x-h,z-h);var b=P(x+h,z-h);var c=P(x+h,z+h);var d=P(x-h,z+h);
                if(a==null||b==null||c==null||d==null)return;
                draw.BeginFigure(a.Value,true,true);draw.LineTo(b.Value,true,false);draw.LineTo(c.Value,true,false);draw.LineTo(d.Value,true,false);
            }
            if(world.Layer is >0 and var layer)
            {
                var ok=new StreamGeometry();var missing=new StreamGeometry();
                using(var yes=ok.Open())
                using(var no=missing.Open())
                {
                    foreach(var cell in map.Cells)
                    {
                        if(cell.Mountain || cell.Kind<0 || cell.Water && cell.Kind!=1)continue;
                        bool covered=layer switch
                        {
                            1 when cell.Kind==1=>cell.Linked,
                            6=>cell.Waterfront && cell.Kind==0,
                            _=>cell.Served(layer)
                        };
                        bool need=layer switch{1=>cell.Kind>0,7=>cell.Kind is 2 or 3 or 4 or 10,
                            8=>cell.Kind==2,9=>cell.Kind==10,_=>false};
                        if(covered || need)Square(covered?yes:no,cell.X,cell.Z,.462);
                    }
                }
                dc.DrawGeometry(Served,null,ok);dc.DrawGeometry(Unserved,null,missing);
            }
            if(world.tool!=-1)
            {
                // 网格只覆盖可建平地，保留工坊和已建街区的可读性。
                var lines=new StreamGeometry();
                using(var pen=lines.Open())
                {
                    foreach(var cell in map.Cells)
                    {
                        if(cell.Mountain || cell.Pier || cell.Kind!=0 || cell.Water && world.tool!=1)continue;
                        if(P(cell.X,cell.Z) is not {} mid || mid.X< -160 || mid.Y< -160 || mid.X>ActualWidth+160 || mid.Y>ActualHeight+160)continue;
                        double x=cell.X-.5,z=cell.Z-.5;
                        if(P(x,z) is {} a && P(x+1,z) is {} b && P(x,z+1) is {} c)
                        {pen.BeginFigure(b,false,false);pen.LineTo(a,true,false);pen.LineTo(c,true,false);}
                    }
                }
                dc.DrawGeometry(null,GridLine,lines);
            }
            if(world.scene.Estate.Overview && world.Layer==0)return;
            foreach(var cell in map.Cells.Where(c=>c.Pier))
                if(P(cell.X,cell.Z) is {} pin)
                {
                    dc.DrawEllipse(Brushes.DarkSlateGray,null,pin,9,9);
                    dc.DrawEllipse(null,new Pen(Gate,2),pin,7,7);
                    dc.DrawLine(new Pen(Brushes.White,2),new(pin.X-3,pin.Y),new(pin.X+3,pin.Y));
                }
            foreach(var cell in map.Cells.Where(c=>c.Gate))
                if(P(cell.X,cell.Z) is {} port)
                {
                    dc.DrawEllipse(Brushes.White,null,port,6,6);
                    dc.DrawEllipse(Gate,null,port,4,4);
                }
            if(map.Offline>0)
            {
                foreach(var cell in map.Cells.Where(c=>c.Kind>=2 && !c.Operating))
                    if(P(cell.X,cell.Z) is {} center)
                    {
                        dc.DrawEllipse(Brushes.White,null,center,8,8);
                        dc.DrawEllipse(Brushes.Firebrick,null,center,6.8,6.8);
                        dc.DrawRoundedRectangle(Brushes.White,null,new Rect(center.X-1,center.Y-4.6,2,5.2),1,1);
                        dc.DrawEllipse(Brushes.White,null,new Point(center.X,center.Y+3),1.15,1.15);
                    }
            }
            if(world.hover is not {} end)return;
            var valid=new StreamGeometry();var invalid=new StreamGeometry();
            using(var yes=valid.Open())
            using(var no=invalid.Open())
                foreach(var p in Region(world.tool,world.paintStart??end,end))
                    if(map.At(p.x,p.z) is {} cell)
                        Square(world.tool<0 || map.Restriction(cell,world.tool)==""?yes:no,cell.X,cell.Z,.475);
            dc.DrawGeometry(Good,null,valid);dc.DrawGeometry(Bad,null,invalid);
        }
    }
}
