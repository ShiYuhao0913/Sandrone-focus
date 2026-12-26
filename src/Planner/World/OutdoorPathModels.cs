using System.Windows.Media.Media3D;
using static System.Math;

namespace Atelier;

internal static partial class OutdoorPath
{
    private const string Bronze="#A15C38",Steel="#2B4B65",Onyx="#152B40",Gold="#F2BC67",
        Aqua="#188389",Glow="!#87F5EA",Amber="!#FFCA6F";

    private static void AttachWalkway(TravelPath path,Landing landing)
    {
        Model3DGroup? owner=null;
        path.OnFrame((scene,extra,_)=>{
            if(owner==extra)return;
            owner=extra;
            var m=new MeshKit(-1);
            var steps=landing.Walk;
            bool deck=steps[0].Height>1;
            double width=deck?.353:landing.Radius*.81;
            Vector3D Edge(int i)
            {
                var tangent=steps[Min(i+1,steps.Length-1)].Feet-steps[Max(i-1,0)].Feet;
                var normal=new Vector3D(tangent.Z,0,-tangent.X);
                normal.Normalize();return normal*width;
            }
            for(int i=1;i<steps.Length;i++)
            {
                if(steps[0]==Porch && i<5)continue;
                var start=steps[i-1].Feet;var end=steps[i].Feet;
                var delta=end-start;
                var d=new Vector3D(delta.X,0,delta.Z);
                double length=d.Length;
                d.Normalize();
                if(i==steps.Length-1)
                {
                    double cut=Min(length*.90,landing.Radius*.67);
                    // 与活动踏板相接的末端保持水平，避开升降盘收回时的扫掠区域。
                    end-=d*cut;
                }
                var mid=start+(end-start)*.5;
                // 相邻两跨共享截面，转角扶手不会伸到另一跨的通行区。
                var from=Edge(i-1);var to=Edge(i);
                var down=new Vector3D(0,-width*.18,0);
                m.Quad(start-from,start,end,end-to,Steel);
                m.Quad(start,start+from,end+to,end,Steel);
                m.Quad(start-from+down,end-to+down,end+to+down,start+from+down,Onyx);
                foreach(int sign in new[]{-1,1})
                {
                    var a=start+from*sign;
                    var b=end+to*sign;
                    m.Quad(a,b,b+down,a+down,Bronze);
                    m.Rod(a,b,width*.063,Gold,6);
                    if(!deck)continue;
                    var offset=new Vector3D(0,.253,0);
                    if(i==1)m.Rod(a,a+offset,.023,Bronze,6);
                    m.Rod(b,b+offset,.023,Bronze,6);
                    m.Rod(a+offset,b+offset,.027,Gold,6);
                    m.Ball(b.X,b.Y+.254,b.Z,.035,.035,.035,Glow,6);
                    m.Rod(a+down,b+down,.032,Aqua,6);
                }
                int n=Max(1,(int)(length/(width*.59)));
                for(int j=0;j<n;j++)
                {
                    double t=(j+.5)/n;
                    var p=start+(end-start)*t;
                    var right=from+(to-from)*t;
                    m.Rod(p-right*.89,p+right*.89,width*.026,j%3==1?Aqua:Bronze,4);
                }
                if(!deck)continue;
                m.Cyl(mid.X,mid.Y-.22,mid.Z,.096,.36,Bronze,6);
                m.Cyl(mid.X,mid.Y-.146,mid.Z,.144,.097,Gold,6);
            }
            m.Seal(scene,false);m.Root.Freeze();extra.Children.Add(m.Root);
        });
    }

    // 伸缩杆、横向推杆与轿厢共用同一条折线。按时刻重算行程，暂停、倒放或换景均不积累误差。
    private sealed class Mechanism(ResidentSpot[] route,double radius,bool hub)
    {
        private Model3DGroup? owner;
        private readonly MatrixTransform3D carriage=new();
        private readonly MatrixTransform3D[] pistons=route.Skip(1).Select(_=>new MatrixTransform3D()).ToArray();
        private static void Insert(CityScene scene,Model3DGroup extra,MeshKit m,Transform3D? motion=null)
        {
            m.Seal(scene,false);
            if(motion==null)m.Root.Freeze();
            else m.Root.Transform=motion;
            extra.Children.Add(m.Root);
        }

        private void Create(CityScene scene,Model3DGroup extra)
        {
            owner=extra;
            var floor=new MeshKit(-1);
            floor.Cyl(0,-.17,0,.37,.146,Steel,16,.87);
            floor.Cyl(0,-.119,0,.93,.095,Bronze,16);
            floor.Cyl(0,-.076,0,1,.061,Gold,24);
            floor.Cyl(0,-.029,0,.976,.058,Onyx,24);
            floor.Cyl(0,-.009,0,.79,.019,Aqua,20);
            floor.Gear(0,.003,0,.82,.007,16,Gold,1);
            floor.Cyl(0,.006,0,.513,.008,Steel,16);
            floor.Torus(0,.002,0,.911,.015,Glow);
            for(int i=0;i<8;i++)
            {
                double a=i*PI/4;
                floor.Box(.906*Sin(a),-.093,.906*Cos(a),.226,.102,.135,Steel,i*45);
                floor.Box(.984*Sin(a),-.103,.984*Cos(a),.14,.053,.05,i%2==0?Glow:Amber,i*45);
            }
            Insert(scene,extra,floor,carriage);
            var top=route[^1].Feet;
            var lower=route[^2].Feet;
            var rails=new MeshKit(-1);
            if(hub)
            {
                rails.Torus(top.X,top.Y-1.15,top.Z,.553,.039,Gold,1,20,6);
                rails.Torus(top.X,top.Y-1.24,top.Z,.553,.033,Steel,1,20,6);
                var offset=Front(route[^1].CameraYaw+PI/2)*.56;
                foreach(int sign in new[]{-1,1})
                {
                    var a=top+offset*sign-new Vector3D(0,1.15,0);
                    var b=lower+offset*sign+new Vector3D(0,Min(7.86,(top.Y-lower.Y)*.21),0);
                    rails.Rod(a,b,.045,Onyx,6);
                    rails.Rod(a+offset*(.061*sign),b+offset*(.061*sign),.018,Gold,5);
                    for(double y=a.Y-.3;y>b.Y;y-=1.72)
                    {
                        rails.Cyl(a.X,y,a.Z,.071,.138,Bronze,8);
                        rails.Cyl(a.X,y-.042,a.Z,.073,.021,Glow,8);
                    }
                }
            }
            var first=route[0].Feet;
            rails.Cyl(first.X,first.Y-.087,first.Z,radius*.88,.127,Steel,12);
            rails.Cyl(first.X,first.Y-.114,first.Z,radius*.97,.034,Gold,12);
            Insert(scene,extra,rails);
            for(int i=0;i<pistons.Length;i++)
            {
                var shaft=new MeshKit(-1);
                shaft.Cyl(0,.5,0,.086,1,Onyx,10);
                for(int j=0;j<4;j++)
                {
                    double r=.116-.009*j;
                    shaft.Cyl(0,.125+j*.25,0,r,.25,j%2==0?Bronze:Steel,10);
                    shaft.Cyl(0,.24+j*.25,0,r+.017,.017,Gold,10);
                }
                Insert(scene,extra,shaft,pistons[i]);
            }
        }
        public void Render(CityScene scene,Model3DGroup extra,Point3D foot)
        {
            if(extra!=owner)Create(scene,extra);
            double spread=TravelPath.Ease(Clamp((foot.Y-route[0].Feet.Y-2.18)/4.54,0,1));
            if(route.Length>2 && route[1].Feet.Y<4.0)
                spread=TravelPath.Ease(Clamp((foot.Y-route[1].Feet.Y)/3.7,0,1));
            double size=radius+(.50-radius)*spread;
            var pose=Matrix3D.Identity;
            pose.Scale(new(size,size,size));
            pose.Translate((Vector3D)foot);
            carriage.Matrix=pose;
            for(int i=0;i<pistons.Length;i++)
            {
                var a=route[i].Feet;var b=route[i+1].Feet;
                var delta=b-a;double length=delta.Length;
                var d=delta/length;
                double extension=Abs(d.Y)>.5 ? foot.Y-a.Y :
                    foot.Y>a.Y?length:foot.Y<a.Y?0:Vector3D.DotProduct(foot-a,d);
                var piston=Matrix3D.Identity;
                piston.Scale(new(1,Clamp(extension,.00001,length),1));
                if(Abs(d.Y)<.5)
                    piston.Rotate(new Quaternion(Vector3D.CrossProduct(new(0,1,0),d),90));
                piston.Translate((Vector3D)a-new Vector3D(0,.094,0));
                pistons[i].Matrix=piston;
            }
        }
    }
}
