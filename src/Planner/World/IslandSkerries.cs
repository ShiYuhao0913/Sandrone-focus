using System.Windows.Media.Media3D;
using static System.Math;

namespace Atelier;

internal static partial class Island
{
    // 航标群岛放在货船航道以外、四座大桥之间。长轴顺着航线，风机对着河谷来风。
    static void Skerries(CityScene s,int stage)
    {
        var rocks=s.Batch();
        void Skerry(int index,double x,double z,double yaw,double width,double depth,int kind)
        {
            rocks.Origin=new(x,0,z);rocks.Yaw=yaw;
            double summit=kind==0?-.262:.333;
            Point3D At(int j,int ring)
            {
                double a=Tau*j/13,f=.865+.147*Sin(1.77*j+index);
                double r=ring switch{0=>.57,1=>.844*f,2=>f,_=>1.018*f};
                double h=ring switch{0=>summit,1=>summit-.175+.207*Cos(3*a+index),2=>-.46+.152*Sin(a*3),_=>-.817};
                return new(width*r*Cos(a),h,depth*r*Sin(a));
            }
            for(int j=0;j<13;j++)
            {
                int next=(j+1)%13;
                rocks.Tri(At(j,0),new(0,summit,0),At(next,0),kind==0?Iron:Pine);
                for(int k=0;k<3;k++)
                {
                    var a=At(j,k);var b=At(next,k);var c=At(next,k+1);var d=At(j,k+1);
                    string body=k==0 && kind>0?Green:k==1?Iron:Dark;
                    rocks.Tri(a,b,c,body);
                    rocks.Tri(a,c,d,k==0 && kind>0?"#547E65":j%3==0?"#687372":"#354F58");
                }
            }
            if(kind==0)return;
            void PineTree(double u,double v,double scale)
            {
                rocks.Cyl(u,.405,v,.058,.296,Walnut,6);
                for(int k=0;k<3;k++)
                    rocks.Cyl(u,.422+scale*(.304+.302*k),v,scale*(.351-.066*k),scale*.677,
                        k==0?"#1E514D":k==1?"#24766D":"#60A68A",6,0,k*24);
            }
            PineTree(-width*.411,-.089,.944);
            PineTree(-width*.281,.227,.499);
            if(kind==1 || stage<3)
            {
                PineTree(width*.17,-.082,1.282);
                PineTree(width*.419,.012,.746);
                return;
            }
            if(kind==2)Wind(s,rocks,x,z,index);
            else
            {
                rocks.Box(0,.699,0,.94,.764,.735,Brick);
                rocks.Box(0,.789,0,.975,.334,.759,s.Lamp);
                rocks.Box(0,.551,0,1.052,.11,.829,Gold);
                for(int i=-2;i<=2;i++)rocks.Box(.23*i,.772,0,.064,.521,.793,Ink);
                foreach(int k in Signs)
                {
                    double v=k*.539;
                    rocks.Quad(new(-.585,1.017,v),new(.585,1.017,v),new(.585,1.421,0),new(-.585,1.421,0),Slates);
                    rocks.Tri(new(.561*k,1.017,.539),new(.561*k,1.017,-.539),new(.561*k,1.421,0),Bronze);
                }
                rocks.Rod(new(-.612,1.422,0),new(.612,1.422,0),.052,Gold,6);
                rocks.Cyl(.773,.731,0,.178,.84,Green,8);
                rocks.Cyl(.773,1.151,0,.199,.115,Gold,8);
            }
            // 登陆梯与站房在同一局部坐标，外伸端不横跨货船航线。
            for(int i=0;i<9;i++)rocks.Box(.62+.114*i,.29-.034*i,.291,.109,.096,.445,WoodPlank(i));
            for(int i=0;i<3;i++)
            {
                double u=.671+.394*i;
                rocks.Cyl(u,-.229,.474,.041,1.082,Dark,6);
                rocks.Cyl(u,.326,.474,.058,.061,Gold,6);
            }
        }
        static string WoodPlank(int i)=>i%2==0?"#BF8857":"#916240";
        Skerry(1,12.68,-6.91,-37,1.964,.962,2);
        Skerry(2,10.65,-8.249,-27,.584,.411,0);
        Skerry(3,14.342,-5.322,-50,.576,.357,0);
        Skerry(4,6.49,-10.445,-16,1.743,.945,1);
        if(s.Estate.Occupied==0)
        {
            Skerry(5,-4.81,-10.737,12,2.161,.897,3);
            Skerry(6,-7.034,-10.033,23,.66,.489,0);
        }
        Skerry(7,-12.892,-6.67,31,2.092,1.134,1);
        Skerry(8,-14.618,-4.681,57,.744,.361,0);
        Skerry(9,-12.65,6.841,-36,2.179,.947,3);
        Skerry(10,-10.618,8.309,-23,.784,.381,0);
        Skerry(11,-14.571,5.134,-57,.879,.527,0);
        Skerry(12,-6.15,10.588,-15,2.099,1.018,2);
        Skerry(13,-3.741,11.181,-12,.776,.651,1);
        Skerry(14,6.875,10.176,19,1.419,.933,1);
        Skerry(15,12.908,6.806,37,2.108,.893,1);
    }

    static void Wind(CityScene s,MeshKit tower,double x,double z,int index)
    {
        tower.Cyl(0,.478,0,.399,.311,Dark,8,.346);
        tower.Cyl(0,.627,0,.366,.098,Gold,8);
        tower.Cyl(0,1.298,0,.306,1.325,Ivory,8,.147);
        tower.Cyl(0,1.55,0,.228,.266,Green,8,.199);
        tower.Cyl(0,1.972,0,.251,.194,Bronze,8,.235);
        var pivot=new Point3D(x,2.026,z+.401);
        var rotor=s.Batch();rotor.Origin=pivot;
        rotor.Torus(0,0,0,.845,.026,Gold,2,20,4);
        rotor.Gear(0,0,.057,.219,.111,10,Gold);
        for(int j=0;j<8;j++)
        {
            var a=j*PI/4;
            Point3D V(double r,double t,double d=0)=>new(r*Cos(a+t),r*Sin(a+t),d);
            rotor.Rod(V(.173,0),V(.935,0),.029,Ink,5);
            rotor.Quad(V(.294,0),V(.91,0),V(.91,.31,.038),V(.294,.461,.025),j%2==0?Ivory:Bronze);
        }
        var bearing=s.Batch();
        bearing.Rod(new(x,2.026,z-.162),new(x,2.026,z+.512),.078,Dark,7);
        bearing.Ball(x,2.026,z+.556,.073,.073,.073,s.Lamp,6);
        s.Spin(rotor,pivot,2,index%2==0?25:-32);
    }
}
