using System.Windows.Media.Media3D;

namespace Atelier;

internal sealed partial class CityViewport
{
    // 房间与剖面使用实际包围盒的高度，窗口变窄时仍能复位到材质完整可见的视点。
    private double fitWidth,fitHeight;
    private bool fitting;
    private void Aim(Point3D focus,double angle,double elevation,double width,double height)
    {
        Bench=null;View=-1;target=focus;
        yaw=angle;pitch=elevation;fitWidth=width;fitHeight=height;fitting=true;
        PositionCamera();ViewChanged?.Invoke();
    }
    public void FrameEstate(bool plan=false)
    {
        if(scene?.Estate is not {} e)return;
        if(e.Shared)
        {
            int n=e.Section<0?e.Storeys:1;
            double baseY=Math.Max(e.Section,0)*CityScene.FloorHeight;
            double height=n*CityScene.FloorHeight;
            // 两侧的空位也可用于选址，始终把东西翼一并纳入画面。
            bool stack=n>1;
            Aim(new(0,baseY+height*.5-.79,0),stack?.108:plan?0:.13,
                stack?.153:plan?1.468:.51,39,stack?height*1.52+4.6:plan?16:16.8);
            return;
        }
        if(e.Inside)
        {
            Aim(new(0,.97,0),plan?.05:.58,plan?1.46:.57,20.6,16.2);return;
        }
        if(!e.Sky)
        {
            if(e.Occupied>0)Aim(new(-5.55,.714+.317*e.Storeys,-10.983),plan?0:.433,plan?1.47:.457,8.55,7.3);
            else Aim(new(-4.3,.5,-7.75),.22,.88,27,19);
            return;
        }
        var ids=SpirePlan.All.Where(i=>e.Visible(i/SpirePlan.Columns) && (e.Stage(i)>0 || e.Ghost(i))).ToArray();
        double high=ids.Max(i=>SpirePlan.Point(i).y)+5.7;
        double middle=e.Solo?high-4.5:high*.402;
        var center=new Point3D(-3,middle,-2);
        if(plan || e.Solo)
            Aim(center,plan?0:.23,plan?1.503:1.06,116,plan?94:91);
        else
            Aim(center,.25,high>35?.32:.53,126,Math.Max(76,1.34*high+29));
    }
    private static Point3D Site(int id)
    {
        var (x,y,z)=SpirePlan.Point(id);
        return new(x,y,z);
    }
    public void InspectEstate(int token)
    {
        if(scene?.Estate is not {} e)return;
        if(token>=500 && e.Room>=0 && token<506)
            Aim(Residence.Spot(e.Room,token-500)+new Vector3D(0,1,0),.48,.49,8.5,7.6);
        else if(e.Sky && SpirePlan.Exists(token-100))
        {
            var p=Site(token-100);
            double angle=e.Solo?Strata.Front(token-100):Math.Atan2(p.X,p.Z);
            Aim(p+new Vector3D(0,1.4,0),angle+.24,.39,21.4,13.6);
        }
        else FrameEstate();
    }
    public void LocateBase(int id)
    {
        var p=Site(id);
        Aim(new(p.X,0,p.Z),0,1.48,25,19);
    }
    private void Halo(int token)
    {
        if(scene==null)return;
        var e=scene.Estate;
        var band=new MeshKit(-1);
        int slot=token is >=800 and <806?token-800:token is >=400 and <406?e.SlotOf(token-400):-1;
        if(e.Shared && slot>=0 && slot<e.Storeys*2 && (e.Section<0 || slot/2==e.Section))
        {
            band.Origin=CityScene.RoomOrigin(slot);
            band.Box(0,-.22,3.956,10.26,.062,.058,"!#FFD072");
            foreach(int side in new[]{1,-1})band.Box(side*5.065,-.216,3.959,.115,.34,.07,"!#FFDB87");
            band.Seal(scene,false);band.Root.Freeze();highlight.Content=band.Root;return;
        }
        bool item=token is >=500 and <506 && e.Room>=0;
        if(item)band.Origin=Residence.Spot(e.Room,token-500);
        else if(e.Sky && SpirePlan.Exists(token-100))band.Origin=Site(token-100);
        else {highlight.Content=null;return;}
        double radius=item?token==500?1.6:token==502?.88:1.21:4.54;
        for(int j=0;j<48;j++)
        {
            var a=j*Math.Tau/48;
            band.Box(Math.Cos(a)*radius,.126,Math.Sin(a)*radius,radius*(j%6==0?.091:.029),.048,
                radius*.092,j%6==0?"!#FFFEDE":"!#FFC65C",-a*180/Math.PI);
        }
        band.Seal(scene,false);band.Root.Freeze();highlight.Content=band.Root;
    }
}
