using System.Windows.Media.Media3D;

namespace Atelier;

// 随身用具按角色身高归一化，只有本次动作需要的零件才参与绘制。
internal sealed class ResidentProps
{
    private const string Gold="#EDB354",Light="#FFE59A",Blue="#184A62",Navy="#142734",Walnut="#743E2A",
        Paper="#FFF1CB",Red="#962D48",Glow="!#72FBFF";
    internal readonly Model3DGroup Root=new();
    private readonly TranslateTransform3D cup=new(),floatBody=new();
    private readonly AxisAngleRotation3D spin=new(MeshKit.Axis(1),0);
    private readonly TranslateTransform3D[] keys=new TranslateTransform3D[10];
    private readonly CityScene scene;
    private readonly string action;

    internal ResidentProps(CityScene scene,WorkshopActor? actor,string action)
    {
        this.scene=scene;this.action=action;
        var shadow=new MeshKit(-1);
        shadow.Cyl(0,.002,0,.148,.003,"#413437",32);
        shadow.Cyl(0,.005,0,.119,.003,"#272737",28);
        Add(shadow);
        if(actor!=null)Root.Children.Add(actor.Root);
        else Proxy();
        switch(action)
        {
            case "read":Book();break;
            case "tea":Porcelain();break;
            case "work":case "music":Desk(action=="music");break;
        }
    }
    private void Add(MeshKit m,Transform3D? transform=null)
    {
        m.Seal(scene,false);
        if(transform!=null)m.Root.Transform=transform;
        else m.Root.Freeze();
        Root.Children.Add(m.Root);
    }
    private void Book()
    {
        var m=new MeshKit(-1);
        foreach(int side in new[]{-1,1})
        {
            var wing=new MeshKit(-1);
            wing.Box(side*.049,-.009,0,.097,.009,.135,Red);
            wing.Box(side*.049,0,0,.092,.013,.127,Paper);
            wing.Box(side*.049,-.014,0,.082,.002,.121,Gold);
            wing.Box(side*.049,-.016,0,.077,.002,.116,Blue);
            wing.Gear(side*.049,-.018,0,.024,.002,11,Gold,1);
            for(int i=-4;i<=4;i++)wing.Box(side*.048,.007,i*.011,.067,.001,.0017,Walnut);
            var matrix=Matrix3D.Identity;
            matrix.Rotate(new Quaternion(MeshKit.Axis(2),side*15));
            matrix.Rotate(new Quaternion(MeshKit.Axis(0),-36));
            matrix.Translate(new(0,.686,.213));
            Add(wing,new MatrixTransform3D(matrix));
        }
        m.Box(.009,.631,.274,.009,.044,.003,Red);
        m.Ball(.009,.608,.274,.006,.007,.004,Gold,8);
        Add(m);
    }
    private void Porcelain()
    {
        var m=new MeshKit(-1);
        m.Cyl(0,-.021,0,.015,.006,Gold,18);
        m.Cyl(0,0,0,.016,.04,Paper,24,.03);
        m.Torus(0,.02,0,.03,.0019,Gold,1,24,6);
        m.Cyl(0,.0205,0,.027,.001,"#B85C28",20);
        m.Torus(0,.007,0,.025,.0028,Blue);
        m.Torus(-.029,0,0,.013,.0036,Gold,2,18,6);
        Add(m,cup);
    }
    private void Desk(bool music)
    {
        var m=new MeshKit(-1);
        m.Cyl(0,.014,.235,.091,.018,Blue,12);
        m.Cyl(0,.031,.235,.071,.019,Gold,12,.031);
        m.Cyl(0,.262,.235,.018,.46,Navy,12);
        for(int n=0;n<5;n++)m.Cyl(0,.095*n+.08,.235,.026,.014,Gold,12);
        m.Cyl(0,.48,.235,.027,.06,Gold,12,.067);
        m.Box(0,.516,.235,.311,.033,.133,Walnut);
        m.Box(0,.534,.235,.317,.009,.141,Gold);
        m.Box(0,.546,.235,.302,.016,.127,Blue);
        if(music)
        {
            for(int i=0;i<10;i++)
            {
                double x=(i-4.5)*.027;
                var tile=new MeshKit(-1);
                tile.Box(x,.561,.222,.025,.015,.102,Paper);
                if(i is not (2 or 6 or 9))tile.Box(x+.013,.574,.243,.013,.016,.058,Navy);
                keys[i]=new();Add(tile,keys[i]);
                m.Cyl(x,.57+i*.004,.291,.01,.049+i*.008,Gold,8);
            }
        }
        else
        {
            m.Torus(0,.553,.228,.057,.005,Gold);
            var gear=new MeshKit(-1);
            gear.Gear(0,.567,.228,.047,.009,16,Gold,1);
            gear.Gear(0,.581,.228,.028,.012,11,Blue,1);
            gear.Cyl(0,.596,.228,.013,.022,Glow,10,.005);
            Add(gear,new RotateTransform3D(spin,new Point3D(0,.57,.228)));
            for(int i=0;i<3;i++)
            {
                m.Cyl(-.118+i*.022,.559,.256,.009,.014,i==1?Glow:Light,10);
                m.Rod(new(.08+i*.023,.558,.19),new(.08+i*.023,.563,.261),.004,Gold,6);
            }
        }
        Add(m);
    }
    // 没有本地角色文件时由原创的巡检人偶标示地点，避免把模型文件装入发布包。
    private void Proxy()
    {
        var m=new MeshKit(-1);
        m.Ball(0,.748,0,.19,.163,.144,Gold,20);
        m.Ball(0,.744,.026,.179,.149,.156,Navy,22);
        m.Cyl(0,.505,0,.144,.209,Blue,18,.091);
        m.Torus(0,.407,0,.14,.012,Gold);
        m.Ball(0,.563,.098,.048,.045,.034,Red);
        for(int side=-1;side<=1;side+=2)
        {
            m.Ball(side*.064,.752,.177,.023,.04,.012,Glow);
            m.Ball(side*.19,.736,0,.036,.069,.052,Gold);
            m.Torus(side*.044,.945,0,.04,.011,Gold,2);
            m.Ball(side*.075,.654,.143,.034,.032,.031,Paper);
        }
        Add(m,floatBody);
    }
    internal void Move(double t,WorkshopActor? actor)
    {
        if(actor==null)floatBody.OffsetY=.018*Math.Sin(2*t);
        if(action=="tea")
        {
            var p=actor?.CupCenter??new Point3D(-.065,.65,.19);
            cup.OffsetX=p.X;cup.OffsetY=p.Y;cup.OffsetZ=p.Z;
        }
        if(action=="work")spin.Angle=t*59%360;
        if(action=="music")for(int i=0;i<keys.Length;i++)
            keys[i].OffsetY=-.007*Math.Max(0,Math.Sin(5*t+i*2.7));
    }
}
