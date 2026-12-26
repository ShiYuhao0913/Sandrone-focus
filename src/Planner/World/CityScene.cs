using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Atelier;

internal static class CityMap
{
    public static readonly Point3D[] Plots=[new(-4.45,0,1.7),new(0,0,-.55),new(3.95,0,2.1),new(0,0,4.95),new(3.9,0,-2.55),new(-4.65,0,-2.55)];
    public static readonly string[] Places=["齿轮工坊","报时钟楼","玻璃温室","环城车站","天文台","飞空港"];
}

internal sealed partial class CityScene
{
    public int[] Levels {get;}
    public int[] Parts {get;}
    public int[] Layout {get;}
    public MetroMap Map {get;}
    public bool CityBuilt=>Map.Founded;
    public bool Detail=>Map.Buildings<=100;
    public bool Full {get;}
    public bool Night {get;}
    public double Time {get;private set;}
    public double GearTime {get;private set;}
    public double TrainTime {get;private set;}
    public double AirTime {get;private set;}
    public string Lamp=>Night?"!#FFD975":"!#FFF1BC";
    public Model3DGroup Root {get;}=new();
    public Dictionary<Model3D,int> Picks {get;}=[];
    private readonly List<MeshKit> batches=[];
    private readonly Dictionary<string,Material> colors=[];
    private readonly List<Action> motions=[];
    private readonly HashSet<MeshKit> movable=[];
    public int TriangleCount {get;private set;}
    public int MovingParts=>motions.Count+(GroundScene?.MovingParts??0)+suites.Sum(s=>s.MovingParts);
    public EstateView Estate {get;}
    public CityScene? GroundScene {get;}
    public CityScene(int[] levels,int[] parts,bool full,bool night,int[]? layout=null,MetroMap? map=null,
        EstateView? estate=null,CityScene? ground=null,CityScene?[]? kits=null)
    {
        Levels=levels;Parts=parts;Full=full;Night=night;
        Map=map??new MetroMap([],0,levels[0]>0);
        Layout=layout==null?[0,1,2,3,4,5]:(int[])layout.Clone();
        Estate=estate??EstateView.Ground;
        if(Estate.HasDecks && !Estate.Solo)
        {
            // 换层、剖切时复用整个地面城区及其静态阴影。
            GroundScene=ground??new CityScene(levels,parts,full,night,layout,Map,Estate.BaseView());
            Root.Children.Add(GroundScene.Root);
            TriangleCount=GroundScene.TriangleCount;
            foreach(var pick in GroundScene.Picks)Picks.Add(pick.Key,pick.Value);
        }
        if(GroundScene==null)
        {
            Root.Children.Add(new AmbientLight(Rgb(night?"#263357":"#687990")));
            Root.Children.Add(new DirectionalLight(Rgb(night?"#997371":"#FFE1B3"),new Vector3D(.55,-1,-.4)));
            Root.Children.Add(new DirectionalLight(Rgb(night?"#4884A6":"#689BAF"),new Vector3D(-.8,-.5,.8)));
        }
        if(Estate.Inside || Estate.HasDecks)
        {
            if(Estate.Shared)BuildInterior(kits);
            else if(Estate.Inside)Residence.Build(this,Estate.Room,Estate.Items);
            else Strata.Build(this);
            foreach(var batch in batches)
            {
                TriangleCount+=batch.Seal(this);
                if(!movable.Contains(batch))batch.Root.Freeze();
                Root.Children.Add(batch.Root);
            }
            if(Estate.Room>=0)Residence.Shadows(this);
            batches.Clear();movable.Clear();return;
        }
        Valley.Build(this);
        Island.Build(this);
        Borough.Build(this);
        Streets.Build(this);
        int firstPlot=batches.Count;
        if(CityBuilt)Monuments.Build(this);
        int firstVehicle=batches.Count;
        Transit.Build(this);
        var shadow=new WorkshopLight(night);
        for(int n=0;n<batches.Count;n++)
        {
            var m=batches[n];
            TriangleCount+=m.Seal(this);
            if(!movable.Contains(m))
            {
                m.Root.Freeze();
                if(n<firstPlot || n<firstVehicle && (m.Site is <0 or >=6 || Layout[m.Site]==m.Site))shadow.Add(m);
            }
            if(n>=firstPlot && n<firstVehicle && m.Site is >=0 and <6 && Layout[m.Site]!=m.Site)
            {
                // 先在楼体本地驱动机械，再把整座建筑连同运动轴一起移到新地基。
                var old=CityMap.Plots[m.Site];var next=CityMap.Plots[Layout[m.Site]];
                double[] radii=[1.97,1.5,1.88,1.35,1.73,1.69];
                double factor=Math.Min(1,radii[Layout[m.Site]]/radii[m.Site]);
                var transform=Matrix3D.Identity;
                transform.ScaleAt(new Vector3D(factor,factor,factor),old);
                transform.Translate(next-old);
                var lot=new Model3DGroup{Transform=new MatrixTransform3D(transform)};
                lot.Children.Add(m.Root);Root.Children.Add(lot);
            }
            else Root.Children.Add(m.Root);
        }
        batches.Clear();movable.Clear();
        shadow.Install(this);
    }
    private static Color Rgb(string color)=>(Color)ColorConverter.ConvertFromString(color);
    internal Material Paint(string code)
    {
        if(colors.TryGetValue(code,out var material))return material;
        bool emit=code.StartsWith('!');
        var rgb=Rgb(emit?code[1..]:code);
        var brush=new SolidColorBrush(rgb);
        if(emit)
        {
            var group=new MaterialGroup();
            group.Children.Add(new DiffuseMaterial(Brushes.Black));
            group.Children.Add(new EmissiveMaterial(brush));
            material=group;
        }
        else if(rgb.R>150 && rgb.G>85 && rgb.R>rgb.B*1.55)
        {
            var group=new MaterialGroup();
            group.Children.Add(new DiffuseMaterial(brush));
            group.Children.Add(new SpecularMaterial(new SolidColorBrush(Rgb("#513926")),25));
            material=group;
        }
        else material=new DiffuseMaterial(brush);
        material.Freeze();colors[code]=material;return material;
    }
    public MeshKit Batch(int site=-1)
    {
        var m=new MeshKit(site);batches.Add(m);return m;
    }
    public void Spin(MeshKit m,Point3D pivot,int axis,double degreesPerSecond,double initial=0)
    {
        var turn=new AxisAngleRotation3D(MeshKit.Axis(axis),initial);
        m.Root.Transform=new RotateTransform3D(turn,pivot);
        movable.Add(m);
        motions.Add(()=>turn.Angle=initial+GearTime*degreesPerSecond%360);
    }
    public void Move(MeshKit m,Func<CityScene,Transform3D> update)
    {
        movable.Add(m);motions.Add(()=>m.Root.Transform=update(this));
    }
    public void Position(double time,double gear,double train,double air)
    {
        GroundScene?.Position(time,gear,train,air);
        foreach(var room in suites)room.Position(time,gear,train,air);
        Time=time;GearTime=gear;TrainTime=train;AirTime=air;
        foreach(var motion in motions)motion();
    }
}
