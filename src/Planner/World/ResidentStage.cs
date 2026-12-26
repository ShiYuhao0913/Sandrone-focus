using System.Windows.Media.Media3D;

namespace Atelier;

// 人物只挂在当前视口，不把可动模型、道具或命中区域写入共享的城市网格。
internal sealed partial class CityViewport
{
    private readonly ModelVisual3D residentVisual=new();
    private readonly MatrixTransform3D placement=new();
    private bool tracking;
    private double framing=1,actTime;
    private ResidentSpot residentSpot;
    private ResidentProps? residentProps;
    private WorkshopActor? model;
    private ResidentVisit? sleepingVisit;
    internal ResidentVisit? Resident {get;private set;}
    internal bool HasActor=>model!=null && residentVisual.Content!=null;
    private void ClearResident()
    {
        RemoveTransit();
        residentVisual.Content=null;
        Resident=null;model=null;residentProps=null;tracking=false;
    }
    internal void ReleaseMeshes()
    {
        sleepingVisit=tracking && CurrentStep==null?Resident:null;
        ClearResident();
        district.Content=highlight.Content=null;
        scene=groundCache=null;
        tags.Clear();Array.Clear(roomKits);CheckClock();
    }
    internal void ReleaseFollowScene()
    {
        ReleaseMeshes();
        sleepingVisit=null;framing=1;orbitOffset=tiltOffset=0;
    }
    internal void ShowResident(ResidentVisit? visit,WorkshopActor? actor,bool follow)
    {
        bool arrived=CurrentStep!=null;
        if(arrived)ClearResident();
        if(scene==null || visit==null || !Locate(visit,out var spot))
        {
            if(Resident!=null)ClearResident();
            return;
        }
        if(Resident==visit && model==actor && tracking==follow && spot==residentSpot)return;
        var previous=Resident??sleepingVisit;
        var same=previous?.Kind==visit.Kind && previous.Id==visit.Id && residentSpot==spot;
        sleepingVisit=null;
        if(!viewport.Children.Contains(residentVisual))viewport.Children.Add(residentVisual);
        Resident=visit;model=actor;residentSpot=spot;tracking=follow;
        residentProps=new(scene,actor,visit.Action);
        residentVisual.Transform=placement;
        residentVisual.Content=residentProps.Root;
        actTime=0;
        AnimateResident(0);
        if(follow && arrived)
        {
            yaw=spot.CameraYaw+orbitOffset;
            pitch=Math.Clamp(spot.Pitch+tiltOffset,.025,1.4);
        }
        if(follow)FocusResident(!same && !arrived,framing);
    }
    private bool Locate(ResidentVisit visit,out ResidentSpot point)
    {
        var view=scene!.Estate;
        int id=visit.Id;
        point=default;
        if(visit.Kind=="room")
        {
            if(view.Room==id)point=ResidentSpots.Room(id,view.Items,visit.FurnitureSlot);
            else
            {
                int slot=view.SlotOf(id);
                if(!view.Shared || slot<0 || !view.VisibleRoom(slot))return false;
                point=ResidentSpots.Room(id,view.Suite(id).Items,visit.FurnitureSlot);
                // 东翼在整栋剖面中沿 X 镜像。人物只改变位置和朝向，保留左右手。
                point=TravelPath.InWing(point,slot);
            }
            return true;
        }
        if(view.Inside)return false;
        if(visit.Kind=="deck")
        {
            if(!view.HasDecks || view.Stage(id)<2 || !view.Visible(id/SpirePlan.Columns))return false;
            point=ResidentSpots.Deck(id);return true;
        }
        if(view.Solo)return false;
        if(visit.Kind=="lot")
        {
            if(ResidentRoutine.Lot(scene.Map,id) is not {} cell)return false;
            point=ResidentSpots.Lot(cell);return true;
        }
        point=visit.Kind=="camp"?ResidentSpots.Camp():ResidentSpots.Landmark(id,scene.Levels[id],scene.Layout[id]);
        return true;
    }
    private void AnimateResident(double delta)
    {
        if(Resident==null || residentProps==null)return;
        if(CurrentStep!=null)return;
        actTime+=delta;
        var h=residentSpot.Height;
        bool walk=Resident.Action=="walk";
        double travel=walk?Math.Sin(actTime*1.3)*(Resident.Kind switch{"deck"=>.13,"room"=>.07,_=>.04}):0;
        var pose=Matrix3D.Identity;
        pose.Rotate(new Quaternion(new Vector3D(0,1,0),residentSpot.Facing+(walk?Math.Cos(actTime*1.3)*63:0)));
        pose.Scale(new Vector3D(h,h,h));
        double angle=residentSpot.Facing*Math.PI/180;
        var offset=new Vector3D(Math.Cos(angle)*h*travel,0,-Math.Sin(angle)*h*travel);
        pose.Translate((Vector3D)residentSpot.Feet+offset);
        if(placement.Matrix!=pose)placement.Matrix=pose;
        model?.Pose(Resident.Action,actTime);
        residentProps.Move(actTime,model);
        if(tracking && walk)
        {
            target.X=residentSpot.Feet.X+offset.X;target.Z=residentSpot.Feet.Z+offset.Z;PositionCamera();
        }
    }
    internal void FocusResident(bool reset,double scale=1)
    {
        if(!tracking)return;
        if(reset)orbitOffset=tiltOffset=0;
        var spot=residentSpot;
        if(reset)framing=scale;
        double centre=framing<.88?.52+(.88-framing)*.41:.52;
        var aim=spot.Feet+new Vector3D(0,spot.Height*centre,0);
        Aim(aim,reset?spot.CameraYaw:yaw,reset?spot.Pitch:pitch,
            spot.Width*framing,spot.Height*2.05*framing);
    }
}
