using System.Windows.Media.Media3D;

namespace Atelier;

internal sealed partial class ResidenceHall
{
    // 沙盘按时钟巡回。有人搭乘时，同一帧重放这一组变换，不另造一部与原机械重叠的电梯。
    private readonly record struct LiftState(int Floor,double Height,double Opening);
    private readonly List<Action<LiftState>> liftParts=[];
    internal void Ride(int floor,double height,double opening)
    {
        var state=new LiftState(floor,height,opening);
        foreach(var part in liftParts)part(state);
    }
    private void Drive(MeshKit part,Transform3D transform,Action<LiftState> update)
    {
        liftParts.Add(update);
        scene.Move(part,s=>{update(State(s.GearTime));return transform;});
        part.Root.Transform=transform;
    }
    // 一个相位包含停靠与行进。层门只在该层停靠时打开，离站前先完全闭锁。
    private static double Ease(double x)
    {
        x=Math.Clamp(x,0,1);
        return x*x*(3-2*x);
    }
    private LiftState State(double t)
    {
        if(first==last)return new(first,first*Storey,1);
        t+=1.34; // 初次展开时正好停在首层，门扇敞开。
        int legs=2*(last-first);
        int leg=(int)(t/7%legs);
        int level=first+Math.Min(leg,legs-leg);
        double elapsed=t%7;
        double lift=Ease((elapsed-3.1)/3.9);
        double gate=Ease(elapsed/.64)*Ease((3.1-elapsed)/.64);
        return new(level,(level+(leg<legs/2?lift:-lift))*Storey,gate);
    }
    private void Gate(int floor,int side)
    {
        var door=scene.Batch(610+floor);
        door.Origin=new(side*.441,Storey*floor,-.665);
        foreach(int a in Sides)
        {
            door.Box(a*.395,1.351,0,.064,2.285,.09,Brass);
            door.Box(0,1.348+a*1.104,0,.839,.082,.091,Gold);
            door.Box(0,1.341+a*.712,0,.801,.034,.054,Bronze);
        }
        for(int j=-1;j<=1;j++)
            door.Box(j*.202,1.351,0,.023,2.115,.035,Steel);
        door.Box(0,.372,.036,.776,.242,.077,Jade);
        door.Torus(0,1.354,.061,.253,.032,Gold,2,12,4);
        foreach(int a in Sides)foreach(int b in Sides)
            door.Rod(new(a*.382,1.351,.046),new(0,1.351+b*.694,.046),.024,Gold,6);
        door.Ball(0,1.354,.083,.066,.066,.057,Silk,8);
        var slide=new TranslateTransform3D();
        Drive(door,slide,s=>slide.OffsetX=side*(s.Floor==floor?s.Opening*.931:0));
    }
    private void BuildLift()
    {
        // 厢体与配重的绳长互补。两侧绳轮角位移由实际行程给出，停靠时不会空转。
        const double z=-2.068;
        double top=last*Storey+3.604;
        var cab=scene.Batch(610+first);
        cab.Origin=new(0,0,z);
        cab.Box(0,-.091,.029,1.871,.182,2.158,Iron);
        cab.Box(0,-.049,1.111,1.841,.063,.031,Gold);
        cab.Box(0,.008,.029,1.764,.016,2.083,Walnut);
        cab.Box(0,1.222,-.976,1.771,2.444,.095,Jade);
        cab.Box(0,1.203,-.916,1.527,2.171,.053,Brass);
        cab.Box(0,1.201,-.875,1.386,2.023,.043,Iron);
        cab.Torus(0,1.33,-.846,.538,.038,Gold,2,24,4);
        cab.Gear(0,1.33,-.777,.426,.071,14,Gold);
        cab.Ball(0,1.33,-.725,.135,.135,.077,Glow,10);
        cab.Box(0,2.436,.037,1.83,.141,2.109,Iron);
        cab.Box(0,2.512,.037,1.86,.076,2.145,Gold);
        cab.Box(0,2.339,.037,1.329,.041,1.539,Glow);
        cab.Box(0,2.612,0,1.668,.141,.53,Steel);
        foreach(int a in Sides)
        {
            cab.Box(a*.842,.506,.029,.103,.98,2.044,Walnut);
            cab.Box(a*.842,1.003,.029,.126,.069,2.044,Gold);
            cab.Box(a*.867,1.256,0,.096,2.412,.097,Brass);
            foreach(int b in Sides)
            {
                cab.Cyl(a*.846,1.239,b*.955,.068,2.472,Brass,8);
                cab.Box(a*.899,1.26+b*.972,0,.131,.118,.197,Steel);
            }
        }
        Raise(cab,first,false);
        var crown=scene.Batch(610+last);
        foreach(int side in Sides)crown.Box(0,top-.513,z+side*.352,3.134,.127,.105,Iron);
        crown.Box(0,top+.448,z,3.361,.124,.962,Brass);
        foreach(int a in Sides)
        {
            crown.Box(a*1.532,top-.012,z,.108,.994,.901,Steel);
            crown.Rod(new(a*.934,top,z-.352),new(a*.934,top,z+.33),.073,Iron);
            crown.Box(a*.934,top,z-.285,.211,.956,.115,Brass);
            var drive=scene.Batch(610+last);
            drive.Rod(new(a*.934,top,z-.093),new(a*.934,top,z+.093),.344,Copper,20);
            drive.Gear(a*.934,top,z+.134,.381,.069,16,Gold);
            drive.Torus(a*.934,top,z-.102,.349,.03,Brass,2,24,4);
            var spin=new AxisAngleRotation3D(new(0,0,1),0);
            var rotor=new RotateTransform3D(spin,new Point3D(a*.934,top,z));
            Drive(drive,rotor,s=>spin.Angle=-a*s.Height/.344*180/Math.PI);
            var weight=scene.Batch(610+last);
            weight.Origin=new(a*1.278,0,z);
            weight.Box(0,1.244,0,.152,1.837,.457,Iron);
            for(int j=0;j<4;j++)weight.Box(0,.686+j*.384,0,.15,.167,.509,Brass);
            Raise(weight,last,true);
            Cable(a*.59,top,z,2.679,false);
            Cable(a*1.278,top,z,2.161,true);
        }
    }
    private double Position(LiftState s,bool reverse)=>reverse?(first+last)*Storey-s.Height:s.Height;
    private void Raise(MeshKit body,int previous,bool reverse)
    {
        var shift=new TranslateTransform3D();
        Drive(body,shift,s=>
        {
            shift.OffsetY=Position(s,reverse);
            int level=(int)Math.Round(shift.OffsetY/Storey);
            if(level!=previous)
            {
                // 同一轿厢跨层后，点击目标随它转到最近的楼层。
                foreach(var part in body.Root.Children)scene.Picks[part]=610+level;
                previous=level;
            }
        });
    }
    private void Cable(double x,double top,double z,double start,bool reverse)
    {
        var line=scene.Batch(610+last);
        line.Cyl(x,top-.5,z,.023,1,Gold,6);
        var length=new ScaleTransform3D(1,1,1,0,top,0);
        Drive(line,length,s=>length.ScaleY=top-start-Position(s,reverse));
    }
}
