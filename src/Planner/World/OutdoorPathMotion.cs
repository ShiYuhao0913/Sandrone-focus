using System.Windows.Media.Media3D;
using static System.Math;

namespace Atelier;

internal static partial class OutdoorPath
{
    private static void Walk(TravelPath path,Landing landing,bool reverse)
    {
        var points=reverse?landing.Walk.Reverse().ToArray():landing.Walk;
        var distance=new double[points.Length];
        for(int i=1;i<points.Length;i++)
            distance[i]=distance[i-1]+(points[i].Feet-points[i-1].Feet).Length;
        double length=distance[^1];
        ResidentSpot Along(double s)
        {
            for(int i=1;i<points.Length;i++)
                if(s<distance[i])
                    return TravelPath.Mix(points[i-1],points[i],Max(0,s-distance[i-1])/(distance[i]-distance[i-1]));
            return points[^1];
        }

        ResidentSpot Step(double t)
        {
            var point=Along(t*length);
            // 取相邻两步的切向量，进出弯道逐渐转身。不要把相机转向绑在头部。
            double span=Min(length*.32,point.Height*.21);
            var tangent=Along(t*length+span).Feet-Along(t*length-span).Feet;
            return point with{Facing=Atan2(tangent.X,tangent.Z)*Degree};
        }
        void Face(ResidentSpot a,ResidentSpot b)
        {
            double angle=Abs(IEEERemainder(b.Facing-a.Facing,360));
            if(angle<.001)return;
            path.Add("wait",reverse?"辨认出口":"转向接驳口",.15+angle/224,t=>TravelPath.Mix(a,b,TravelPath.Ease(t)));
        }
        Face(points[0],Step(0));
        var name=landing.Name;
        var exit=points[^1]==Porch?Porch with{Facing=180}:points[^1];
        path.Add("walk",reverse?"沿"+name+"返回":"步行至"+name,
            Max(.71,length/(points[0].Height+points[^1].Height)*3.12),Step,true);
        Face(Step(1),exit);
        AttachWalkway(path,landing);
    }

    private static void Ride(TravelPath path,ResidentSpot[] course,double radius,bool reverse,bool hub)
    {
        var start=path.Duration;
        var stops=reverse?course.Reverse().ToArray():course;
        path.Add("wait",reverse?"升降台锁定，准备下降":"升降台锁定，准备上行",.69,_=>stops[0]);
        for(int i=1;i<stops.Length;i++)
        {
            var a=stops[i-1];var b=stops[i];
            double length=(b.Feet-a.Feet).Length;
            bool horizontal=Abs(a.Feet.Y-b.Feet.Y)<.001;
            string label=horizontal?"沿转接架横移，避让上层轨桥":reverse?"搭乘升降台下行":"搭乘升降台上行";
            double duration=horizontal?.81+length/2:1.13+length/5.25;
            path.Add("lift",label,duration,t=>TravelPath.Mix(a,b,TravelPath.Ease(t)));
        }
        path.Add("wait",hub && !reverse?"接入列车站台":"到层，踏板就位",.53,_=>stops[^1]);
        double finish=path.Duration;
        var metal=new Mechanism(course,radius,hub);
        path.OnFrame((scene,extra,seconds)=>{
            var position=path.At(Clamp(seconds,start,finish)).Spot.Feet;
            metal.Render(scene,extra,position);
        });
    }
}
