using System.Windows.Media.Media3D;
using static System.Math;

namespace Atelier;
internal static partial class Borough
{
    sealed partial class Lot
    {
        // 站台保留开放的门式钢拱，上方的信号灯与钢索可从列车视点看见。
        void Station()
        {
            double y=1.245+.161*L;
            M.Box(0,.283,0,3.07,.215,3.014,Steel);
            M.Box(0,.405,0,1.142,.102,3.254,Ink);
            for(int j=-4;j<=4;j++)Mat(0,.465,j*.38,1.104,.102,Bronze);
            foreach(int t in Signs)
            {
                M.Box(t*.333,.51,0,.076,.109,3.243,Gold);
                M.Box(t*1.004,.524,.002,.771,.26,2.957,Petrol);
                M.Box(t*.673,.686,.003,.102,.084,2.939,Edge);
                foreach(int d in Signs)
                {
                    double x=t*1.254,z=d*.983;
                    M.Box(x,(y+.609)*.5,z,.202,y-.453,.166,Iron);
                    M.Box(x,.748,z,.293,.209,.265,Brass);
                    M.Box(x,y,z,.259,.163,.239,Gold);
                    M.Box(x,y+.156,z,.112,.188,.123,d==1?Aqua:Fire);
                }
                M.Box(t*1.261,y-.109,0,.104,.149,2.483,Bronze);
                M.Box(t*.949,y-.181,0,.121,.193,2.23,Lamp);
                Rim(M,P(0,y,t*.971),MeshKit.Axis(0),MeshKit.Axis(1),1.291,1.154,.15,Gold,Petrol,D?16:10,PI);
            }
            if(L>=2)
            {
                for(int k=1;k<=7;k++)
                {
                    double a=k*PI/8;
                    M.Box(1.197*Cos(a),y+1.205*Sin(a),0,.104,.103,2.023,k%2==0?Brass:Enamel);
                }
                M.Box(.921,.846,-.054,.408,.366,.939,Clay);
                M.Box(-.992,.854,-.134,.431,.418,.814,Bronze);
            }
            if(L>=3)
            {
                M.Box(0,y+.812,.945,1.007,.306,.452,Iron);
                Panel(0,y+.812,1.181,.762,.148,Lamp);
                M.Box(0,y+1.218,0,.626,.237,1.286,Ink);
                M.Box(0,y+1.438,0,.123,.426,.124,Brass);
                Cog(0,y+1.441,0,.739,10,-21,Gold,true,0,.162);
            }
        }

        // 叶片由两条斜面折叠而成。花冠与底轮共用轴承，瓣片两侧刻意保留高光差。
        void Park()
        {
            int n=D?18:12;
            Drum(0,.171,0,1.472,1.312,.193,n,Bronze);
            Drum(0,.364,0,1.319,1.411,.174,n,Petrol);
            Drum(0,.538,0,1.273,1.273,.037,n,Aqua);
            var crown=Cog(0,.705,0,1.377,16,9,Gold,true,0,.171);
            void Petal(double a,double size,double height,string left,string right)
            {
                var d=new Vector3D(Cos(a),0,Sin(a));var w=new Vector3D(-Sin(a),0,Cos(a));
                var root=P(0,.764,0)+d*.074;
                var mid=P(0,.892+.271*height,0)+d*(.513*size);
                var tip=P(0,.871+height,0)+d*size;
                var l=mid-w*(size*.248)+new Vector3D(0,.122,0);
                var r=mid+w*(size*.248)+new Vector3D(0,.122,0);
                crown.Tri(root,l,mid,left);crown.Tri(mid,l,tip,left);
                crown.Tri(mid,r,root,right);crown.Tri(tip,r,mid,right);
                var vein=w*.028;
                crown.Quad(root-vein,root+vein,mid+vein,mid-vein,Gold);
                crown.Tri(mid-vein,mid+vein,tip,Edge);
                if(D)
                {
                    Beam(l,tip,.017,Gold,crown);
                    Beam(r,tip,.017,Edge,crown);
                }
            }
            for(int i=0;i<8;i++)
            {
                double a=i*Tau/8;
                Petal(a,1.231,.431+.098*L,Teal,Jade);
                if(L>=2)Petal(a+PI/8,.84,.85+.066*L,Turquoise,Ivory);
            }
            Drum(0,.743,0,.174,.098,.74+.099*L,8,Brass);
            Drum(0,1.408+.099*L,0,.079,.266,.24,7,Lamp);
            Drum(0,1.648+.099*L,0,.264,.032,.316,7,Fire);
            if(L>=3)
            {
                for(int i=0;i<4;i++)
                {
                    double a=i*PI/2+PI/4;
                    double x=1.882*Cos(a),z=1.882*Sin(a);
                    M.Box(x,.582,z,.127,.81,.134,Iron);
                    M.Box(x,.896,z,.233,.144,.249,Gold);
                    M.Box(x,1.073,z,.149,.229,.149,Aqua);
                }
            }
        }

        // 调压总表布置在露天底座上。仪表面向道路，指针独立往复摆动。
        void Civic()
        {
            double y=1.886+.224*L+V%2*.13;
            int n=D?28:16;
            M.Box(0,.397,0,2.965,.457,2.422,Iron);
            M.Box(0,.677,0,2.826,.167,2.316,Gold);
            M.Box(0,.853,-.03,2.328,.234,2.127,Petrol);
            foreach(int t in Signs)
            {
                Beam(P(t*.973,.801,-.846),P(t*.512,y,-.256),.169,Brass);
                Beam(P(t*.973,.801,.717),P(t*.512,y,-.256),.161,Steel);
                M.Box(t*.974,.958,.71,.512,.334,.51,Ink);
                M.Box(t*.974,1.105,.71,.361,.223,.362,Gold);
                if(L>=2)
                {
                    Pipe(P(t*1.233,.677,-.87),P(t*1.233,y+.292,-.87),.138,Clay);
                    Pipe(P(t*1.25,y+.292,-.87),P(t*.281,y+.292,-.87),.142,Gold);
                    M.Box(t*1.226,y-.165,-.866,.421,.238,.428,Aqua);
                }
            }
            M.Rod(P(0,y,-.654),P(0,y,.503),1.052,Enamel,n);
            M.Rod(P(0,y,.502),P(0,y,.544),.942,Scene.Night?"!#FFD68A":Ivory,n);
            M.Rod(P(0,y,-.686),P(0,y,-.653),.782,Iron,n);
            M.Rod(P(0,y,-.709),P(0,y,-.684),.516,Glow,n);
            M.Rod(P(0,y,-.738),P(0,y,-.707),.376,Ink,8);
            for(int t=0;t<6;t++)
            {
                double a=t*PI/3;
                var ray=new Vector3D(Cos(a),Sin(a),0);var tangent=new Vector3D(-Sin(a),Cos(a),0);
                Skin(M,P(0,y,-.739)+ray*.614,ray*.245,tangent*.059,Brass);
            }
            Cog(0,y,.133,1.321,16,-11,Gold,false,0,.368,false);
            Rim(M,P(0,y,.53),MeshKit.Axis(0),MeshKit.Axis(1),1.111,.937,.181,Brass,Ink,n);
            for(int k=0;k<=14;k++)
            {
                double a=-.208*PI+1.416*PI*k/14;
                double l=k%2==0?.101:.054;
                var axis=new Vector3D(Cos(a),Sin(a),0);var across=new Vector3D(-Sin(a),Cos(a),0);
                Skin(M,P(0,y,.556)+axis*(.899-l),axis*l,across*.039,k<3?Ruby:Ink);
            }
            var needle=Scene.Batch();
            needle.Origin=M.Origin;needle.Yaw=M.Yaw;
            needle.Tri(P(-.171,y-.212,.592),P(.169,y-.214,.592),P(0,y+.766,.592),Ruby);
            var turn=new AxisAngleRotation3D(MeshKit.Axis((C.Facing&1)==0?2:0),0);
            var spin=new RotateTransform3D(turn,World(P(0,y,.592)));
            var direction=C.Facing<2?1:-1;
            Scene.Move(needle,s=>{
                turn.Angle=direction*(33+57*Sin(s.GearTime*.534+V%8));
                return spin;
            });
            M.Rod(P(0,y,.592),P(0,y,.754),.159,Iron,8);
            M.Rod(P(0,y,.756),P(0,y,.821),.091,Gold,8);
            Panel(0,y-.546,.561,.583,.122,Ink);
            if(L>=3)
            {
                M.Box(0,y+.724,-.626,.313,1.756,.23,Brass);
                M.Box(0,y+1.572,-.626,.484,.205,.48,Iron);
                Drum(0,y+1.666,-.626,.134,.216,.344,7,Aqua);
                Drum(0,y+2.01,-.626,.226,.033,.182,7,Gold);
            }
        }
    }
}
