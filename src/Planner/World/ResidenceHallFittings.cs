using System.Windows.Media.Media3D;

namespace Atelier;

internal sealed partial class ResidenceHall
{
    private void Portico(int side)
    {
        double x=side*2.005;
        foreach(int sign in Sides)
        {
            double z=.833+1.187*sign;
            m.Cyl(x,1.996,z,.093,3.992,Iron,10);
            foreach(double y in new[]{.139,2.539,3.749})
            {
                m.Cyl(x,y,z,.149,.17,Brass,10);
                m.Cyl(x,y+.134,z,.111,.088,Gold,10);
            }
            m.Box(x,4.013,z,.333,.21,.337,Steel);
            if(m.Site-610<last)m.Box(x,4.138,z,.307,.04,.304,Brass);
        }
        m.Box(x,3.972,.833,.246,.193,2.707,Iron);
        m.Box(x,3.86,.833,.211,.037,2.701,Gold);
        for(int i=0;i<14;i++)
        {
            Point3D P(int k)=>new(x,2.509+1.187*Math.Sin(k*Math.PI/14),.833+1.187*Math.Cos(k*Math.PI/14));
            m.Rod(P(i),P(i+1),.057,Gold,8);
            if(i%2==0)m.Rod(P(i),new(x,3.88,P(i).Z),.022,Bronze,6);
        }
        // 两翼的开口齐平，金属门槛与相邻房间边框贴合。
        m.Box(2.079*side,.058,.777,.211,.048,1.729,Brass);
        foreach(int sign in Sides)m.Box(2.071*side,.086,.777+.716*sign,.185,.021,.053,Silk);
    }
    private void Pendant()
    {
        m.Box(0,3.97,1.624,4.008,.123,.121,Iron);
        m.Cyl(0,3.914,1.624,.186,.103,Brass,10);
        m.Cyl(0,3.647,1.624,.029,.46,Gold,8);
        m.Torus(0,3.313,1.624,.47,.033,Brass,1,16,5);
        m.Cyl(0,3.359,1.624,.091,.311,Brass,8,.15);
        m.Ball(0,3.141,1.624,.119,.176,.119,Glow,10);
        for(int j=0;j<6;j++)
        {
            double a=j*Math.Tau/6;
            double x=.468*Math.Cos(a),z=1.624+.468*Math.Sin(a);
            m.Rod(new(0,3.536,1.624),new(x,3.309,z),.022,Gold,6);
            m.Cyl(x,3.266,z,.086,.096,Gold,8,.057);
            m.Ball(x,3.15,z,.084,.139,.084,Glow,8);
        }
    }
    private void Balustrade(double x,double z,double length,double angle)
    {
        var rail=scene.Batch(m.Site);
        rail.Origin=m.Origin+new Vector3D(x,0,z);
        rail.Yaw=angle;
        rail.Box(0,.158,0,length,.123,.108,Iron);
        rail.Box(0,.817,0,length,.061,.106,Gold);
        for(int j=-3;j<=3;j++)
        {
            double u=length*j/6;
            rail.Cyl(u,.414,0,.032,.828,Brass,6);
            if(Math.Abs(j)==3)
            {
                rail.Cyl(u,.121,0,.084,.239,Bronze,8);
                rail.Ball(u,.873,0,.07,.091,.07,Gold,8);
            }
            if(j==3)continue;
            double half=length/12;
            rail.Rod(new(u,.218,0),new(u+half,.796,0),.014,Brass,6);
            rail.Rod(new(u+half,.796,0),new(u+half*2,.218,0),.014,Brass,6);
        }
    }
}
