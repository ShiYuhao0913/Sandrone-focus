using System.Windows.Media.Media3D;
using static System.Math;

namespace Atelier;

internal static partial class RailJourney
{
    private const string Iron="#142938",Slate="#335368",Blue="#1A405E",Jade="#146668",
        Brass="#B2733F",Gold="#F1BA66",Cream="#FFE0AB",Lacquer="#842D41",Timber="#875136",
        Signal="!#78F3F0",Honey="!#FFB944";
    // 背面检修灯和卡扣略宽于轿厢本体，承梁也须让出井口下方的整个扫掠圆柱。
    private const double Well=.52/H,Collar=.57/H;

    // 圆台只占井口，桥面和站台都按圆弧留空，保证圆台升降不会穿过楼板。
    private static void Gallery(MeshKit m,double length)
    {
        const double edge=.584;
        double Reach(double z)=>Min(length/2,Sqrt(Well*Well-z*z));
        for(int i=-10;i<10;i++)
        {
            double u=edge*i/10,v=edge*(i+1)/10;
            var p=new Point3D(Reach(u),0,u);var q=new Point3D(Reach(v),0,v);
            m.Quad(p,q,new(length-q.X,0,v),new(length-p.X,0,u),i%2==0?Slate:Blue);
        }
        double end=Min(length/2,Reach(edge)+.064);
        foreach(int sign in Sides)
        {
            double z=sign*edge;
            var a=new Point3D(end,.438,z);var b=new Point3D(length-end,.438,z);
            m.Box(length/2,-.08,z,length-2*end,.16,.073,Brass);
            foreach(double x in new[]{a.X,b.X})
            {
                m.Box(x,.22,z,.058,.44,.058,Gold);
                m.Ball(x,.45,z,.05,.05,.05,Signal,8);
                m.Rod(new(x,-.08,z),new(x,-1.15/H,z),.046,Slate);
            }
            m.Rod(a,b,.029,Gold);
            m.Rod(new(a.X,.16,z),new(b.X,.16,z),.024,Slate);
        }
    }

    private static void Viaduct(MeshKit m,double length,string light)
    {
        const double overrun=3.52;
        double span=length+overrun*2;
        int bays=(int)Ceiling(span/1.32);
        foreach(int side in Sides)
        {
            double z=.46*side;
            m.Box(length/2,-.47,z,span,.08,.083,Gold);
            m.Box(length/2,-.682,.632*side,span,.119,.086,Slate);
            m.Box(length/2,-.653,.685*side,span,.027,.023,Gold);
            m.Box(length/2,-1.016,.632*side,span,.097,.083,Blue);
            for(int i=0;i<bays;i++)
            {
                double x=span*i/bays-overrun,j=span*(i+.5)/bays-overrun,k=span*(i+1d)/bays-overrun;
                var bottom=new Point3D(j,-1.017,.632*side);
                m.Rod(new(x,-.683,bottom.Z),bottom,.033,Brass,4);
                m.Rod(bottom,new(k,-.683,bottom.Z),.033,Brass,4);
                if(i%3==0)m.Box(j,-1.013,.68*side,.164,.052,.02,Signal);
            }
        }
        for(int n=0;n<=3*bays;n++)
            m.Box(span*n/(3*bays)-overrun,-.567,0,.155,.114,1.366,n%4==0?Brass:Timber);
        foreach(double end in new[]{-overrun,length+overrun})
        {
            m.Box(end,-.404,0,.122,.42,1.195,Iron);
            m.Box(end,-.203,0,.152,.071,1.226,Brass);
            foreach(int side in Sides)m.Box(end,-.129,side*.425,.074,.113,.166,Honey);
        }
        Platform(m,0,light);Platform(m,length,light);
        // 拉索放在背侧，过站的车顶与车轮连杆均不跨过它。
        double peak=Min(5.4,2.12+length*.078);
        foreach(int side in Sides)
        {
            double x=side<0?0:length;
            m.Box(x,(peak-.91)/2,-1.085,.197,peak+.91,.214,Blue);
            m.Box(x,-.836,.18,.255,.273,2.68,Slate);
            m.Cyl(x,peak,-1.085,.203,.136,Gold,8);
            m.Cyl(x,peak+.17,-1.085,.108,.26,light,8);
            m.Cyl(x,peak+.388,-1.085,.179,.184,Brass,8,0);
            m.Rod(new(x,peak,-1.085),new(x+side*3.33,-.635,-.68),.059,Gold,6);
        }
        int spans=Max(4,(int)Ceiling(length/1.58));
        Point3D Cable(int i)=>new(length*i/spans,.25+(peak-.25)*Pow(2d*i/spans-1,2),-1.085);
        for(int i=1;i<=spans;i++)
        {
            var p=Cable(i);
            m.Rod(Cable(i-1),p,.046,Gold,6);
            if(i<spans)m.Rod(p,new(p.X,-.65,-.68),.022,Brass,5);
        }
    }

    private static void Platform(MeshKit m,double x,string light)
    {
        const double front=.795,half=1.32,edge=PlatformZ-Well;
        m.Box(x,-.082,(edge+front)/2,half*2,.164,edge-front,Slate);
        m.Box(x,-.092,front,half*2,.121,.051,Brass);
        m.Box(x,.002,front+.087,half*2,.004,.039,Gold);
        for(int i=-6;i<=6;i++)
            m.Box(x+i*.189,.002,front+.184,.124,.005,.041,Abs(i)<3?Signal:Cream);
        for(int i=1;i<=18;i++)
        {
            Point3D Lip(int k)=>new(x+Well*Sin(PI*(k/18d-.5)),0,PlatformZ-Well*Cos(PI*(k/18d-.5)));
            var a=Lip(i-1);var b=Lip(i);
            if(i==9)m.Tri(a,b,new(a.X,0,edge),Slate);
            else m.Quad(a,b,new(b.X,0,edge),new(a.X,0,edge),Slate);
            m.Rod(a,b,.012,Gold,5);
        }
        foreach(int sign in Sides)
        {
            double u=x+sign*(half-.132),v=x+sign*Collar;
            m.Box(x+sign*(half+Well)/2,-.082,(edge+PlatformZ)/2,half-Well,.164,Well,Slate);
            var anchor=new Point3D(v,-1.15/H,PlatformZ);
            m.Rod(anchor,new(v,-.844,.023),.084,Gold,6);
            m.Rod(anchor,new(v,-.117,PlatformZ),.073,Blue,6);
            m.Rod(new(v,-.11,PlatformZ),new(v,-.87,.591),.063,Brass,6);
            m.Box(u,.224,PlatformZ-.125,.054,.448,.054,Brass);
            m.Box(u,.436,1.635,.055,.053,1.188,Gold);
            m.Cyl(u,.31,1.057,.066,.62,Blue,8);
            m.Cyl(u,.667,1.057,.104,.086,Gold,8);
            m.Cyl(u,.817,1.057,.073,.217,light,8);
            m.Cyl(u,.973,1.057,.128,.098,Brass,8,.024);
            m.Box(u,.084,1.057,.166,.167,.166,Gold);
        }
    }
}
