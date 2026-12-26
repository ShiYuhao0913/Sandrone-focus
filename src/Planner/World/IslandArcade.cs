using System.Windows.Media.Media3D;
using static System.Math;

namespace Atelier;

internal static partial class Island
{
    // 先建高层时以开敞的铸铁拱廊承托楼板。开辟该层房间后，实墙取代同一组梁柱。
    static void Arcade(CityScene s,MeshKit m,int side)
    {
        m.Box(0,.037,0,2.254,.037,2.737,Pave);
        foreach(int sign in Signs)
        {
            double z=sign*1.188;
            m.Box(0,1.238,z,2.278,.158,.217,Slates);
            m.Box(0,1.187,z+sign*.086,2.279,.038,.079,Gold);
            foreach(int end in Signs)
            {
                double x=end*.997;
                m.Cyl(x,.657,z,.092,1.285,Dark,8);
                foreach(double h in new[]{.13,.793,1.132})
                {
                    m.Cyl(x,h,z,.133,.113,Bronze,8);
                    m.Cyl(x,h+.038,z,.142,.03,Gold,8);
                }
                m.Rod(new(x,.792,z),new(x*.55,1.196,z),.065,Iron,6);
            }
            for(int i=0;i<12;i++)
            {
                Point3D Arch(int k)=>new(.987*Cos(k*PI/12),.676+.474*Sin(k*PI/12),z+sign*.066);
                m.Rod(Arch(i),Arch(i+1),.043,Gold,6);
                if(i%2==0)m.Rod(Arch(i),new(Arch(i).X,1.188,Arch(i).Z),.024,Bronze,5);
            }
            m.Box(sign*.995,1.238,0,.173,.158,2.456,Slates);
            m.Rod(new(side*.996,.139,z),new(side*.996,1.215,0),.045,Iron,6);
            m.Rod(new(-.991,.101,sign*1.171),new(.991,.101,sign*1.171),.034,Bronze,6);
        }
        // 东面挑窗在空层保留托臂和竖向加强柱，避免塔身到半空才开始。
        if(side>0)
        {
            m.Cyl(1.318,.05,0,.41,.117,Iron,10);
            m.Cyl(1.318,.707,0,.118,1.334,Dark,8);
            m.Cyl(1.318,1.203,0,.152,.327,Bronze,10,.401);
            m.Cyl(1.318,1.377,0,.414,.094,Gold,10);
            foreach(int axis in Signs)
                m.Rod(new(1.01,.196,axis*.877),new(1.324,1.104,0),.055,Gold,6);
        }
        for(int i=-4;i<=4;i++)
            m.Box(i*.203,.219,1.19,.031,.314,.03,Iron);
        m.Box(0,.382,1.19,2.018,.049,.053,Gold);
        m.Cyl(0,1.173,0,.023,.27,Bronze,6);
        m.Cyl(0,.915,0,.078,.217,s.Lamp,8,.098);
        m.Cyl(0,1.031,0,.147,.073,Gold,8,.037);
        m.Cyl(0,.791,0,.102,.036,Gold,8);
    }
}
