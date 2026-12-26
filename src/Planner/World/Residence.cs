using System.Windows.Media.Media3D;

namespace Atelier;

// 私邸按家具分批烘焙网格。落点与基座共用坐标，留出靠墙的管线带和各件之间的过道。
internal sealed partial class Residence(CityScene scene,int room)
{
    private const string Iron="#253344",Navy="#243B50",Coal="#192635",Slate="#4A5661",Copper="#B56034",
        Brass="#BD8341",Gold="#EEBA66",Silk="#FFDE98",Walnut="#593023",Wood="#834933",Oak="#B1663D",
        Ivory="#FFF0CE",Lace="#F6D8AC",Jade="#348886",Glass="#76D3CC",Ink="#263D59",Claret="#802D40";
    private static readonly int[] Sides=[-1,1];
    private sealed record Palette(string Panel,string Trim,string Velvet,string Light);
    private static readonly Palette[] Palettes=[
        new("#83435A","#512F46","#B74965","#F78B8E"),
        new("#395576","#1E384F","#156493","#68C6CD"),
        new("#2E7177","#153B48","#21857F","#73E9CC"),
        new("#63496B","#3D2A48","#893E61","#E9898F"),
        new("#4C786B","#214B4A","#BC4C51","#FF9979"),
        new("#394D65","#24364E","#336558","#96C988")
    ];
    private readonly Palette colors=Palettes[scene.Estate.Finish];
    public static string Sample(int n)=>Palettes[n].Panel;
    private string Fire=>scene.Night?"!#FFB657":"!#FFE999";
    private string Frost=>scene.Night?"!#51DBD5":"!#B3F7E5";
    private string GlassPane=>scene.Night?"!#3763A2":"!#98DDED";
    private MeshKit m=scene.Batch();
    private int grade;
    private bool Fine=>grade>=2;
    private bool Rare=>grade>=3;
    private int item;
    private static readonly Point3D[] Spots=[new(-.15,0,.43),new(-3.12,0,-2.42),new(-.13,0,-2.65),
        new(3.14,0,-2.19),new(-3.38,0,1.43),new(3.1,0,1.55)];
    private static readonly double[] Angles=[0,0,0,-14,90,-28];
    public static Point3D Spot(int room,int slot)=>slot==0 && room==3 ? new(-.12,0,.15) : Spots[slot];
    public static void Build(CityScene s,int room,int[] levels)
    {
        var house=new Residence(s,room);
        house.Shell();
        for(int i=0;i<RoomCatalog.Items[room].Length;i++)
            house.Furnish(i,levels[i]);
    }
    private void Furnish(int slot,int level)
    {
        item=500+slot;
        grade=level;
        m=scene.Batch(item);
        m.Origin=Spot(room,slot)+new Vector3D(0,grade==0?.045:slot==0?.027:.004,0);
        m.Yaw=Angles[slot];
        if(grade==0){Socket(slot);return;}
        switch(room)
        {
            case 0:Bedroom(slot);break;
            case 1:Drawing(slot);break;
            case 2:Laboratory(slot);break;
            case 3:Music(slot);break;
            case 4:Tea(slot);break;
            case 5:Library(slot);break;
        }
    }
    private void Socket(int slot)
    {
        double r=slot switch{0=>1.35,2=>.57,_=>.82};
        m.Cyl(0,-.007,0,r,.032,colors.Trim,40);
        m.Torus(0,.009,0,r*.95,.018,Brass,1,40);
        m.Torus(0,.011,0,r*.73,.012,Brass,1,40);
        for(int i=0;i<16;i++)
        {
            double a=Math.Tau*i/16;
            var p=Polar(0,.024,0,r*.83,a);
            m.Box(p.X,p.Y,p.Z,.088,.022,i%4==0?.13:.025,i%4==0?Fire:Gold,-a*180/Math.PI);
        }
        m.Box(0,.019,0,r*.59,.017,.082,Silk);
        m.Box(0,.019,0,.082,.017,r*.59,Silk);
    }
    private static Point3D Polar(double x,double y,double z,double r,double a)=>new(x+r*Math.Cos(a),y,z+r*Math.Sin(a));
    private void Rail(Point3D a,Point3D b,double r=.033,string color=Gold)=>m.Rod(a,b,r,color);
    // 先把转轴和圆心变换到家具的实际朝向，避免装配时随家具旋转产生偏摆。
    private MeshKit Rotor(double x,double y,double z,int axis,double speed)
    {
        var moving=scene.Batch(m.Site);
        moving.Origin=m.Origin;moving.Yaw=m.Yaw;
        var turn=new Matrix3D();
        turn.Rotate(new Quaternion(new Vector3D(0,1,0),m.Yaw));
        var pivot=m.Origin+turn.Transform(new Vector3D(x,y,z));
        var direction=turn.Transform(MeshKit.Axis(axis));
        var rotation=new AxisAngleRotation3D(direction,0);
        var transform=new RotateTransform3D(rotation,pivot);
        scene.Move(moving,s=>{rotation.Angle=s.GearTime*speed%360;return transform;});
        return moving;
    }
    private void Wheel(double x,double y,double z,double r,double speed,int axis=2,int teeth=18)
    {
        var wheel=Rotor(x,y,z,axis,speed);
        wheel.Gear(x,y,z,r,.075,teeth,Gold,axis);
        wheel.Torus(x,y,z,r*.56,.018,Brass,axis);
    }
    private void Shell()
    {
        if(scene.Night)
        {
            // 壁灯只在房内补光，让夜间仍能读出木料和织物的层次。
            foreach(var p in new[]{new Point3D(-4.13,2.35,-.43),new Point3D(1.51,2.35,-2.98)})
                scene.Root.Children.Add(new PointLight(System.Windows.Media.Color.FromRgb(232,141,69),p)
                    {ConstantAttenuation=1.1,QuadraticAttenuation=.28,Range=7.4});
        }
        Floor();
        m.Origin=new(0,0,-3.78);
        Wall(10);
        Window(-.13);
        Clock(3.1,2.53);
        Sconce(-1.77,2.25);
        Sconce(1.53,2.25);
        m.Origin=new(-5,0,0);m.Yaw=90;
        Wall(7.56);
        Window(-1.26);
        Drive(2.08);
        Sconce(.42,2.25);
        m.Origin=new();m.Yaw=0;
        Column(-4.86,-3.64);
        Column(-4.94,3.68);
        Column(4.93,-3.67);
    }
    private void Floor()
    {
        m.Box(0,-.35,0,9.85,.44,7.41,Coal);
        m.Box(0,-.48,0,10.08,.087,7.64,Brass);
        m.Box(0,-.35,0,10.04,.13,7.6,Wood);
        m.Box(0,-.185,0,10.29,.16,7.83,Iron);
        m.Box(0,-.14,0,10.33,.033,7.87,Gold);
        m.Box(0,-.077,0,10.15,.072,7.71,Copper);
        m.Box(0,-.046,0,10.06,.058,7.61,Walnut);
        for(int edge=0;edge<2;edge++)
        {
            m.Yaw=edge*90;
            double width=edge==0?10:7.56,front=edge==0?3.81:5.03;
            m.Box(0,-.299,front,width,.028,.03,Gold);
            for(int j=-4;j<=4;j++)
            {
                double x=j*width*.113;
                m.Box(x,-.342,front,.21,.212,.075,Brass);
                m.Ball(x,-.342,front+.036,.065,.065,.045,Gold,8);
            }
        }
        m.Yaw=0;
        string[] stains=["#925236","#A1613F","#945636","#AE6C42","#B27648","#A66646"];
        var random=new Random(19);
        for(int j=0;j<20;j++)
        {
            for(double x=-4.9;x<4.899;)
            {
                double right=Math.Min(4.9,x+(x< -4.89?.53+1.8*(j*7%5)/5:2.45));
                m.Box((x+right)*.5,-.009,(j-9.5)*.368,right-x-.016,.025,.353,stains[random.Next(stains.Length)]);
                x=right;
            }
        }
        foreach(int sign in Sides)
        {
            m.Box(0,.004,3.721*sign,9.98,.013,.144,Brass);
            m.Box(4.94*sign,.004,0,.14,.013,7.43,Brass);
            m.Box(0,.005,3.529*sign,9.74,.013,.036,Gold);
            m.Box(4.76*sign,.005,0,.036,.013,7.04,Gold);
        }
        var center=Spot(room,0);
        m.Origin=center;
        m.Cyl(0,.009,0,2.32,.016,colors.Trim,64);
        m.Cyl(0,.019,0,2.24,.007,colors.Velvet,64);
        m.Cyl(0,.025,0,1.88,.003,colors.Panel,64);
        foreach(double r in new[]{1.87,2.19,2.28})m.Torus(0,.026,0,r,.014,Gold,1,64,4);
        for(int i=0;i<36;i++)
        {
            var a=i*Math.Tau/36;
            var p=Polar(0,.027,0,2.03,a);
            m.Box(p.X,p.Y,p.Z,.112,.008,.112,i%3==0?Lace:colors.Light,45-10*i);
            if(i%3==0)
            {
                var t=Polar(0,.029,0,1.78,a);
                m.Box(t.X,t.Y,t.Z,.13,.009,.04,Lace,-10*i);
            }
        }
        m.Origin=new();
    }
}
