using System.Windows;

namespace Atelier;

internal sealed partial class Residence
{
    // 材质网格在切到整栋视图后才创建。按与建模共用的中心及转角，提前保留家具和活动部件的扫掠范围。
    private readonly record struct Obstacle(double X,double Z,double W,double D,double Radius,double Cos,double Sin)
    {
        public double Gap(Point p)
        {
            double dx=p.X-X,dz=p.Y-Z;
            double x=Math.Max(0,Math.Abs(dx*Cos-dz*Sin)-W),z=Math.Max(0,Math.Abs(dx*Sin+dz*Cos)-D);
            return Math.Sqrt(x*x+z*z)-Radius;
        }
    }
    private static List<Obstacle> Obstacles(int room,int[] items)
    {
        var blocked=new List<Obstacle>(10);
        void Keep(int i,double w,double d,double radius=0,double x=0,double z=0)
        {
            if(items[i]==0)return;
            var center=Spot(room,i);
            double angle=Angles[i]*Math.PI/180,c=Math.Cos(angle),s=Math.Sin(angle);
            blocked.Add(new(center.X+x*c+z*s,center.Z+z*c-x*s,w/2,d/2,radius,c,s));
        }
        void Disc(int i,double radius,double x=0,double z=0)=>Keep(i,0,0,radius,x,z);
        switch(room)
        {
            case 0:
                Keep(0,2.42,3.08);
                foreach(int a in Sides)foreach(int b in Sides)
                    Disc(0,items[0]==3?.258:.12,a*1.169,b*1.466);
                break;
            case 1:
                Keep(0,2.8,1.88);
                if(items[0]==3)Disc(0,.39,0,1.4);
                break;
            case 2:Disc(0,1.36);break;
            case 3:
                Keep(0,2.08,2.58,0,0,-.08);
                if(items[0]==3)Keep(0,1.13,.56,0,0,1.71);
                break;
            case 4:
                Disc(0,1.31);
                if(items[0]>=2)foreach(int side in Sides)Keep(0,.88,.82,0,side*1.68);
                break;
            default:
                Disc(0,1.4);
                Keep(0,3.03,.14);
                break;
        }
        Keep(1,2.42,1.36);
        Keep(2,2.36,1.22);
        Disc(3,room==4?1.08:.95);
        if(room==5)Disc(3,.17,-.82,.74);
        Keep(4,room==5?1.46:2.51,room==1?1.5:1.4);
        if(room==1)Disc(5,1.07);
        else if(room==2)Disc(5,.89);
        else Keep(5,room==5?2.03:1.78,room==4?1.1:1.39);
        foreach(int side in Sides)blocked.Add(new(CityScene.WingOffset-2.005,.833+side*1.187,0,0,.149,1,0));
        return blocked;
    }

    // 在单间坐标求解，再镜像到东翼。沿整条线段检查裙摆余量，斜走及去掉冗余拐点时也不能抄近穿过桌角。
    internal static List<Point> Route(int room,int[] items,Point from,Point to)
    {
        var blocked=Obstacles(room,items);
        const double step=.10;
        const int nx=89,nz=64;
        int size=nx*nz;
        int Index(Point p)=>(int)Math.Round((p.Y+3.1)/step)*nx+(int)Math.Round((p.X+4)/step);
        int start=Index(from),goal=Index(to);
        Point At(int i)=>i==start?from:i==goal?to:new(i%nx*step-4,i/nx*step-3.1);
        foreach(double clearance in new[]{.55,.48,.44})
        {
            bool Clear(Point p)
            {
                foreach(var obstacle in blocked)if(obstacle.Gap(p)<clearance)return false;
                return true;
            }
            bool Visible(Point a,Point b)
            {
                int steps=(int)Math.Ceiling((b-a).Length/.045);
                for(int j=0;j<=steps;j++)if(!Clear(a+(b-a)*(j/(double)Math.Max(1,steps))))return false;
                return true;
            }
            if(!Clear(from)||!Clear(to))continue;
            if(Visible(from,to))return [from,to];
            var frontier=new PriorityQueue<int,double>();
            var cost=new double[size];
            var prior=new int[size];
            Array.Fill(cost,double.PositiveInfinity);
            frontier.Enqueue(start,0);
            cost[start]=0;
            while(frontier.TryDequeue(out int i,out double rank))
            {
                var a=At(i);
                if(rank>cost[i]+(to-a).Length+1e-6)continue;
                if(i==goal)
                {
                    var points=new List<Point>{to};
                    while(i!=start)
                    {
                        int prev=prior[i];
                        while(prev!=start && Visible(At(i),At(prior[prev])))prev=prior[prev];
                        points.Add(At(prev));
                        i=prev;
                    }
                    points.Reverse();
                    return points;
                }
                for(int u=-1;u<=1;u++)for(int v=-1;v<=1;v++)
                {
                    int next=i+u+nx*v;
                    if(i%nx+u<0 || i%nx+u>=nx || next<0 || next>=size || next==i)continue;
                    var b=At(next);
                    double distance=cost[i]+(b-a).Length;
                    if(distance>=cost[next] || !Visible(a,b))continue;
                    prior[next]=i;
                    cost[next]=distance;
                    frontier.Enqueue(next,distance+(to-b).Length);
                }
            }
        }
        throw new InvalidOperationException($"房间 {room} 缺少安全通路，需检查陈设位置。");
    }
}
