using System.Windows.Media.Media3D;

namespace Atelier;

internal sealed partial class CityViewport
{
    private readonly ModelVisual3D vehicles=new();
    private double orbitOffset,tiltOffset;
    internal event Action<double>? JourneyFrame;
    internal TravelPath.Position? CurrentStep {get;private set;}
    internal ResidentSpot CurrentSpot=>residentSpot;
    internal bool TransitVisible=>vehicles.Content!=null;
    private double Cutaway=>CurrentStep?.Leg.Phase switch
    {
        "train" or "board"=>2,
        "lift" when CurrentStep.Value.Path.Inside=>.46,
        _ when CurrentStep?.Path.Inside==true && Math.Abs(residentSpot.Feet.Z-.777)<.72 &&
            Math.Abs(Math.Abs(residentSpot.Feet.X)-2.005)<.88=>.44,
        _=>.76
    };

    private void RemoveTransit()
    {
        EndDoorway();
        CurrentStep=null;
        vehicles.Content=null;
    }

    // 在常规沙盘中只显示当前剖面可见的路程，不把二楼的行人画到一楼或单间里。
    internal void ShowJourney(ResidentTrip trip,TravelPath.Position position,WorkshopActor? actor,bool follow)
    {
        if(scene==null)return;
        if(!follow)
        {
            var v=scene.Estate;
            if(position.Path.Inside ? !v.Shared || v.Section!=EstateView.Whole :
                v.Inside || v.Solo || (trip.From.Kind=="deck" || trip.To.Kind=="deck") && !v.HasDecks)
            {
                ClearResident();return;
            }
        }
        if(CurrentStep?.Path!=position.Path || actor!=model || follow!=tracking)
        {
            EndDoorway();
            if(!viewport.Children.Contains(vehicles))viewport.Children.Add(vehicles);
            if(!viewport.Children.Contains(residentVisual))viewport.Children.Add(residentVisual);
            vehicles.Content=new Model3DGroup();
            Resident=trip.From;model=actor;tracking=follow;
            residentProps=new(scene,actor,"idle");
            residentVisual.Transform=placement;residentVisual.Content=residentProps.Root;
        }
        CurrentStep=position;
        position.Render(scene,(Model3DGroup)vehicles.Content);
        var spot=position.Spot;
        var pose=Matrix3D.Identity;
        pose.Rotate(new Quaternion(new(0,1,0),spot.Facing));
        pose.Scale(new(spot.Height,spot.Height,spot.Height));
        pose.Translate((Vector3D)spot.Feet);
        if(placement.Matrix!=pose)placement.Matrix=pose;
        model?.Pose(position.Leg.Walking?"walk":"idle",position.Leg.Walking?position.Stride:position.Seconds);
        residentProps!.Move(position.Seconds,model);

        if(!tracking){residentSpot=spot;return;}
        // 摄像机的角度在转弯前后做短窗平滑。脚点、车厢及地板都直接取同一帧，不能做滞后跟随。
        var a=position.Path.At(position.Seconds-.32).Spot;
        var b=position.Path.At(position.Seconds+.32).Spot;
        var cameraPose=TravelPath.Mix(spot,TravelPath.Mix(a,b,.5),.55);
        residentSpot=cameraPose with{Feet=spot.Feet,Height=spot.Height,Facing=spot.Facing};
        target=spot.Feet+new Vector3D(0,spot.Height*(.52+Math.Max(0,.88-framing)*.41),0);
        View=-1;Bench=null;fitting=true;
        yaw=residentSpot.CameraYaw+orbitOffset;
        pitch=Math.Clamp(residentSpot.Pitch+tiltOffset,.025,1.4);
        fitWidth=residentSpot.Width*framing;
        fitHeight=Math.Max(2.05*spot.Height,residentSpot.Width*.52)*framing;
        PositionCamera();
    }
}
