using System.Windows.Media.Media3D;

namespace Atelier;

internal static partial class Transit
{
    // 水上线从浮岛外侧绕行。货驳和渡轮错峰出港，尾流平贴水面，船身微幅横摇。
    private static void Navigation(CityScene s)
    {
        for(int i=0;i<2;i++)
        {
            double offset=i*.689+.163;
            bool cargo=i==1;
            Pose Course(double t)=>Shipping.At((offset+t/68)*Shipping.Length,WaterY);
            var hull=s.Batch();
            var wake=s.Batch();
            Boat(hull,cargo,s.Lamp);
            foreach(int side in new[]{-1,1})
            {
                for(int k=0;k<3;k++)
                {
                    double a=-.73-.46*k,z=side*(.413+.103*k);
                    wake.Tri(new(a,.025,z),new(a-.424,.025,z+.12*side),new(a-.153,.025,z-.015*side),
                        s.Night?"#63B3BE":"#BAE9DA");
                }
            }
            s.Move(hull,c=>Course(c.GearTime).Frame(roll:2.06*Math.Sin(c.GearTime*1.73),
                y:.025*Math.Cos(offset+c.GearTime*2.11)));
            s.Move(wake,c=>Course(c.GearTime).Frame());
        }
    }

    private static void Boat(MeshKit m,bool cargo,string lamp)
    {
        double[] stations=[-1.188,-.854,.432,.897,1.304];
        double[] widths=[.207,.426,.425,.288,.019];
        Point3D Hull(int i,int side,double level)
        {
            double t=(level+.146)/.435;
            return new(stations[i]*(.879+.121*t),level+(i==4?.072:0),
                widths[i]*side*(.64+.36*t));
        }
        for(int i=0;i<stations.Length-1;i++)
        {
            foreach(int side in new[]{-1,1})
            {
                void Plank(double low,double high,string color)=>m.Quad(Hull(i,side,low),
                    Hull(i+1,side,low),Hull(i+1,side,high),Hull(i,side,high),color);
                Plank(-.146,.089,Red);
                Plank(.089,.251,cargo?Iron:Green);
                Plank(.251,.289,Gold);
            }
            m.Quad(Hull(i,1,.289),Hull(i+1,1,.289),Hull(i+1,-1,.289),Hull(i,-1,.289),cargo?Wood:Cream);
        }
        foreach(int end in new[]{0,4})
            m.Quad(Hull(end,-1,-.146),Hull(end,1,-.146),Hull(end,1,.289),Hull(end,-1,.289),Iron);
        m.Box(-.509,.357,0,.682,.149,.619,Wood);
        m.Box(-.509,.526,0,.604,.22,.549,Cream);
        m.Box(-.509,.539,0,.638,.132,.577,lamp);
        foreach(double x in new[]{-.804,-.615,-.407,-.214})
            m.Box(x,.541,0,.049,.17,.593,Blue);
        m.Box(-.509,.674,0,.73,.082,.663,Brick);
        m.Cyl(-.54,.864,0,.09,.36,Iron,8);
        m.Cyl(-.54,.977,0,.098,.079,Brass,8);
        m.Cyl(-.54,1.053,0,.113,.065,Red,8);
        m.Cyl(.918,.722,0,.022,.8,Gold,6);
        m.Ball(.918,1.128,0,.045,.051,.045,lamp,6);
        m.Tri(new(.92,1.078,0),new(.542,.989,0),new(.92,.907,0),Red);
        if(cargo)
        {
            for(int i=0;i<2;i++)
                for(int j=0;j<2;j++)
                {
                    var x=.082+.407*i;var z=-.17+.34*j;
                    m.Box(x,.47,z,.382,.352,.307,i==j?Brass:Brick);
                    m.Box(x,.47,z,.057,.369,.32,Iron);
                }
            m.Box(.297,.808,0,.558,.302,.452,Green);
            m.Box(.297,.808,0,.064,.321,.474,Gold);
        }
        else
        {
            for(int i=0;i<3;i++)
                foreach(int d in new[]{-1,1})
                {
                    m.Cyl(.012+i*.36,.558,d*.256,.023,.54,Brass,5);
                    m.Box(.09+i*.27,.414,d*.23,.197,.183,.114,Wood);
                }
            m.Box(.352,.844,0,1.018,.065,.645,Blue);
            m.Box(.352,.888,0,.875,.038,.464,Brass);
        }
        foreach(int d in new[]{-1,1})
            m.Torus(-.492,.371,d*.426,.119,.033,Brick,2,12,5);
    }
}
