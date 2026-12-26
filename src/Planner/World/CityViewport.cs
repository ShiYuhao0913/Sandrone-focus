using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Threading;

namespace Atelier;

// 镜头和三维场景分离。移动视点、选地块、跟车时均保留已构建的网格。
internal sealed partial class CityViewport:Grid
{
    private readonly Viewport3D viewport=new(){ClipToBounds=true};
    private readonly ModelVisual3D district=new(),highlight=new();
    private readonly PerspectiveCamera camera=new(){NearPlaneDistance=.18,FarPlaneDistance=680,FieldOfView=42};
    private readonly DispatcherTimer timer=new(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(48)};
    private readonly Stopwatch frame=new();
    private readonly bool enabled,mini;
    private readonly CityBackdrop sky=new(){IsHitTestVisible=false};
    private readonly WorkshopLens lens;
    internal CityScene? ActiveScene=>scene;
    private CityScene? scene;
    private Point3D target=new(0,.6,0);
    private const double DefaultAngle=.325;
    private double yaw=DefaultAngle,pitch=.485,zoom=1,elapsed,gear,train,air;
    private double trainRate,airRate,motorRate;
    private bool paused,dragging,panning;
    private Point origin,last;
    private int selection=-1;
    public int View {get;private set;}
    public bool ShowCityDecks {get;set;}
    public bool Paused=>paused;
    public int Triangles=>scene?.TriangleCount??0;
    public int MechanicalCount=>scene?.MovingParts??0;
    public double Travel=>train;
    public Point3D Eye=>camera.Position;
    public event Action<int>? Picked;
    public event Action? ViewChanged;
    public CityViewport(bool enabled,bool mini=false)
    {
        this.enabled=enabled;this.mini=mini;
        Focusable=!mini;ClipToBounds=true;
        Children.Add(sky);
        viewport.Camera=camera;
        viewport.Children.Add(district);viewport.Children.Add(highlight);Children.Add(viewport);
        lens=new WorkshopLens(this){IsHitTestVisible=false};Children.Add(lens);
        marks=new ParcelOverlay(this){IsHitTestVisible=false};Children.Add(marks);
        RenderOptions.SetEdgeMode(viewport,EdgeMode.Unspecified);
        Cursor=Cursors.Hand;
        timer.Tick+=(_,_)=>{
            if(!IsVisible || !IsLoaded || paused){CheckClock();return;}
            double dt=Math.Clamp(frame.Elapsed.TotalSeconds,0,.16);frame.Restart();
            Step(dt);
        };
        Loaded+=(_,_)=>CheckClock();
        Unloaded+=(_,_)=>CheckClock();
        IsVisibleChanged+=(_,_)=>CheckClock();
        SizeChanged+=(_,_)=>{Clip=new RectangleGeometry(new Rect(RenderSize),mini?11:14,mini?11:14);PositionCamera();};
        LostMouseCapture+=(_,_)=>{dragging=false;Cursor=Cursors.Hand;};
        System.Windows.Automation.AutomationProperties.SetName(this,"发条之城三维沙盘。拖动旋转，右键平移，滚轮拉近，双击建筑近看，Home 回到全景。");
    }
    private bool clockSuspended;
    internal void SuspendClock(bool value)
    {
        clockSuspended=value;CheckClock();
    }
    private void CheckClock()
    {
        bool run=enabled && !paused && !clockSuspended && IsLoaded && IsVisible && scene!=null && (!mini || motorRate>1.21);
        if(run==timer.IsEnabled)return;
        if(run){frame.Restart();timer.Start();}
        else {timer.Stop();frame.Stop();}
    }
    public void PauseMotion()
    {
        paused=!paused;CheckClock();ViewChanged?.Invoke();
    }
    public void Step(double delta)
    {
        if(paused || scene==null)return;
        elapsed+=delta;gear+=delta*motorRate;train+=delta*trainRate;air+=delta*airRate;
        scene.Position(elapsed,gear,train,air);
        JourneyFrame?.Invoke(delta);
        AnimateResident(delta);
        if(View is 2 or 3)PositionCamera();
    }
    private CityScene? groundCache;
    private readonly CityScene?[] roomKits=new CityScene?[6];
    public void LoadCity(int[] levels,int[] parts,bool preview,bool night,bool focus,int route,int selected,int[] layout,MetroMap map,CityScene? shared=null,EstateView? estate=null)
    {
        estate??=EstateView.Ground;
        bool Matches(CityScene? other,EstateView filter)=>other!=null && other.Night==night && other.Full==preview && other.Map==map &&
            filter.Same(other.Estate) && levels.SequenceEqual(other.Levels) && parts.SequenceEqual(other.Parts) && layout.SequenceEqual(other.Layout);
        bool changed=!Matches(scene,estate);
        double rate=focus?1.24:1;
        trainRate=rate*(route==1?1.3:1);airRate=rate*(route==2?1.3:1);motorRate=rate*(route==0?1.2:1);
        if(changed)
        {
            ClearResident();
            if(Bench!=null && map.At(Bench.X,Bench.Z)!=Bench)Bench=null;
            sky.Configure(night);
            if(!Matches(groundCache,estate.BaseView()))groundCache=null;
            tags.Clear();
            if(!estate.Manor || estate.Sky || scene?.Night!=night || scene?.Full!=preview || scene.Map!=map)Array.Clear(roomKits);
            scene=Matches(shared,estate)?shared!:Matches(groundCache,estate)?groundCache!:
                estate.Room>=0 && Matches(roomKits[estate.Room],estate)?roomKits[estate.Room]!:
                new CityScene((int[])levels.Clone(),(int[])parts.Clone(),preview,night,layout,map,estate,groundCache,roomKits);
            if(estate.Room>=0)roomKits[estate.Room]=scene;
            if(scene.GroundScene!=null)groundCache=scene.GroundScene;
            if(!estate.Inside && !estate.HasDecks)groundCache=scene;
            marks.InvalidateVisual();
            scene.Position(elapsed,gear,train,air);
            district.Content=scene.Root;
            if(View==3 && levels[5]==0 || View==2 && levels[3]==0)SetView(0);
            frame.Restart();
        }
        if(selected<0 || !map.Founded && !estate.Shared){selection=-1;highlight.Content=null;}
        else if(selected>=100)
        {
            if(selected!=selection || changed)Halo(selected);
            selection=selected;
        }
        else if(selected!=selection || changed)
        {
            selection=selected;
            var border=new MeshKit(-1);
            border.Origin=CityMap.Plots[layout[selected]];
            var radius=new[]{2.12,1.72,2.1,1.41,1.95,1.92}[layout[selected]];
            for(int a=0;a<48;a++)
            {
                var angle=a*Math.Tau/48;
                border.Box(radius*Math.Cos(angle),.122,radius*Math.Sin(angle),a%6==0?.22:.075,.048,radius*.095,
                    a%6==0?"!#FFF9D1":"!#FFB747",-angle*180/Math.PI);
            }
            // 选中光圈不参与拾取，切换地标时也不保留旧材质。
            border.Seal(scene!,false);
            border.Root.Freeze();highlight.Content=border.Root;
            if(View==4)Inspect(selected);
        }
        PositionCamera();CheckClock();
    }

    public void SetView(int mode,bool groundOnly=false)
    {
        if(scene?.Estate is {} e && (e.Sky || e.Manor))
        {
            FrameEstate(mode==1);return;
        }
        fitting=false;
        Bench=null;
        ShowCityDecks=!groundOnly && mode is 5 or 6;
        View=mode;target=new(0,mode==1?0:.6,0);zoom=1;
        pitch=mode==1?1.49:mode==5?.69:mode==6?1.16:.485;yaw=mode is 1 or 6?0:DefaultAngle;
        if(mode==5)zoom=BaseDistance/Math.Max(136,60*Aspect);
        if(mode==6)
        {
            // 全图略微倾斜，能看清站台下的塔身。窗口缩放时仍让地图留在镜头内。
            target.Z=-1.8;fitWidth=224;fitHeight=162;fitting=true;
        }
        if(mode==1)zoom=BaseDistance/Math.Max(44,31.6*Aspect);
        if(mode==4){Inspect(selection);return;}
        PositionCamera();ViewChanged?.Invoke();
    }
    public void Inspect(int index)
    {
        if(index is <0 or >=6)return;
        fitting=false;
        ShowCityDecks=false;
        Bench=null;
        View=4;
        int plot=scene?.Layout[index]??index;
        var p=CityMap.Plots[plot];
        double height=scene?.Levels[index]==0?.7:index==1?2.75:1.55;
        target=p+new Vector3D(0,height,0);
        yaw=plot switch{0=>-.56,2=>.67,4=>1.98,5=>-2.10,_=>.27};
        pitch=.42;zoom=index==1?2.15:2.65;
        PositionCamera();ViewChanged?.Invoke();
    }
    private int benchIndex;
    public Cell? Bench {get;private set;}
    public void VisitBench(Cell? lot=null)
    {
        if(scene==null || scene.Map.Buildings==0)return;
        fitting=false;
        ShowCityDecks=false;
        if(lot==null)
        {
            // 优先选用正在运转的工位，每次换一种机械。
            int[] kinds=[4,5,10,8,9,2,7,3,6];
            var benches=scene.Map.Cells.Where(c=>c.Kind>=2).GroupBy(c=>c.Kind)
                .OrderBy(g=>Array.IndexOf(kinds,g.Key))
                .Select(g=>g.OrderByDescending(c=>c.Level).ThenBy(c=>Math.Abs(c.X)+Math.Abs(c.Z)).First()).ToArray();
            lot=benches[benchIndex++%benches.Length];
        }
        Bench=lot;
        target=new(lot.CX,lot.Kind==10?2.9:lot.Kind is 4 or 5?2:1.33,lot.CZ);
        yaw=lot.Facing*Math.PI/2+.36;
        pitch=.56;zoom=BaseDistance/Math.Max(lot.Kind==10?21:16.5,8.2*Aspect);
        View=-1;PositionCamera();ViewChanged?.Invoke();
        Hint?.Invoke(MetroMap.Names[lot.Kind]+"  ·  "+lot.State);
    }
    private double Aspect=>Math.Clamp(ActualWidth/Math.Max(ActualHeight,1),.35,6);
    private double BaseDistance=>Math.Max(44,22.6*Aspect);
    private double Distance=>mini?37:BaseDistance/zoom;
    private void PositionCamera()
    {
        if(fitting)zoom=BaseDistance/Math.Max(fitWidth,fitHeight*Aspect);
        var offset=new Vector3D(Math.Sin(yaw)*Math.Cos(pitch),Math.Sin(pitch),Math.Cos(yaw)*Math.Cos(pitch));
        var aim=mini?new Point3D(-1.3,1.42,0):target;
        var eye=aim+offset*Distance;
        if(View is 2 or 3)
        {
            bool sky=View==3;
            double clock=sky?air:train;
            Point3D At(double t)=>sky?Transit.AirAt(t):Transit.TrainAt(t);
            var p=At(clock);
            var along=At(clock+.06)-p;
            if(along.Length>.00001)along.Normalize();
            var outer=new Vector3D(p.X,0,p.Z);
            if(outer.Length>0)outer.Normalize();
            double length=(sky?12:7)*Math.Max(1,Aspect*.62)/zoom;
            eye=p+(outer*.76-along*.79+new Vector3D(0,.54,0))*length;
            aim=p+along*(length*.12);
        }
        // 临水宅邸的取景轴越过旧港，近端航行的飞艇不应挡在窗前。
        camera.NearPlaneDistance=tracking?Math.Max(.025,Distance-residentSpot.Height*Cutaway):
            fitting && scene?.Estate is {Manor:true,Inside:false,Sky:false,Occupied:>0}
            ?Math.Max(.18,Distance-4.1):.18;
        camera.Position=eye;camera.LookDirection=aim-eye;camera.UpDirection=new(0,1,0);
        lens.InvalidateVisual();
        marks.InvalidateVisual();
    }
    public void Orbit(double x,double y)
    {
        if(tracking)
        {
            yaw+=x;pitch=Math.Clamp(pitch+y,.025,1.4);
            orbitOffset=Math.IEEERemainder(yaw-residentSpot.CameraYaw,Math.Tau);
            tiltOffset=pitch-residentSpot.Pitch;PositionCamera();return;
        }
        if(View is 2 or 3)SetView(0);
        yaw+=x;pitch=Math.Clamp(pitch+y,scene?.Estate.Shared==true?.035:.13,1.52);
        if(scene?.Estate is {Inside:true} estate)
        {
            if(estate.Shared)
            {
                yaw=Math.Clamp(yaw,-.92,.92);
                pitch=Math.Clamp(pitch,.035,estate.Section==-1?.47:1.5);
            }
            else yaw=Math.Clamp(yaw,.045,1.52);
        }
        if(View!=-1){View=-1;ViewChanged?.Invoke();}
        PositionCamera();
    }
    public void Magnify(double factor)
    {
        if(tracking)
        {
            framing=Math.Clamp(framing/factor,.45,2.6);FocusResident(false);return;
        }
        fitting=false;
        zoom=Math.Clamp(zoom*factor,View is 2 or 3?.55:scene?.Estate.Inside==true?.38:.055,View is 2 or 3?1.85:12);
        PositionCamera();
    }
    public int HitSite(Point p)=>HitModel(p,out _);
    private int HitModel(Point p,out Cell? lot)
    {
        lot=null;
        if(scene==null)return -1;
        if(scene.Estate.HasDecks || scene.Estate.Shared)
            foreach(var (box,id) in tags)if(box.Contains(p))return id;
        int found=-1;double distance=double.MaxValue;
        VisualTreeHelper.HitTest(viewport,null,r=>{
            if(r is RayMeshGeometry3DHitTestResult hit && hit.DistanceToRayOrigin<distance &&
                scene.Picks.TryGetValue(hit.ModelHit,out int id))
            {
                found=id;distance=hit.DistanceToRayOrigin;
            }
            return HitTestResultBehavior.Continue;
        },new PointHitTestParameters(p));
        if(found<0 && double.IsFinite(distance) && distance<double.MaxValue)
        {
            var (f,r,u,k)=Frame();
            if(k<=0)return found;
            var ray=f+r*((p.X-ActualWidth/2)/k)-u*((p.Y-ActualHeight/2)/k);
            ray.Normalize();
            var pos=camera.Position+ray*distance;
            if(scene.Map.At((int)Math.Round(pos.X/MetroMap.Span),(int)Math.Round(pos.Z/MetroMap.Span)) is {Kind:>=2} c)lot=c;
        }
        return found;
    }
    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        base.OnMouseDown(e);
        if(e.ChangedButton is not (MouseButton.Left or MouseButton.Middle or MouseButton.Right))return;
        Focus();origin=last=e.GetPosition(this);
        panning=!tracking && (e.ChangedButton!=MouseButton.Left || (Keyboard.Modifiers&ModifierKeys.Shift)!=0);
        dragging=false;CaptureMouse();e.Handled=true;
        if(tracking){if(e.ClickCount==2)FocusResident(true);return;}
        if(!panning && StartDrawing(origin))return;
        if(!panning && e.ClickCount==2)
        {
            int i=HitModel(origin,out var lot);
            ReleaseMouseCapture();
            if(i>=0)
            {
                if(scene!.Estate.Shared && i is >=400 and <406){Picked?.Invoke(700+i-400);return;}
                Picked?.Invoke(i);
                if(i<6 && !scene.Estate.Manor)Inspect(i);
                else if(i is >=100 and <200 or >=500 and <506)InspectEstate(i);
            }
            else if(lot!=null && !scene!.Estate.Manor)VisitBench(lot);
        }
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if(!IsMouseCaptured){if(Planning)ShowLot(e.GetPosition(this));return;}
        var point=e.GetPosition(this);
        if(paintStart!=null){ShowLot(point);return;}
        if(!dragging && (point-origin).Length<4)return;
        dragging=true;
        var d=point-last;last=point;
        if(panning)
        {
            Cursor=Cursors.SizeAll;
            if(View is 2 or 3)SetView(0);
            double step=Distance*.78/Math.Max(1,ActualWidth);
            Pan(d.X*step,d.Y*step/Math.Max(.3,Math.Sin(pitch)));
            if(View!=-1){View=-1;ViewChanged?.Invoke();}
            PositionCamera();
        }
        else Orbit(-d.X*.008,d.Y*.007);
    }
    protected override void OnMouseUp(MouseButtonEventArgs e)
    {
        base.OnMouseUp(e);
        if(!IsMouseCaptured)return;
        if(paintStart!=null){FinishDrawing(e.GetPosition(this));e.Handled=true;return;}
        bool pick=!dragging&&!panning;
        ReleaseMouseCapture();e.Handled=true;
        if(!tracking && pick && HitSite(e.GetPosition(this)) is >=0 and var i)Picked?.Invoke(i);
    }
    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        var cursor=e.GetPosition(this);
        var p=Ground(cursor);
        Magnify(Math.Pow(1.14,e.Delta/120.0));
        if(!tracking && View is not (2 or 3) && p is {} from && Ground(cursor) is {} to)
        {
            target+=from-to;ClampTarget();PositionCamera();
        }
        e.Handled=true;
    }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if(tracking && e.Key is Key.Home or Key.F or Key.W or Key.A or Key.S or Key.D)
        {
            if(e.Key is Key.Home or Key.F)FocusResident(true);
            else if(e.Key is Key.W or Key.S)Magnify(e.Key==Key.W?1.2:1/1.2);
            else Orbit(e.Key==Key.A?-.16:.16,0);
            e.Handled=true;return;
        }
        switch(e.Key)
        {
            case Key.Escape when paintStart!=null:CancelDrawing();break;
            case Key.R:RotatePlan?.Invoke();break;
            case Key.W:Pan(0,-Distance*.045);break;
            case Key.S:Pan(0,Distance*.045);break;
            case Key.A:Pan(Distance*.045,0);break;
            case Key.D:Pan(-Distance*.045,0);break;
            case Key.Q:Orbit(-.16,0);break;
            case Key.E:Orbit(.16,0);break;
            case Key.F:SetView(5);break;
            case Key.Left:Orbit(-.16,0);break;
            case Key.Right:Orbit(.16,0);break;
            case Key.Up:Orbit(0,.10);break;
            case Key.Down:Orbit(0,-.10);break;
            case Key.Add:case Key.OemPlus:Magnify(1.2);break;
            case Key.Subtract:case Key.OemMinus:Magnify(1/1.2);break;
            case Key.Home:case Key.Escape:SetView(0);break;
            case Key.Space:PauseMotion();break;
            default:base.OnKeyDown(e);return;
        }
        e.Handled=true;
    }
}
