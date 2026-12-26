using System.Windows.Media.Media3D;
using static System.Math;

namespace Atelier;

// 每格都是同一座工坊中的一台机器。管线抵达地块边界，传动件的转动包络则留在基座内。
internal static partial class Borough
{
    const string Ink="#132738",Core="#0F1C2A",Iron="#2C4658",Steel="#476773",Plate="#365262",
        Bronze="#A35F34",Brass="#CA8543",Gold="#E9B866",Edge="#FFE0A0",Clay="#C97642",
        Ivory="#EEDAB3",Ruby="#B44031",Teal="#26888A",Jade="#5BAF9C",Petrol="#1C5968",
        Mahogany="#7F422E",Turquoise="#71CDC5",Light="#FFF1CF";
    static readonly string[] Glaze=[Teal,Petrol,Steel,Jade,"#356E85","#4C8992"];
    static readonly string[] Panels=[Ivory,Brass,Teal,Clay,"#D9BF93","#69AEA6"];
    static readonly int[] Signs=[-1,1];
    static Point3D P(double x,double y,double z)=>new(x,y,z);

    public static void Build(CityScene s)
    {
        MeshKit? batch=null;
        int count=0;
        foreach(var c in s.Map.Cells)
        {
            if(c.Kind is <2 or >10)continue;
            if(batch==null || count%20==0)batch=s.Batch();
            count++;
            batch.Yaw=c.Facing*90d;batch.Origin=P(c.CX,0,c.CZ);
            new Lot(s,c,batch).Construct();
        }
    }

    sealed partial class Lot
    {
        readonly CityScene Scene;
        readonly Cell C;
        readonly MeshKit M;
        readonly int V,L;
        readonly bool D;
        readonly string Enamel,PanelColor,Lamp,Aqua,Fire,Glow;
        public Lot(CityScene scene,Cell cell,MeshKit mesh)
        {
            Scene=scene;C=cell;M=mesh;L=cell.Level;D=scene.Detail;
            int a=unchecked((cell.X*73856093)^(cell.Z*19349663)^(cell.Kind*83492791));
            V=(a^(a>>>13))&0xffff;
            Enamel=Glaze[V%Glaze.Length];PanelColor=Panels[V/7%Panels.Length];
            Lamp=C.Operating?scene.Night?"!#FFB762":"!#FFE8A8":Iron;
            Aqua=C.Operating?scene.Night?"!#5CE7DE":"!#9FEEDA":Steel;
            Fire=C.Operating?scene.Night?"!#FF762C":"!#FFAF41":Mahogany;
            Glow=C.Operating&&scene.Night?"!#EFA14A":Edge;
        }
        public void Construct()
        {
            Base();
            if(!C.Operating){Foundations();return;}
            switch(C.Kind)
            {
                case 2:House();break;
                case 3:Market();break;
                case 4:Mill();break;
                case 5:Power();break;
                case 6:Waterworks();break;
                case 7:Station();break;
                case 8:Park();break;
                case 9:Civic();break;
                case 10:HighRise();break;
            }
        }
        void Base()
        {
            M.Box(0,.051,0,3.57,.109,3.57,Iron);
            M.Box(0,.132,0,3.37,.066,3.37,Plate);
            Mat(0,.17,0,2.91,2.91,Core);
            for(int i=0;i<4;i++)
            {
                var next=Scene.Map.Neighbour(C,(C.Facing+i)&3);
                bool transposed=(i&1)==1;
                int side=i>1?-1:1;
                void Stripe(double dist,double across,double h,double width,double depth,string color)
                {
                    if(transposed)Mat(side*dist,h,across,depth,width,color);
                    else Mat(across,h,side*dist,width,depth,color);
                }
                if(next is {Kind:1})
                {
                    Stripe(1.62,0,.176,.84,.36,Ink);
                    foreach(int t in Signs)Stripe(1.62,t*.3,.182,.065,.36,Gold);
                }
                else if(next is {Kind:>=2})
                {
                    // 两块工坊之间的管道在格子边缘对接，颜色和高低不随朝向改变。
                    foreach(int t in Signs)
                    {
                        double offset=t*.135;
                        var a=transposed?P(side*1.14,.26,offset):P(offset,.26,side*1.14);
                        var b=transposed?P(side*1.8,.26,offset):P(offset,.26,side*1.8);
                        Beam(a,b,.105,t>0?Gold:Clay);
                    }
                    M.Box(transposed?1.64*side:0,.275,transposed?0:1.64*side,
                        transposed?.095:.611,.262,transposed?.611:.095,Steel);
                }
                else Stripe(1.62,0,.174,.697,.045,Brass);
                double x=side*1.525,z=(i==0||i==3?1:-1)*1.525;
                if(D)
                {
                    M.Box(x,.21,z,.305,.103,.305,Ink);
                    Drum(x,.262,z,.096,.096,.061,6,Gold);
                    Mat(x,.325,z,.112,.023,Core);
                }
                else Mat(x,.175,z,.16,.16,Gold);
            }
        }
        void Mat(double x,double y,double z,double w,double d,string color)
        {
            double l=x-w*.5,r=x+w*.5,a=z-d*.5,b=z+d*.5;
            M.Quad(P(l,y,b),P(r,y,b),P(r,y,a),P(l,y,a),color);
        }
        static void Skin(MeshKit m,Point3D p,Vector3D u,Vector3D v,string color)
            =>m.Quad(p-u-v,p+u-v,p+u+v,p-u+v,color);
        void Panel(double x,double y,double z,double w,double h,string paint)
            =>Skin(M,P(x,y,z),new(w*.5,0,0),new(0,h*.5,0),paint);
        // 开口管和梁的两端都埋在支架中，省去端盖。
        void Beam(Point3D from,Point3D to,double r,string color,MeshKit? part=null)
        {
            var m=part??M;
            var dir=to-from;dir.Normalize();
            var u=Vector3D.CrossProduct(dir,Abs(dir.Y)>.96?MeshKit.Axis(2):MeshKit.Axis(1));u.Normalize();u*=r;
            var v=Vector3D.CrossProduct(dir,u);
            var mid=from+(to-from)*.5;var half=(to-from)*.5;
            Skin(m,mid+u,v,half,color);Skin(m,mid-u,half,v,color);
            Skin(m,mid+v,half,u,color);Skin(m,mid-v,u,half,color);
        }
        void Pipe(Point3D a,Point3D b,double radius,string color)
        {
            if(D)M.Rod(a,b,radius,color,8);
            else Beam(a,b,radius*.91,color);
        }
        void Drum(double x,double y,double z,double r,double top,double h,int n,string paint,bool cap=true)
        {
            double delta=Tau/n;
            Point3D At(int k,double rad,double height)=>P(x+rad*Sin(delta*k),height,z+rad*Cos(delta*k));
            for(int k=0;k<n;k++)
            {
                var a=At(k,r,y);var b=At(k+1,r,y);
                if(top==0){M.Tri(a,b,P(x,y+h,z),paint);continue;}
                var c=At(k+1,top,y+h);var d=At(k,top,y+h);
                M.Quad(a,b,c,d,paint);
                if(cap)M.Tri(d,c,P(x,y+h,z),paint);
            }
        }
        void Crate(double x,double y,double z,double w,string paint=Mahogany)
        {
            M.Box(x,y+.416*w,z,w,.832*w,w,paint);
            M.Box(x,y+.42*w,z,w+.041,.132*w,w+.041,Gold);
            if(D)M.Box(x,y+.417*w,z,.08*w,.85*w,w+.036,Brass);
        }
        void Foundations()
        {
            M.Box(0,.245,0,2.715,.151,2.646,Steel);
            Mat(0,.322,0,2.418,2.391,Core);
            foreach(int t in Signs)
            {
                M.Box(t*1.17,.84,-1,.156,1.129,.162,Gold);
                M.Box(0,.409,t*1.21,2.629,.205,.107,Bronze);
                Beam(P(t*1.17,.3,-1),P(-t*1.17,1.26,-1),.064,Iron);
                M.Box(t*1.17,.461,1.19,.192,.501,.2,Brass);
            }
            M.Box(0,1.36,-1,2.641,.215,.196,Steel);
            for(int i=-3;i<=3;i++)
                M.Quad(P(i*.352-.115,1.258,-.892),P(i*.352+.062,1.258,-.892),P(i*.352+.165,1.46,-.892),P(i*.352-.012,1.46,-.892),Gold);
            Crate(.705,.328,.152,.623);Crate(.709,.856,.154,.455,Ink);
            Cog(-.437,.444,.154,.626,8,0,Gold,true);
        }
    }
}
