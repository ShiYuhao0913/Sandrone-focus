using System.Windows.Media.Media3D;
using static System.Math;

namespace Atelier;
internal static partial class Borough
{
    sealed partial class Lot
    {
        // 居住舱围绕立轴展开，共用顶部的大型上弦轮。每层是一圈带舷窗的黄铜舱。
        void House()
        {
            int n=D?16:10;
            double z=-.065;
            double floor=.542+V%3*.082;
            double total=.45+floor*L;
            Drum(0,.174,z,1.414,1.328,.221,n,Ink);
            Drum(0,.395,z,1.328,1.227,.081,n,Gold);
            for(int j=0;j<L;j++)
            {
                double y=.476+j*floor;
                Drum(0,y,z,1.19,1.19,floor-.106,n,j==1?PanelColor:Enamel,false);
                Drum(0,y+floor-.106,z,1.264,1.264,.108,n,j==L-1?Ink:Brass,j==L-1);
                for(int k=0;k<n;k++)
                {
                    double a=(k+.5)*Tau/n;
                    var outwards=new Vector3D(Sin(a),0,Cos(a));
                    var along=new Vector3D(Cos(a),0,-Sin(a));
                    var p=P(0,y+floor*.441,z)+outwards*(1.19*Cos(PI/n)+.014);
                    var h=MeshKit.Axis(1)*(floor*.184);
                    var w=along*(1.19*Sin(PI/n)*.593);
                    Skin(M,p,w*1.19,h*1.342,Ink);
                    Skin(M,p+.012*outwards,w,h,(k+j+V)%4==0?Petrol:Lamp);
                    if(D)Skin(M,p+.022*outwards,w*.071,h*1.03,Brass);
                }
            }
            for(int i=0;i<(D?8:4);i++)
            {
                double a=i*Tau/(D?8:4);
                double x=1.247*Sin(a);double q=z+1.247*Cos(a);
                M.Box(x,.5*total+.229,q,.126,total-.39,.124,Gold,180*a/PI);
                if(D)M.Box(x,.555,q,.217,.234,.196,Bronze,180*a/PI);
            }
            Drum(0,total+.03,z,.659,.424,.462,n,Bronze);
            Cog(0,total+.18,z,1.302,14,16+(V%4)*2,Gold,true);
            Drum(0,total+.449,z,.451,.433,.236,8,V%2==0?Teal:Ivory);
            Drum(0,total+.676,z,.48,.198,.214,8,Brass);
            if(L>=2)
            {
                Drum(0,total+.88,z,.123,.123,.26,7,Aqua);
                Drum(0,total+1.132,z,.175,.053,.166,7,Gold);
            }
            if(L>=3)for(int t=-1;t<=1;t+=2)
            {
                double x=1.211*t;
                M.Box(x,(total+.97)*.5,-1.184,.322,total+.61,.348,Ink);
                M.Box(x,total+.554,-1.184,.377,.249,.422,Brass);
                M.Box(x,total+.706,-1.184,.247,.097,.263,Lamp);
                if(D)Pipe(P(x,total,-1.179),P(x*.71,total,-.789),.06,Gold);
            }
            M.Box(0,.644,1.196,.659,.848,.428,Ink);
            M.Box(0,1.04,1.228,.784,.108,.519,Brass);
            Panel(0,.63,1.421,.452,.639,PanelColor);
            Panel(0,.782,1.432,.351,.107,Lamp);
            if(D)M.Rod(P(0,.596,1.421),P(0,.596,1.469),.091,Gold,8);
        }

        // 交易站将零件送上回转货盘，再交给门吊。起重钳随上弦节奏升降。
        void Market()
        {
            double h=1.926+L*.373+V%3*.095;
            Drum(0,.171,0,1.468,1.479,.238,12,Iron);
            Drum(0,.409,0,1.335,1.34,.147,12,Ink);
            var table=Cog(0,.614,0,1.292,14,-14,Brass,true,0,.214);
            table.Cyl(0,.703,0,1.067,.174,Petrol,12);
            for(int k=0;k<4+L;k++)
            {
                double a=k*Tau/(4+L),x=.737*Sin(a),z=.737*Cos(a);
                double q=.283+.076*((V+k)%3);
                table.Box(x,.791+q*.5,z,.391,q,.453,k%2==0?PanelColor:Clay,a*180/PI);
                table.Box(x,.791+.51*q,z,.415,.073,.48,Gold,a*180/PI);
            }
            foreach(int t in Signs)
            {
                double x=1.431*t;
                M.Box(x,.585,0,.367,.829,.749,Ink);
                M.Box(x,.6,0,.406,.146,.816,Brass);
                M.Box(x,h*.5+.365,0,.237,h-.362,.362,Enamel);
                M.Box(x,h-.191,0,.363,.381,.53,Gold);
                foreach(int d in Signs)Beam(P(x,.261,d*1.159),P(x,h-.184,0),.088,Iron);
                M.Box(x,h+.373,0,.321,.158,.591,Brass);
                if(D)
                {
                    Panel(x,h*.527+.443,.198,.073,h-.974,Gold);
                    M.Rod(P(x,h-.197,.251),P(x,h-.197,.293),.103,Ink,8);
                }
            }
            M.Box(0,h,0,3.22,.404,.461,Petrol);
            M.Box(0,h+.207,0,3.262,.107,.597,Gold);
            M.Box(0,h-.21,0,3.203,.097,.576,Bronze);
            for(int j=-3;j<=3;j++)
            {
                int d=j%2==0?1:-1;
                Beam(P(j*.426-.203,h+.162*d,.252),P(j*.426+.203,h-.162*d,.252),.035,Gold);
            }
            double shift=.668*(V%2==0?1:-1);
            M.Box(shift,h+.027,0,.518,.663,.761,Clay);
            M.Box(shift,h+.045,0,.286,.734,.79,Iron);
            Panel(shift,h+.058,.404,.148,.146,Aqua);
            Hoist(shift,h-.24,0,h-2.024);
            if(L>=2)
            {
                Crate(-1.05,.174,-1.214,.543);
                Crate(-1.047,.63,-1.214,.449,Enamel);
                Crate(.919,.174,-1.232,.529,Enamel);
                M.Box(-shift,h+.556,0,.209,.783,.244,Iron);
                M.Rod(P(-shift,h+.705,-.244),P(-shift,h+.705,.214),.116,Brass,6);
                Cog(-shift,h+.719,.267,.423,8,22,Gold,false,0,.123);
            }
            if(L>=3)
            {
                M.Box(-shift,h+.706,-.294,.563,.564,.286,Enamel);
                Beam(P(-shift,h+.91,-.244),P(shift,h+.382,-.233),.046,Gold);
                Beam(P(-shift,h+.91,-.244),P(-Sign(shift)*1.478,h+.404,-.233),.046,Gold);
                M.Box(-shift,h+1.07,-.293,.157,.239,.147,Fire);
            }
        }

        // 开放式配重塔。顶端槽轮、垂落的链条和往复铜锤保留通透的负空间。
        void HighRise()
        {
            double h=1.42+L*1.165+(.41*(V%5));
            double z=V%2==0?-.32:.174;
            M.Box(0,.413,0,2.618,.498,2.414,Ink);
            M.Box(0,.73,0,2.747,.142,2.535,Gold);
            M.Box(0,1.085,0,2.301,.599,2.126,Enamel);
            M.Box(0,1.424,0,2.617,.158,2.493,Iron);
            foreach(int t in Signs)
            {
                foreach(int d in Signs)
                {
                    Beam(P(t*1.048,1.406,d*.871),P(t*.293,h,z+d*.374),.121,Petrol);
                    M.Box(t*1.049,1.646,d*.863,.349,.411,.374,Brass);
                }
                Beam(P(t*1.053,1.397,-.895),P(t*.314,h-.287,z+.319),.071,Brass);
                Beam(P(t*1.053,1.397,.895),P(t*.314,h-.287,z-.319),.053,Steel);
                M.Box(t*.829,(h+1.407)*.5,z,.047,h-1.345,.055,Gold);
                double distance=(h-1.41)*.208;
                var sled=Slider(distance,(t==-1?PI:0)+V%5);
                var y=(h+1.41)*.5;
                sled.Box(t*.829,y,z,.347,.932,.433,t<0?Clay:PanelColor);
                sled.Box(t*.829,y,z,.41,.127,.467,Gold);
                for(int k=-1;k<=1;k++)Panel(t*(.629+.154*k),1.1,1.071,.082,.356,Lamp);
            }
            // 同一套底架随方位装配三种头部，保留配重和槽轮的轮廓，拉开远景高低差。
            int model=(V/11)%3;
            if(model==1){Orrery(h);return;}
            if(model==2)
            {
                Drum(0,1.501,0,.462,.303,h-1.493,8,Ink);
                Drum(0,1.671,0,.495,.477,.253,8,Aqua);
                for(int i=1;i<=L;i++)
                {
                    double y=1.625+(h-1.743)*i/(L+1);
                    Drum(0,y,0,.508,.47,.117,8,Glow);
                }
                M.Box(0,h-.145,0,1.331,.223,1.49,Enamel);
                Drum(0,h+.049,0,.471,.224,.559,8,Brass);
                z=.066;
            }
            M.Box(0,h,z,1.237,.346,1.092,Iron);
            M.Rod(P(0,h,z-.973),P(0,h,z+1.162),.223,Bronze,7);
            double speed=(V%2==0?1:-1)*(12+V%5);
            Cog(0,h,z+.86,1.254,16,speed,model==2?Clay:Gold,false,0,.265);
            if(L>=2)
            {
                var wheel=Turning(P(0,h,z-.744),false,speed);
                Rim(wheel,P(0,h,z-.744),MeshKit.Axis(0),MeshKit.Axis(1),1.049,.846,.165,Glow,Enamel);
                for(int k=0;k<4;k++)
                {
                    double a=k*PI/4;
                    Beam(P(.9*Cos(a),h+.9*Sin(a),z-.744),P(-.9*Cos(a),h-.9*Sin(a),z-.744),.073,Gold,wheel);
                }
                M.Box(0,1.048,1.174,.697,.514,.183,Ink);
                Panel(0,1.044,1.279,.573,.251,Aqua);
            }
            if(L>=3)
            {
                M.Box(0,h+.503,z,.241,1.743,.283,Steel);
                M.Box(0,h+1.427,z,1.512,.102,.417,Glow);
                M.Box(0,h+1.532,z,1.013,.141,.351,Iron);
                M.Box(0,h+1.815,z,.107,.463,.107,Gold);
                M.Box(0,h+2.061,z,.169,.165,.169,Aqua);
                foreach(int t in Signs)Beam(P(t*.689,h+1.436,z),P(0,h+1.936,z),.046,Bronze);
            }
        }
        void Orrery(double h)
        {
            double top=h+.603;
            Drum(0,h-.663,0,.535,.965,.475,8,Petrol);
            Drum(0,h-.182,0,1.099,1.078,.189,8,Bronze);
            Drum(0,h+.007,0,1.021,.68,.239,8,Iron);
            Cog(0,h+.136,0,1.269,14,10,Gold,true);
            Drum(0,h+.224,0,.257,.135,1.663,8,Brass);
            var sphere=P(0,top+.672,0);
            var ring=Turning(sphere,true,14);
            ring.Rod(sphere-new Vector3D(0,0,1.378),sphere+new Vector3D(0,0,1.378),.063,Brass,6);
            double tilt=.66;
            double c=Cos(tilt),s=Sin(tilt);
            Rim(ring,sphere,new(c,s,0),new(0,0,-1),1.427,1.296,.118,Glow,Bronze,D?24:16);
            if(L>=2)
            {
                Rim(ring,sphere,new(c,-s,0),new(0,0,-1),1.204,1.074,.142,Brass,Teal,D?24:16);
                ring.Ball(c*1.366,top+.672+s*1.366,0,.19,.19,.19,Fire,7);
                ring.Ball(-c*1.366,top+.672-s*1.366,0,.123,.123,.123,Lamp,7);
            }
            M.Ball(0,top+.672,0,.61,.61,.61,Scene.Night?Aqua:Turquoise,D?14:8);
            Drum(0,top+.577,0,.626,.626,.19,10,Gold,false);
            if(L>=3)
            {
                Drum(0,top+1.246,0,.297,.119,.537,8,Bronze);
                Drum(0,top+1.783,0,.147,.034,.495,8,Glow);
                Drum(0,top+1.69,0,.244,.183,.085,8,Aqua);
            }
        }
    }
}
