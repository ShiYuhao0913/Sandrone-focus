namespace Atelier;

internal partial class MainWindow
{
    private static void VerifyRoutes(Action<bool,string> check)
    {
        int[] levels=[3,3,3,3,3,3],layout=[0,1,2,3,4,5];
        var estate=EstateData.Exhibition();
        var map=MetroMap.Showcase(true);
        var visits=ResidentRoutine.Places(new DateTime(2026,12,10,15,0,0),levels,estate,map);
        var lab=visits.First(v=>v.Kind=="deck" && SpirePlan.Kind(v.Id)==5);
        var tea=visits.First(v=>v.Kind=="room" && v.Id==4);
        var count=0;
        ResidentTrip Verify(ResidentVisit from,ResidentVisit to)
        {
            var trip=new ResidentTrip(from,to,levels,layout,estate,map);
            if(trip.Duration is <=0 or >=600)throw new InvalidOperationException("行程超出时段 "+from.Place+" → "+to.Place);
            foreach(var part in trip.Paths)
            {
                ResidentSpot? previous=null;
                foreach(var leg in part.Legs)
                {
                    var start=leg.Sample(0);
                    if(previous is {} prior && ((start.Feet-prior.Feet).Length>.00001 || Math.Abs(start.Height-prior.Height)>.00001))
                        throw new InvalidOperationException($"接驳断点 {from.Place} → {to.Place} / {leg.Title} {prior.Feet} → {start.Feet}");
                    for(int n=0;n<=10;n++)
                    {
                        var p=leg.Sample(n*.1);
                        if(!double.IsFinite(p.Feet.X+p.Feet.Y+p.Feet.Z+p.Facing+p.CameraYaw+p.Pitch+p.Width) || !(p.Height>0))
                            throw new InvalidOperationException("非法路径坐标 "+leg.Title);
                        previous=p;
                    }
                }
            }
            if(trip.Paths.Count==2)
            {
                var inner=trip.Paths.Single(p=>p.Inside);
                var outer=trip.Paths.Single(p=>!p.Inside);
                bool leaving=from.Kind=="room";
                var inside=inner.At(leaving?inner.Duration:0).Spot;
                var outside=outer.At(leaving?0:outer.Duration).Spot;
                if((outside.Feet-OutdoorPath.Porch.Feet).Length>.001 || Math.Abs(inside.Width/inside.Height-outside.Width/outside.Height)>.001 ||
                    Math.Abs(Math.IEEERemainder(inside.Facing-outside.Facing,360))>.001)
                    throw new InvalidOperationException("门槛两侧的朝向或构图不一致");
            }
            count++;
            return trip;
        }
        foreach(var visit in visits)
        {
            var other=visit.Kind=="room"?lab:tea;
            Verify(visit,other);Verify(other,visit);
        }
        check(count==2*visits.Length,$"{visits.Length} 处可达地点共 {count} 条往返路径，逐段检查衔接、门槛构图与时长");
        var tower=visits.First(v=>v.Kind=="deck" && v.Id!=lab.Id && OutdoorPath.SameTower(v,lab));
        var direct=Verify(lab,tower).Paths.Single();
        check(direct.Legs.Any(l=>l.Phase=="lift") && direct.Legs.All(l=>l.Phase!="train"),"同一座塔上下楼不绕行列车");
        var bedroom=visits.First(v=>v.Kind=="room" && v.Id==0);
        var home=Verify(tea,bedroom).Paths.Single();
        check(home.Inside && home.Legs.Any(l=>l.Phase=="lift"),"同栋跨层留在室内，经过中庭升降梯");
        estate.RoomOrder=[4,0,1,2,3,5];
        home=Verify(bedroom,tea).Paths.Single();
        check(home.Inside && home.Legs.All(l=>l.Phase!="lift"),"房间改放首层后直接步行，不再搭梯");
    }
}
