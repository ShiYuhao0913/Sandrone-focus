using System.Windows.Media.Media3D;
using static System.Math;

namespace Atelier;

// 两个升降圆台决定实际线路。车站、轴距、车门和步行距离统一以乘客身高为单位。
internal static partial class RailJourney
{
    private const double H=.68,PlatformZ=2.32,Gate=.748,Wheel=.165;
    private const double Open=1.18,Board=3.6,Close=1.35;
    private static readonly int[] Sides=[-1,1];

    // 加速、匀速、制动三段共用一条距离曲线。短线没有匀速段，长线有最高速度。
    private sealed class Run(double length,int direction)
    {
        private const double Acceleration=2.1;
        private readonly double ramp=Min(2.35,Sqrt(length/Acceleration));
        public double Duration=>ramp+length/(Acceleration*ramp);
        public double Distance(double time)
        {
            double t=Clamp(time,0,Duration);
            double travel=t<ramp?Acceleration*t*t/2:
                t<=Duration-ramp?Acceleration*ramp*(t-ramp/2):length-Acceleration*Pow(Duration-t,2)/2;
            return direction>0?travel:length-travel;
        }
    }

    public static void Append(TravelPath path,ResidentSpot a,ResidentSpot b)
    {
        var along=b.Feet-a.Feet;
        double length=along.Length/H;
        if(length<.001)
        {
            path.Add("wait","在同站换乘",.68,t=>TravelPath.Mix(a,b,TravelPath.Ease(t)));
            return;
        }
        along.Normalize();
        var side=Vector3D.CrossProduct(along,MeshKit.Axis(1));
        // 往返共享同一组轨道。月台朝外，从敞开的观景窗望向城心。
        double radial=Vector3D.DotProduct(side,(Vector3D)a.Feet+(Vector3D)b.Feet);
        int direction=Abs(radial)<1e-6?(along.X>0 || along.X==0 && along.Z>0?1:-1):Sign(radial);
        along*=direction;side*=direction;
        double yaw=Atan2(side.X,side.Z),degrees=yaw*180/PI;
        bool footbridge=length*H<2.35;
        var origin=(direction>0?a:b).Feet-side*(footbridge?0:PlatformZ*H);
        var transform=Matrix3D.Identity;
        transform.Scale(new(H,H,H));
        transform.Rotate(new Quaternion(MeshKit.Axis(1),degrees));
        transform.Translate((Vector3D)origin);
        var run=new Run(length,direction);
        double start=path.Duration;
        double departure=start+Open+Board+Close,arrival=departure+run.Duration;
        Model3DGroup? mounted=null;
        Train? train=null;
        path.OnFrame((scene,extra,time)=>{
            if(mounted!=extra)
            {
                var root=new Model3DGroup{Transform=new MatrixTransform3D(transform)};
                var platform=new MeshKit(-1);
                if(footbridge)Gallery(platform,length);
                else
                {
                    Viaduct(platform,length,scene.Lamp);
                    train=new Train(scene,root,direction);
                }
                Attach(scene,root,platform);
                extra.Children.Add(root);mounted=extra;
            }
            if(train==null)return;
            double Slide(double t)=>TravelPath.Ease(Clamp(t/.86,0,1));
            double open=Slide(time-start)-Slide(time-start-Open-Board)+Slide(time-arrival)-Slide(time-arrival-Open-Board);
            // 发车前打开车顶，刹停后再合拢。镜头从敞开的天窗俯看城内，不穿过顶棚。
            double skylight=Slide(time-departure+.86)-Slide(time-arrival);
            train.Position(run.Distance(time-departure),open,skylight);
        });

        void Turn(string phase,string label,double seconds,ResidentSpot from,ResidentSpot to)=>
            path.Add(phase,label,seconds,t=>t==1?to:TravelPath.Mix(from,to,TravelPath.Ease(t)));
        void Walk(string phase,string label,double seconds,ResidentSpot from,ResidentSpot to)=>
            path.Add(phase,label,seconds,t=>t==1?to:TravelPath.Mix(from,to,t),true);
        if(footbridge)
        {
            var near=new ResidentSpot(a.Feet,H,degrees+direction*90,yaw-.36*direction,.3,H*4.4);
            var far=near with{Feet=b.Feet};
            Turn("wait","转向连廊",1.2,a,near);
            Walk("walk","穿过换乘连廊",length/.65,near,far);
            Turn("wait","抵达对侧升降台",1.2,far,b);
            return;
        }

        Point3D Cabin(double t)=>origin+along*(H*run.Distance(t));
        var platformA=new ResidentSpot(a.Feet,H,degrees+180,yaw+.62*direction,.24,H*4.4);
        var inside=platformA with{Feet=Cabin(0),CameraYaw=yaw+.35*direction,Pitch=.18,Width=H*4.1};
        var moving=inside with{Facing=degrees+direction*27,CameraYaw=yaw+.23*direction,Pitch=.23,Width=H*6.4};
        var stopped=moving with{Feet=Cabin(run.Duration),CameraYaw=yaw-.24*direction};
        var outwards=inside with{Feet=stopped.Feet,Facing=degrees,CameraYaw=yaw-.32*direction};
        var platformB=outwards with{Feet=b.Feet,CameraYaw=yaw-.6*direction,Pitch=.24,Width=H*4.4};
        Turn("wait","等候列车开门",Open,a,platformA);
        Walk("board","走进观景车厢",Board,platformA,inside);
        Turn("board","车门合拢，准备出发",Close,inside,moving);
        path.Add("train","乘坐云轨列车",run.Duration,t=>{
            double pan=TravelPath.Ease(t);
            var view=TravelPath.Mix(moving,stopped,pan);
            double overlook=Pow(Sin(PI*t),2);
            return view with{Feet=Cabin(run.Duration*t),Width=view.Width+3.12*H*overlook,Pitch=view.Pitch+.69*overlook};
        });
        Turn("board","列车到站，等候开门",Open,stopped,outwards);
        Walk("board","步出车厢",Board,outwards,platformB);
        Turn("wait","转乘升降台",Close,platformB,b);
    }

    private static void Attach(CityScene scene,Model3DGroup parent,MeshKit part,Transform3D? transform=null)
    {
        part.Seal(scene,false);
        if(transform==null)part.Root.Freeze();
        else part.Root.Transform=transform;
        parent.Children.Add(part.Root);
    }
}
