using System.Windows.Media.Media3D;

namespace Atelier;

internal static partial class Streets
{
    private sealed class Loop
    {
        private readonly List<Point3D> path=[];
        public IReadOnlyList<Point3D> Points=>path;
        private readonly List<double> distance=[];
        private const double Dwell=1.82;
        private readonly List<double> signals=[];
        public int Count;
        public int Stops=>signals.Count;
        public double Length=>distance.Count==0?0:distance[^1];
        public double Cycle=>Length+Stops*Dwell;
        public void Signal(double position)=>signals.Add(position+signals.Count*Dwell);
        // 到站时给乘客留下换乘时间。同向路段的车流共用信号，后车不会追入停车中的电车。
        private double RunningDistance(double advance)
        {
            double t=advance%Cycle;
            int i=signals.BinarySearch(t);
            if(i<0)i=~i;
            return i==0?t:Math.Max(signals[i-1]-(i-1)*Dwell,t-i*Dwell);
        }
        public void Add(Point3D p)
        {
            double span=path.Count==0?0:(p-path[^1]).Length;
            if(path.Count>0 && span<.0001)return;
            distance.Add(Length+span);path.Add(p);
        }
        private Point3D Point(double travel)
        {
            double d=travel%Length;
            if(d<0)d+=Length;
            var i=distance.BinarySearch(d);
            if(i>=0)return path[i];
            i=~i;
            if(i==0 || i>=path.Count)return path[0];
            return path[i-1]+(path[i]-path[i-1])*((d-distance[i-1])/(distance[i]-distance[i-1]));
        }
        public Transform3D Frame(double advance,double wheelBase)
        {
            double travel=RunningDistance(advance);
            var here=Point(travel);
            // 车头方向取前后轮轨迹的弦，坡面和弯道不依赖逐帧插值。
            var fore=Point(travel+wheelBase);var aft=Point(travel-wheelBase);
            var front=fore-aft;
            here.Y=Math.Max(here.Y,(fore.Y+aft.Y)*.5);
            if(front.LengthSquared<1e-9)front=new Vector3D(1,0,0);
            front.Normalize();
            var side=new Vector3D(-front.Z,0,front.X);
            side.Normalize();
            var top=Vector3D.CrossProduct(side,front);
            return new MatrixTransform3D(new Matrix3D(
                front.X,front.Y,front.Z,0,top.X,top.Y,top.Z,0,side.X,side.Y,side.Z,0,
                here.X,here.Y+.052,here.Z,1));
        }
    }

    // 每个路口对进出车道做一一映射，所有有向道路恰好出现一次。
    // 无出口时掉头，丁字口依次绕行，十字路口按街区划分直行或转弯。
    private static int Exit(int mask,int entry,Cell c)
    {
        if(mask==15 && ((c.X/4+c.Z/4)&1)==0)return (entry+2)%4;
        for(int step=1;step<=4;step++)
        {
            int d=(entry+step)%4;
            if((mask&(1<<d))!=0)return d;
        }
        return entry;
    }
    private static void Bend(Loop path,Cell c,int entry,int exit)
    {
        var y=Height(c);
        double w=Width(c);
        var start=At(c,entry,w,-Lane,y);
        var end=At(c,exit,w,Lane,y);
        path.Add(start);
        if(entry==exit)
        {
            for(int i=0;i<=10;i++)
            {
                double a=i*Math.PI/10;
                path.Add(At(c,entry,-Lane*Math.Sin(a),-Lane*Math.Cos(a),y));
            }
        }
        else if((entry+2)%4!=exit)
        {
            var control=At(c,entry,0,-Lane,y)+(At(c,exit,0,Lane,y)-new Point3D(c.CX,y,c.CZ));
            for(int i=1;i<7;i++)
            {
                double u=i/7d;
                var p=start+u*(control-start);
                var q=control+u*(end-control);
                path.Add(p+u*(q-p));
            }
        }
        path.Add(end);
    }
    private static List<Loop> Network(MetroMap map,Dictionary<Cell,int> links)
    {
        var result=new List<Loop>();
        var used=new HashSet<(Cell,int)>();
        foreach(var (root,mask) in links)
            for(int i=0;i<4;i++)
            {
                if((mask&(1<<i))==0 || used.Contains((root,i)))continue;
                var c=root;
                int entry=i;
                var route=new Loop();
                while(used.Add((c,entry)))
                {
                    var d=Exit(links[c],entry,c);
                    if(map.Neighbour(c,d) is not {} next || !links.ContainsKey(next))break;
                    double before=route.Length;
                    Bend(route,c,entry,d);
                    if(WorkingStop(map,c))route.Signal((before+route.Length)*.5);
                    if(next.Gate)route.Add(At(c,d,Lip(c,next),Lane,Height(c)));
                    if(c.Gate)route.Add(At(c,d,Span-Lip(next,c),Lane,Height(next)));
                    entry=(d+2)%4;
                    route.Add(At(next,entry,Width(next),-Lane,Height(next)));
                    c=next;
                }
                if(c==root && entry==i && route.Length>2)result.Add(route);
            }
        return result;
    }

    private static void Traffic(CityScene s,Dictionary<Cell,int> links)
    {
        if(links.Count==0)return;
        var routes=Network(s.Map,links);
        if(routes.Count==0)return;
        var stops=s.Map.Cells.Count(c=>c.Kind==7 && c.Operating);
        int fleet=Math.Min(44,1+links.Count/5+Math.Min(8,stops)+s.Map.Population/100);
        // 优先保障电车站开出的接驳班次，再按线路里程配车。
        for(int i=0;i<fleet;i++)
        {
            var route=routes.Where(r=>r.Length/(r.Count+1)>3.8)
                .MaxBy(r=>r.Length/(r.Count+1)+(r.Stops>0 && r.Count==0?10000:0));
            if(route==null)break;
            route.Count++;
        }
        var rng=new Random(5161);
        int index=0;
        foreach(var route in routes.Where(r=>r.Count>0))
        {
            double step=route.Cycle/route.Count;
            double offset=step*(.28+rng.NextDouble()*.47);
            double speed=1.75+rng.NextDouble()*.71;
            for(int i=0;i<route.Count;i++)
            {
                var car=s.Batch();
                double phase=offset+step*i;
                bool tram=i==0 && route.Stops>0;
                Vehicle(car,s,index++,tram);
                s.Move(car,t=>route.Frame(t.GearTime*speed+phase,tram?.304:.201));
            }
        }
        Promenade(s,links,rng);
    }

    private static void Promenade(CityScene s,Dictionary<Cell,int> links,Random rng)
    {
        var walks=new List<(Cell start,int dir,int side)>();
        foreach(var (c,mask) in links)
        {
            if(c.Water || c.Gate || WorkingStop(s.Map,c))continue;
            for(int i=0;i<2;i++)
            {
                if((mask&(1<<i))==0 || s.Map.Neighbour(c,i) is not {Kind:1,Water:false} next ||
                    WorkingStop(s.Map,next))continue;
                foreach(int side in Sides)
                {
                    int verge=(i+4-side)%4;
                    if(Has(c,verge) || Has(next,verge))continue;
                    if(s.Map.Neighbour(c,verge) is {Operating:true} || s.Map.Neighbour(next,verge) is {Operating:true})
                        walks.Add((c,i,side));
                }
            }
        }
        int people=Math.Min(s.Detail?22:16,Math.Max(s.Map.Population/23,s.Map.Jobs/25));
        foreach(var (start,dir,side) in walks.OrderBy(_=>rng.Next()).Take(people))
        {
            var doll=s.Batch();Automaton(doll,s,side);
            double phase=rng.NextDouble()*2,pace=.132+rng.NextDouble()*.078;
            double angle=dir==1?0:-90;
            s.Move(doll,t=>{
                double p=(phase+pace*t.GearTime)%2;
                var pt=At(start,dir,.216+(Span-.432)*(1-Math.Abs(p-1)),side*.778,
                    Height(start)+.036+.017*Math.Abs(Math.Sin(13*p)));
                var mat=Matrix3D.Identity;
                mat.Rotate(new Quaternion(new Vector3D(0,1,0),p>=1?angle+180:angle));
                mat.Translate((Vector3D)pt);
                return new MatrixTransform3D(mat);
            });
        }
    }
}
