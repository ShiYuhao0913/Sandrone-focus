using System.Windows.Media.Media3D;
using static System.Math;

namespace Atelier;
internal static partial class Borough
{
    sealed partial class Lot
    {
        Point3D World(Point3D p)
        {
            double a=M.Yaw*PI/180;
            return new(C.CX+p.X*Cos(a)+p.Z*Sin(a),p.Y,C.CZ+p.Z*Cos(a)-p.X*Sin(a));
        }
        MeshKit Turning(Point3D center,bool horizontal,double speed,double phase=0)
        {
            if(speed==0 || !C.Operating)return M;
            var part=Scene.Batch();
            part.Origin=M.Origin;part.Yaw=M.Yaw;
            int sign=horizontal || C.Facing<2?1:-1;
            Scene.Spin(part,World(center),horizontal?1:(C.Facing&1)==0?2:0,speed*sign,phase*sign);
            return part;
        }
        MeshKit Slider(double range,double phase,double speed=60)
        {
            var part=Scene.Batch();
            part.Origin=M.Origin;part.Yaw=M.Yaw;
            var transform=new TranslateTransform3D();
            Scene.Move(part,s=>{transform.OffsetY=range*Sin(s.GearTime*speed*PI/180+phase);return transform;});
            return part;
        }

        // 节圆半径除以齿数决定齿宽。对应齿数的轮以相同线速度、相反的角速度工作。
        MeshKit Cog(double x,double y,double z,double pitch,int teeth,double speed,string color,
            bool flat=false,double phase=0,double thickness=.19,bool spokes=true)
        {
            var p=P(x,y,z);
            var m=Turning(p,flat,speed,phase);
            if(color==Gold)color=Scene.Night?"!#AE713D":(V%5) switch{0=>"#DB9F54",1=>"#E5AC6B",2=>"#F7C781",3=>"#E9AD58",_=>Gold};
            var u=MeshKit.Axis(0);
            var v=flat?-MeshKit.Axis(2):MeshKit.Axis(1);
            var w=flat?MeshKit.Axis(1):MeshKit.Axis(2);
            var half=w*(thickness*.5);
            double step=Tau/teeth;
            double outer=pitch*(1+.84/teeth),root=pitch*(1-1.03/teeth),inner=pitch*.687;
            Vector3D Ray(double a)=>u*Cos(a)+v*Sin(a);
            for(int i=0;i<teeth;i++)
            {
                double a=i*step;
                var left=p+Ray(a-.269*step)*root;var right=p+Ray(a+.269*step)*root;
                var l=p+Ray(a-.148*step)*outer;var r=p+Ray(a+.148*step)*outer;
                var prev=p+Ray(a-.731*step)*root;
                // 轮圈两侧共用内环分段，相邻齿之间留出齿槽。
                var leftIn=p+Ray(a-.269*step)*inner;
                var rightIn=p+Ray(a+.269*step)*inner;
                var prevIn=p+Ray(a-.731*step)*inner;
                void PanelPair(Point3D p0,Point3D p1,Point3D p2,Point3D p3,string face)
                {
                    m.Quad(p0+half,p1+half,p2+half,p3+half,face);
                    if(!flat || D)m.Quad(p3-half,p2-half,p1-half,p0-half,face);
                }
                void EdgeWall(Point3D start,Point3D finish,string shade)
                    =>m.Quad(start-half,finish-half,finish+half,start+half,shade);
                PanelPair(left,l,r,right,Scene.Night?"!#D89247":color);
                PanelPair(left,right,rightIn,leftIn,color);
                PanelPair(prev,left,leftIn,prevIn,color);
                EdgeWall(prev,left,Bronze);EdgeWall(left,l,Brass);EdgeWall(l,r,Glow);EdgeWall(r,right,Bronze);
                EdgeWall(rightIn,leftIn,Mahogany);EdgeWall(leftIn,prevIn,Mahogany);
                if(D || Scene.Night)
                {
                    var a1=Ray(a-.5*step);var a2=Ray(a+.5*step);
                    m.Quad(p+a1*(inner+.088*pitch)+half*1.06,p+a2*(inner+.088*pitch)+half*1.06,
                        p+a2*(inner+.043*pitch)+half*1.06,p+a1*(inner+.043*pitch)+half*1.06,Glow);
                    if(D && pitch>.72)
                    {
                        var dot=p+Ray(a)*(.813*pitch)+half*1.035;
                        Skin(m,dot,Ray(a)*(.022*pitch),Ray(a+Tau*.25)*(.022*pitch),Ink);
                    }
                }
            }
            if(!spokes)return m;
            int count=teeth>=12?6:4;
            for(int i=0;i<count;i++)
            {
                double angle=i*Tau/count;
                var axis=Ray(angle);var across=Ray(angle+.25*Tau);
                var a=p+axis*(.166*pitch);var b=p+axis*(.731*pitch);
                var da=across*(.089*pitch);var db=across*(.057*pitch);var h=half*.76;
                m.Quad(a-da+h,b-db+h,b+db+h,a+da+h,color);
                if(!flat||D)m.Quad(a+da-h,b+db-h,b-db-h,a-da-h,color);
                m.Quad(a-da-h,b-db-h,b-db+h,a-da+h,Bronze);
                m.Quad(a+da+h,b+db+h,b+db-h,a+da-h,Brass);
                if(D)Skin(m,p+axis*(pitch*.434)+h*1.03,axis*(pitch*.2),across*(pitch*.016),Edge);
            }
            m.Rod(p-half*1.2,p+half*1.2,.237*pitch,Gold,D?12:7);
            if(D)m.Rod(p-half*1.52,p+half*1.52,.161*pitch,Ink,8);
            m.Rod(p-half*1.63,p+half*1.63,.102*pitch,D || Scene.Night?Aqua:Ink,6);
            return m;
        }

        // 环形零件以局部坐标生成，可倾斜成拱架、表圈或悬浮在轴上的球仪。
        static void Rim(MeshKit m,Point3D p,Vector3D u,Vector3D v,double r,double inner,double depth,
            string surface,string side,int count=16,double sweep=Tau)
        {
            var half=Vector3D.CrossProduct(u,v)*(depth*.5);
            Vector3D Unit(int i)=>u*Cos(i*sweep/count)+v*Sin(i*sweep/count);
            var a=Unit(0);
            for(int i=1;i<=count;i++)
            {
                var b=Unit(i);
                var l=p+a*r;var h=p+b*r;var k=p+b*inner;var j=p+a*inner;
                m.Quad(l+half,h+half,k+half,j+half,surface);m.Quad(j-half,k-half,h-half,l-half,surface);
                m.Quad(l-half,h-half,h+half,l+half,side);m.Quad(k-half,j-half,j+half,k+half,side);
                a=b;
            }
        }
        void Hoist(double x,double y,double z,double drop)
        {
            if(drop<=0)return;
            var hook=Slider(.139,V%7);
            int dir=V%2==0?1:-1;
            double low=y-drop;
            foreach(int t in Signs)
            {
                hook.Box(x+t*.064,y-drop*.5+.12,z,.032,drop+.24,.038,Ink);
                Beam(P(x+t*.12,low,z),P(x+t*.255,low-.168,z),.052,Gold,hook);
                Beam(P(x+t*.255,low-.168,z),P(x+t*.073,low-.366,z),.045,Bronze,hook);
            }
            hook.Box(x,low+.067,z,.331,.24,.272,Brass);
            hook.Box(x+.075*dir,low+.063,z+.151,.126,.124,.037,Fire);
        }
    }
}
