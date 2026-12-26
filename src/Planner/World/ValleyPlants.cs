using System.Windows.Media.Media3D;
using static System.Math;

namespace Atelier;

internal sealed partial class Valley
{
    // 远岸的轮机与山壁连为一体，落点全部在保留山地，避开玩家可用地块和通航水面。
    static void EngineRoom(CityScene s)
    {
        int stage=s.CityBuilt?Max(s.Levels.Sum(),s.Map.Population/85):0;
        int count=0;
        foreach(var (x,z,yaw) in new (double,double,double)[]{
            (-29,-59,0),(62,-64,0),(-61,-57,12),(8,-63,0),
            (81,-16,-90),(-81,8,90),(78,34,-90),(-82,-37,90),
            (-13,64,180),(-57,64,180),(55,66,180)})
        {
            if(++count>Min(11,2+stage))break;
            // 南边靠近镜头，降低前景塔高度，保留俯视里完整的用地。
            double radius=(z>60?4.1:6.93)+1.45*Noise(count,8,23);
            bool power=stage>=3;
            var basePoint=new Point3D(x,radius+3.25,z);
            var frame=s.Batch();
            frame.Origin=basePoint;frame.Yaw=yaw;
            double r=radius;
            string band=power?"!#E99B4A":"#73563B";
            frame.Box(0,-3.75,-2,2.32*r,2*r+7.13,4.5,Deep);
            frame.Rod(new(0,0,-1),new(0,0,1),1.237*r,Shaft,24);
            frame.Rod(new(0,0,1),new(0,0,1.46),1.126*r,Copper,24);
            frame.Rod(new(0,0,1.46),new(0,0,1.69),1.079*r,Deep,24);
            frame.Rod(new(0,0,1.69),new(0,0,1.87),.68*r,Rib,24);
            frame.Rod(new(0,0,1.87),new(0,0,1.99),.561*r,Deep,24);
            frame.Torus(0,0,2.07,1.053*r,.107,band,2,36,4);
            for(int j=0;j<20;j++)
            {
                double a=Tau*j/20;
                frame.Rod(new(1.167*r*Cos(a),1.167*r*Sin(a),.97),new(1.167*r*Cos(a),1.167*r*Sin(a),1.61),.162,Rivet,6);
            }
            foreach(int side in Ends)
            {
                double h=.89*r+4*Noise(side,count,6);
                double px=side*1.411*r;
                frame.Cyl(px,h/2-r-2,0,1.315,h+2*r+4,Shaft,8,1.027);
                frame.Cyl(px,h,0,1.496,.61,Copper,8);
                frame.Cyl(px,h+.661,0,.977,.72,band,8);
                frame.Cyl(px,h+1.248,0,1.338,.53,Rib,8);
                for(int j=-2;j<=2;j++)frame.Cyl(px,2.89*j,0,1.37,.26,Copper,8);
                frame.Rod(new(px,h-2.17,0),new(side*1.78*r,h-2.17,0),.537,Copper,8);
                frame.Cyl(side*1.78*r,h*.5-r,0,.532,h-2.17+2*r,Copper,8);
            }
            var wheel=s.Batch();
            wheel.Origin=basePoint;wheel.Yaw=yaw;
            wheel.Gear(0,0,2.85,r,1.05,29,s.Night&&power?"!#A05D2C":Rivet);
            wheel.Rod(new(0,0,3.4),new(0,0,3.72),r*.193,Deep,12);
            wheel.Rod(new(0,0,3.72),new(0,0,3.81),r*.137,band,12);
            if(power)
            {
                var spin=new AxisAngleRotation3D(new(Sin(yaw*PI/180),0,Cos(yaw*PI/180)),0);
                var transform=new RotateTransform3D(spin,basePoint);
                s.Move(wheel,t=>{spin.Angle=t.GearTime*4%360;return transform;});
            }
        }
    }
}
