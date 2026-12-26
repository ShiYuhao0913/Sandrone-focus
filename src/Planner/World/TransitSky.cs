using System.Windows.Media.Media3D;

namespace Atelier;

internal static partial class Transit
{
    private static Pose AirPose(double time,double offset)
    {
        double f=time/54+offset-.304;
        return Skies.At(f*Skies.Length,6.32+.31*Math.Sin(Math.Tau*f*2)+offset*.58);
    }
    private static void Aerodrome(CityScene s)
    {
        int port=s.Levels[5];
        if(port<=0)return;
        int count=(port==3?2:1)+((s.Parts[5]&2)!=0?1:0);
        for(int i=0;i<count;i++)
        {
            var hull=s.Batch(5);
            var rotor=s.Batch(5);
            double offset=i switch{0=>0,1=>.505,_=>.695};
            double k=i==0?(port==1?.80:1.0):.67;
            Envelope(hull,i,s.Lamp,port>=2);
            // 同一原点组装螺旋桨和艇身，仅桨叶相对推进轴继续转动。
            rotor.Rod(new(-2.008,0,0),new(-1.852,0,0),.082,Gold,8);
            for(int j=0;j<3;j++)
            {
                double a=j*Math.Tau/3;
                rotor.Rod(new(-1.961,0,0),new(-1.961,.37*Math.Cos(a),.37*Math.Sin(a)),.037,Brick,5,.065);
            }
            s.Move(hull,c=>AirPose(c.AirTime,offset).Frame(k,1.95*Math.Sin(c.AirTime*.83)));
            s.Move(rotor,c=>AirPose(c.AirTime,offset).Frame(k,c.AirTime*390%360));
        }
    }

    private static void Envelope(MeshKit m,int variant,string lamp,bool cruiser)
    {
        // 按横截面裁出纵向气囊布，每块色带通过实心箍圈压住。
        string main=variant switch{1=>Green,2=>Brick,_=>"#ED9F42"};
        string stripe=variant switch{1=>"#75C7BA",2=>"#ED9668",_=>"#FFCF78"};
        double[] length=[-1.78,-1.44,-1.06,-.55,.07,.717,1.23,1.56,1.76];
        double[] radius=[.09,.319,.498,.605,.648,.608,.471,.282,.051];
        const int hoop=16;
        Point3D P(int section,int sector,double pad=0)
        {
            double r=radius[section]+pad,a=(sector-.5)*Math.Tau/hoop;
            return new(length[section],r*Math.Cos(a),r*Math.Sin(a));
        }
        for(int k=0;k<length.Length-1;k++)
        {
            for(int j=0;j<hoop;j++)
            {
                int band=Math.Abs(8-j);
                string cloth=band<=2?Blue:band==4?Iron:band==3||band==5?stripe:main;
                if(k is 0 or 7)cloth=Brass;
                m.Quad(P(k,j),P(k,j+1),P(k+1,j+1),P(k+1,j),cloth);
                if(band is 4 or 3 or 8 || j==5)
                    m.Rod(P(k,j,.002),P(k+1,j,.002),.015,Gold,4);
            }
            if(k is 1 or 3 or 5 or 7)
                m.Torus(length[k],0,0,radius[k]-.002,.032,k is 1 or 7?Blue:Brass,0,hoop,5);
        }
        m.Rod(new(1.74,0,0),new(1.94,0,0),.079,Gold,8,.008);
        m.Rod(new(-1.89,0,0),new(-1.63,0,0),.123,Iron,8);
        foreach(int sign in new[]{-1,1})
        {
            var rudder=new Point3D(-1.703,sign*.734,0);
            var edge=new Point3D(-1.295,sign*.676,0);
            var anchor=new Point3D(-.843,sign*.247,0);
            m.Quad(new(-1.675,0,0),rudder,edge,anchor,Red);
            m.Rod(rudder,edge,.029,Gold,5);
            m.Rod(edge,anchor,.024,Brass,5);
            var tip=new Point3D(-1.72,0,.925*sign);
            m.Quad(new(-1.642,0,0),tip,new(-1.356,0,.826*sign),new(-.825,0,.362*sign),Blue);
            m.Rod(tip,new(-1.356,0,.826*sign),.026,Gold,5);
            m.Ball(tip.X,tip.Y,tip.Z,.043,.043,.043,sign>0?"!#FE5A36":"!#8AEDCB",6);
            m.Rod(new(-1.07,-.253,.398*sign),new(-.569,-.855,.243*sign),.021,Brass,5);
            m.Rod(new(.755,-.32,.477*sign),new(.55,-.855,.243*sign),.021,Brass,5);
            if(cruiser)
            {
                // 舷徽盖在气囊两侧，供玩家旋转相机时辨认领航艇。
                m.Rod(new(.076,0,sign*.587),new(.076,0,sign*.663),.221,Gold,12);
                m.Rod(new(.076,0,sign*.663),new(.076,0,sign*.684),.173,Blue,12);
                double z=.688*sign;
                m.Quad(new(-.024,0,z),new(.076,.151,z),new(.176,0,z),new(.076,-.151,z),lamp);
            }
        }
        m.Box(0,-.745,0,.816,.243,.342,Blue);
        m.Box(0,-.87,0,1.256,.103,.519,Brass);
        m.Box(0,-1.009,0,1.067,.202,.419,lamp);
        for(int j=0;j<=5;j++)m.Box(-.509+j*.204,-1.01,0,.053,.205,.457,Wood);
        m.Box(0,-1.142,0,1.167,.088,.497,Iron);
        m.Box(0,-1.207,0,.789,.065,.353,Gold);
        m.Ball(.507,-1.15,0,.082,.092,.098,lamp,7);
    }
}
