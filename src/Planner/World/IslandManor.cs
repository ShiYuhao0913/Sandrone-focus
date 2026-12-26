using System.Windows.Media.Media3D;
using static System.Math;

namespace Atelier;

internal static partial class Island
{
    const double ManorX=-5.55,ManorZ=-11.35,Scale=.55,DoorHeight=.306,Storey=1.42,Wing=1.88;
    const string Plaster="#FFE5B9",Slates="#25506B",Walnut="#80402F",Silk="#AE4042",Turquoise="#3E9994";

    // 宅邸占北岸不可施工的港湾。房间局部原点与转轴共用同一缩尺。
    static Point3D ManorPoint(double x,double y,double z)=>new(ManorX+x*Scale,DoorHeight+y*Scale,ManorZ+z*Scale);
    static MeshKit Masonry(CityScene s,int token=406)
    {
        var m=s.Batch(token);
        m.Origin=ManorPoint(0,0,0);m.Scale=Scale;
        return m;
    }
    // 屋顶、烟道和圆塔跟随各自翼楼的最高房间，跨层空位由钢柱接力承重。
    static int WingHeight(EstateView estate,int side)
    {
        for(int i=estate.Storeys-1;i>=0;i--)
            if(estate.AtSlot(2*i+(side>0?1:0))>=0)return i+1;
        return 0;
    }
    static void Manor(CityScene s)
    {
        var frame=Masonry(s);
        Court(s,frame);
        foreach(int side in Signs)
        {
            int height=WingHeight(s.Estate,side);
            for(int floor=0;floor<height;floor++)
            {
                int slot=2*floor+(side>0?1:0);
                int room=s.Estate.AtSlot(slot);
                var wall=Masonry(s,room<0?800+slot:400+room);
                wall.Origin=ManorPoint(side*Wing,Storey*floor,0);
                WingDeck(wall,side,floor==0);
                if(room<0){Arcade(s,wall,side);continue;}
                bool top=floor+1==height;
                Suite(s,wall,room,side,top);
                if(side>0)Turret(s,wall,top);
            }
        }
        for(int i=0;i<s.Estate.Storeys;i++)Hall(s,frame,i);
        ObservatoryCrown(s,frame,s.Estate.Storeys*Storey);
        Entry(s,frame);
    }

    static void Hall(CityScene s,MeshKit m,int storey)
    {
        double y=storey*Storey;
        m.Box(0,y+.683,-.34,1.51,1.37,2.965,Dark);
        m.Box(0,y+1.338,-.34,1.569,.139,3.093,Slates);
        m.Box(0,y+1.397,-.34,1.592,.058,3.124,Gold);
        foreach(int side in Signs)
        {
            double z=side>0?1.178:-1.857;
            m.Box(0,y+.66,z,1.23,1.168,.122,Iron);
            m.Box(0,y+.684,z+.045*side,1.118,1.023,.064,s.Night?"!#E09957":Turquoise);
            foreach(int a in Signs)
            {
                double x=a*.634;
                m.Cyl(x,y+.683,z,.084,1.37,Plaster,8);
                foreach(double offset in new[]{.113,1.21})
                    m.Cyl(x,y+offset,z,.106,.116,Gold,8);
            }
            for(int j=-1;j<=1;j++)m.Box(j*.277,y+.668,z+.092*side,.039,1.078,.042,Dark);
            m.Box(0,y+.919,z+.096*side,1.171,.057,.042,Bronze);
            if(side<0 || storey==0)continue;
            var rotor=Masonry(s);
            rotor.Gear(0,y+.67,1.342,.493,.11,14,Gold);
            rotor.Torus(0,y+.67,1.395,.304,.028,Edge,2,16,4);
            s.Spin(rotor,ManorPoint(0,y+.67,1.342),2,10);
            m.Rod(new(0,y+.67,1.12),new(0,y+.67,1.438),.084,Dark,8);
            m.Ball(0,y+.67,1.438,.079,.079,.079,s.Lamp,6);
            if(storey>1)
            {
                // 相邻主齿轮间采用一枚惰轮，按 14 : 8 齿比反向啮合。
                var pinion=Masonry(s);
                var hub=new Point3D(0,y-.04,1.342);
                pinion.Gear(hub.X,hub.Y,hub.Z,.281,.079,8,Bronze);
                s.Spin(pinion,ManorPoint(hub.X,hub.Y,hub.Z),2,-17.5,17);
                m.Rod(hub-new Vector3D(0,0,.164),hub+new Vector3D(0,0,.09),.043,Gold,6);
            }
        }
        foreach(int side in Signs)
        {
            if(s.Estate.AtSlot(storey*2+(side>0?1:0))>=0)continue;
            for(int j=-1;j<=1;j++)
            {
                double z=-.34+.814*j;
                m.Box(side*.776,y+.726,z,.091,.965,.702,Bronze);
                m.Box(side*.812,y+.726,z,.061,.839,.592,s.Lamp);
                m.Box(side*.864,y+.726,z,.042,.911,.049,Ink);
                m.Box(side*.864,y+.866,z,.042,.053,.64,Ink);
                m.Box(side*.845,y+.288,z,.194,.081,.779,Gold);
            }
        }
    }

    static void ObservatoryCrown(CityScene s,MeshKit m,double y)
    {
        // 环形玻璃屋脊和可转动的铜质星仪。
        const double z=.29;
        m.Box(0,y+.047,-.312,1.542,.091,2.939,Slates);
        m.Cyl(0,y+.149,z,.826,.151,Dark,12,.766);
        m.Cyl(0,y+.238,z,.796,.058,Gold,12,.789);
        m.Cyl(0,y+.349,z,.741,.185,Turquoise,12,.573);
        m.Cyl(0,y+.503,z,.573,.13,Green,12,.247);
        m.Cyl(0,y+.606,z,.301,.08,Bronze,10,.184);
        for(int i=0;i<12;i++)
        {
            var a=i*Tau/12;
            Point3D Rib(double r,double h)=>new(r*Sin(a),y+h,z+r*Cos(a));
            m.Rod(Rib(.756,.25),Rib(.588,.44),.033,Gold,5);
            m.Rod(Rib(.588,.44),Rib(.237,.579),.033,Gold,5);
        }
        var armillary=Masonry(s);
        var center=new Point3D(0,y+1.078,z);
        armillary.Torus(0,center.Y,z,.435,.037,Gold,2,20,5);
        armillary.Torus(0,center.Y,z,.331,.025,Edge,0,16,5);
        armillary.Torus(0,center.Y,z,.377,.021,Bronze,1,18,4);
        s.Spin(armillary,ManorPoint(center.X,center.Y,center.Z),1,13);
        m.Cyl(0,y+.865,z,.041,.539,Gold,6);
        m.Ball(0,center.Y,z,.149,.149,.149,s.Night?"!#8CFFFF":Mint,9);
        foreach(int t in Signs)
        {
            m.Cyl(.643*t,y+.187,1.073,.105,.342,Ink,8,.074);
            m.Cyl(.643*t,y+.388,1.073,.137,.167,Gold,8,.023);
            m.Ball(.643*t,y+.508,1.073,.057,.057,.057,s.Lamp,6);
        }
    }

    static void Turret(CityScene s,MeshKit m,bool top)
    {
        // 弧窗向东挑出，塔尖随东翼一起长高。
        const double x=1.318,z=0;
        m.Cyl(x,.114,z,.416,.226,Ink,12,.464,15);
        m.Cyl(x,.257,z,.471,.071,Gold,12,.452,15);
        m.Cyl(x,.756,z,.394,.943,s.Night?"!#F7B763":"#85D2C7",12,-1,15);
        for(int j=0;j<12;j++)
        {
            double a=(j+.5)*Tau/12;
            if(Cos(a)<-.45)continue;
            m.Cyl(x+.39*Cos(a),.738,z+.39*Sin(a),.033,.95,j%2==0?Dark:Walnut,6);
        }
        m.Cyl(x,.872,z,.413,.044,Bronze,12,-1,15);
        m.Cyl(x,1.206,z,.427,.092,Gold,12,.469,15);
        m.Cyl(x,1.333,z,.471,.169,Slates,12,.412,15);
        if(!top)return;
        m.Cyl(x,1.447,z,.534,.072,Bronze,12,-1,15);
        m.Cyl(x,1.681,z,.531,.399,Green,12,.237,15);
        m.Cyl(x,2.129,z,.237,.501,Slates,12,.039,15);
        for(int k=0;k<6;k++)
        {
            double a=k*Tau/6+PI/12;
            Point3D P(double h,double r)=>new(x+r*Cos(a),h,z+r*Sin(a));
            m.Rod(P(1.486,.527),P(1.878,.238),.023,Gold,5);
            m.Rod(P(1.878,.238),P(2.368,.041),.023,Gold,5);
        }
        m.Ball(x,2.412,z,.077,.077,.077,Edge,6);
    }

}
