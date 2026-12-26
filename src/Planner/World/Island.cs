using System.Windows.Media.Media3D;
using static System.Math;

namespace Atelier;

// 中心岛与广域地图共享水面。向外延伸的四处主桥在岸边保留引道净空。
internal static partial class Island
{
    const string Ink="#152839",Dark="#1A323F",Blue="#284E60",Green="#26797A",Bronze="#AC6639",
        Gold="#DFA450",Edge="#FFCF78",Brick="#985134",Ivory="#F1D49E",Stone="#8D795F",
        Iron="#42616D",Pave="#3D5862",Roof="#376679",Pine="#21545A",Mint="#6AC5AE";
    const int Sectors=96;
    static readonly int[] Signs=[-1,1];

    public static void Build(CityScene s)
    {
        var coast=s.Batch();
        int stage=Stage(s);
        Shoreline(s,coast,stage);
        if(stage<3)DryDock(s,coast,stage);
        else
        {
            var land=s.Batch();
            Terrain(s,land);
            Streets(s,land);
            Quarter(s,land);
        }
        if(s.Estate.Occupied>0)Manor(s);
    }

    static Point3D Polar(double rx,double rz,double y,double a)=>new(rx*Cos(a),y,rz*Sin(a));
    static void Rim(MeshKit m,double rx,double rz,double y,double innerX,double innerZ,double innerY,string c)
    {
        for(int i=0;i<Sectors;i++)
        {
            double a=Tau*i/Sectors,b=Tau*(i+1)/Sectors;
            var p=Polar(rx,rz,y,a);
            var q=Polar(rx,rz,y,b);
            if(innerX==0)m.Tri(p,new(0,innerY,0),q,c);
            else m.Quad(p,Polar(innerX,innerZ,innerY,a),Polar(innerX,innerZ,innerY,b),q,c);
        }
    }

    // 初期只有水上的检修台。建好工坊后启动分度盘、接入窄轨，达到第三阶段再打开冷却渠。
    static int Stage(CityScene s)=>!s.CityBuilt?0:Max(s.Levels.Sum(),Min(10,1+s.Map.Population/56));

    static void DryDock(CityScene s,MeshKit m,int stage)
    {
        Rim(m,9.34,6.02,0,9.18,5.93,0,Bronze);
        Rim(m,9.18,5.93,0,0,0,0,Pave);
        for(int j=0;j<60;j++)
        {
            double a=Tau*j/60;
            if(Inlet((int)Round(j*Sectors/60d))>.12)continue;
            var p=Polar(10.12,6.417,.011,a);
            double yaw=Atan2(6.417*Cos(a),10.12*Sin(a))*180/PI;
            m.Box(p.X,.011,p.Z,j%5==0?.139:.064,.018,j%5==0?.656:.345,j%5==0 && stage>0?s.Lamp:Stone,yaw);
            if(j%5==0)
            {
                m.Rod(Polar(6.14,3.88,.009,a),Polar(9.55,5.99,.009,a),.018,Dark,4);
                m.Rod(Polar(6.14,3.88,.021,a),Polar(9.55,5.99,.021,a),.011,Bronze,4);
            }
        }
        // 地标尚未施工时，只留带锁销的空基座，选择地块时仍能判断尺寸与方向。
        for(int i=0;i<6;i++)
        {
            if(s.Levels[i]!=0)continue;
            var p=CityMap.Plots[s.Layout[i]];
            double r=s.Layout[i] switch{0=>1.976,1=>1.356,2=>1.849,3=>1.139,4=>1.515,_=>1.595};
            m.Cyl(p.X,.014,p.Z,r,.025,Dark,24);
            m.Cyl(p.X,.028,p.Z,r*.95,.012,Stone,24);
            m.Cyl(p.X,.035,p.Z,r*.905,.012,Iron,24);
            for(int j=0;j<8;j++)
            {
                var a=Tau*j/8;
                m.Box(p.X+r*.813*Cos(a),.051,p.Z+r*.813*Sin(a),.223,.038,.086,Gold,-a*180/PI);
            }
            m.Cyl(p.X,.037,p.Z,r*.36,.031,Dark,10);
            m.Cyl(p.X,.053,p.Z,r*.242,.026,Bronze,10);
            m.Cyl(p.X,.062,p.Z,r*.168,.035,Ink,6);
        }
        if(stage==0)return;
        foreach(int j in Signs)
        {
            Avenue(m,8.29*j,0,5.72,.84,false);
            Avenue(m,0,5.776*j,2.89,.75,true);
            SmallDrive(s,m,7.46*j,-1.718,j);
        }
        PlotShadows(s,m);
    }

    static void Pier(MeshKit m,double x,double z,int sign)
    {
        foreach(double dx in new[]{-.55,.55})foreach(double dz in new[]{.34,.84})
        {
            m.Cyl(x+dx,-.373,z+sign*dz,.075,.778,Dark,7);
            m.Cyl(x+dx,-.021,z+sign*dz,.082,.08,Gold,7);
        }
        for(int i=0;i<10;i++)m.Box(x-.618+.137*i,.059,z+sign*.47,.127,.12,1.04,i%2==0?"#B7804E":"#926039");
        m.Box(x,-.021,z+sign*.94,1.38,.104,.1,Bronze);
        for(int j=0;j<3;j++)
        {
            var tx=x+(j==0?.28:0);
            var ty=j==2?.48:.239;
            m.Box(tx,ty,z+sign*.63,.236,.24,.245,"#BF8153");
            m.Box(tx,ty,z+sign*.63,.25,.05,.256,Dark);
            m.Box(tx,ty+.012,z+sign*.63,.038,.234,.257,Gold);
        }
    }
    static void Beacon(CityScene s,MeshKit m,double x,double z,int side)
    {
        m.Cyl(x,.109,z,.548,.218,Dark,10,.46);
        m.Cyl(x,.252,z,.425,.085,Gold,10);
        for(int j=0;j<5;j++)
            m.Cyl(x,.421+j*.246,z,.32-.027*j,.246,j%2==0?Ivory:Brick,10,.293-.027*j);
        m.Cyl(x,1.56,z,.35,.125,Dark,10);
        m.Cyl(x,1.65,z,.362,.065,Gold,10);
        m.Cyl(x,1.86,z,.194,.36,s.Lamp,8);
        for(int i=0;i<4;i++)
        {
            var a=i*PI/2;
            m.Box(x+.201*Cos(a),1.86,z+.201*Sin(a),.035,.36,.035,Dark);
        }
        m.Cyl(x,2.135,z,.316,.258,Brick,8,0);
        m.Cyl(x,2.343,z,.028,.26,Gold,6);
        m.Ball(x,2.486,z,.048,.048,.048,Edge,6);
        m.Box(x+.114*side,2.355,z,.246,.102,.025,Brick);
    }
}
