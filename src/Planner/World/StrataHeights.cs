using System.Windows.Media.Media3D;
using static System.Math;

namespace Atelier;

internal static partial class Strata
{
    private sealed partial class Station
    {
        private void Lantern(double x,double y,double z,double size)
        {
            m.Cyl(x,y+.103*size,z,.31*size,.206*size,Steel,6);
            m.Cyl(x,y+.54*size,z,.213*size,.812*size,Brass,6,.121*size);
            m.Cyl(x,y+.92*size,z,.429*size,.115*size,Gold,6);
            m.Cyl(x,y+1.26*size,z,.36*size,.66*size,light,6);
            for(int k=0;k<4;k++)
                m.Box(x+.306*Sin(k*PI/2)*size,y+1.263*size,z+.306*Cos(k*PI/2)*size,
                    .051*size,.72*size,.051*size,Bronze);
            m.Cyl(x,y+1.58*size,z,.47*size,.09*size,Gold,6);
            m.Cyl(x,y+1.94*size,z,.48*size,.74*size,trim,6,0);
            m.Cyl(x,y+2.293*size,z,.073*size,.21*size,Gold,6);
        }
        private void Wing(double x,int floors,string roof)
        {
            m.Box(x,.216,-.21,1.987,.432,2.622,Steel);
            m.Box(x,.34+floors*.435,-.21,1.736,floors*.87,2.436,Ecru);
            for(int i=0;i<floors;i++)
            {
                double y=.739+i*.87;
                m.Box(x,y+.411,-.21,1.838,.133,2.531,Bronze);
                foreach(int sign in Signs)
                {
                    for(int k=-1;k<=1;k++)
                    {
                        m.Box(x+.481*k,y,-.21+1.238*sign,.25,.51,.085,Coal);
                        m.Box(x+.481*k,y,-.21+1.288*sign,.16,.36,.032,(i+k)%3==0?Cyan:light);
                        m.Box(x+.87*sign,y,-.21+k*.71,.085,.495,.362,(i+k)%2==0?light:Teal);
                    }
                }
            }
            double top=.34+floors*.87;
            m.Box(x,top,-.21,2.08,.161,2.74,Brass);
            m.Cyl(x,top+.535,-.21,1.469,.942,roof,4,.566,45);
            m.Box(x,top+1.03,-.21,.892,.139,.846,Gold);
            m.Box(x,top+1.29,-.21,.36,.461,.359,Clay);
            m.Box(x,top+1.52,-.21,.495,.125,.492,Coal);
            foreach(int side in Signs)
            {
                foreach(int row in Signs)
                {
                    m.Box(x+.874*side,top/2,-.21+1.211*row,.11,top,.112,Brass);
                    m.Rod(new(x+side*1.036,top+.071,-.21+1.031*row),new(x+side*.38,top+1.01,-.21+row*.38),.038,Gold,4);
                }
            }
        }
        private void Apartments()
        {
            Wing(-1.95,finest?4:2,Teal);
            Wing(1.95,finest?3:2,Wine);
            m.Box(0,.8,-2.1,3.83,1.6,.918,Teal);
            m.Box(0,1.625,-2.1,3.96,.136,1.03,Gold);
            for(int j=-3;j<=3;j++)m.Box(j*.486,1,-2.57,.195,.52,.044,light);
            foreach(int sign in Signs)
            {
                m.Box(sign*1.86,.43,1.786,1.47,.86,1.11,Clay);
                m.Box(sign*1.86,.88,1.786,1.491,.149,1.143,Gold);
                Lantern(sign*1.86,.96,1.786,.605);
                m.Box(sign*1.86,.433,2.363,1.211,.532,.076,Teal);
                for(int j=-2;j<=2;j++)m.Box(sign*1.86+j*.222,.451,2.406,.113,.273,.056,j==0?Cyan:Brass);
            }
        }
        private void Grove(double x,double z,double height,string foliage)
        {
            m.Cyl(x,.33,z,.74,.66,Teal,8,.84);
            m.Cyl(x,.658,z,.851,.146,Gold,8);
            m.Cyl(x,height*.36+.29,z,.173,height*.72,Bronze,6);
            for(int k=0;k<3;k++)
            {
                double r=.92-.194*k;
                m.Cyl(x,height*(.5+k*.158),z,r,height*.371,k==1?Teal:foliage,8,.126);
            }
            m.Ball(x,height,z,.112,.112,.112,light,6);
        }
        private void Conservatory()
        {
            Grove(1.917,-.321,finest?4.885:3.27,"#438668");
            Grove(0,-1.98,3.594,Mint);
            if(finest)
            {
                m.Cyl(-1.935,.37,-.317,.996,.74,Steel,10);
                m.Cyl(-1.935,.822,-.317,1.017,.201,Gold,10);
                m.Cyl(-1.935,1.621,-.317,.94,1.4,Glass,10);
                m.Ball(-1.935,2.312,-.317,.945,1.687,.945,Teal,12);
                m.Cyl(-1.935,2.323,-.317,1.021,.156,Gold,10);
                m.Cyl(-1.935,1.567,-.317,.957,.064,Gold,10);
                for(int i=0;i<8;i++)
                {
                    double a=i*PI/4;
                    Point3D P(double r,double y)=>new(-1.935+r*Sin(a),y,-.317+r*Cos(a));
                    m.Rod(P(.944,.892),P(.944,2.313),.057,Gold,4);
                    m.Rod(P(.944,2.313),P(.67,3.556),.057,Gold,4);
                    m.Rod(P(.67,3.556),P(.071,4.051),.057,Gold,4);
                }
                Lantern(-1.935,3.86,-.317,.52);
            }
            else Grove(-1.935,-.317,2.76,Teal);
            foreach(int side in Signs)
            {
                double x=side*1.76;
                m.Cyl(x,.228,1.981,.79,.456,Brass,8);
                m.Ball(x,.542,1.981,.718,.69,.718,Mint,8);
                for(int i=0;i<5;i++)
                {
                    double a=Tau*i/5;
                    m.Ball(x+.47*Sin(a),1.025,1.981+.47*Cos(a),.181,.146,.181,i%2==0?Ecru:Wine,5);
                }
            }
        }
        private void Institute()
        {
            foreach(int sign in Signs)
            {
                double x=sign*1.964,h=finest && sign>0?3.18:2.099;
                Drum(x,0,h,Orchid,Cyan);
                m.Ball(x,h+.144,0,.726,.893,.726,Glass,10);
                m.Cyl(x,h+1.137,0,.173,.332,Gold,6);
                if(!finest)continue;
                var rotor=Rotor(x,h+.613,0,1,sign*27);
                rotor.Torus(x,h+.613,0,.898,.061,Gold,1,16,4);
                rotor.Ball(x+.898,h+.613,0,.15,.15,.15,Cyan,6);
                rotor.Ball(x-.898,h+.613,0,.108,.108,.108,light,6);
                m.Cyl(x,h+1.289,0,.326,.095,Gold,6);
                m.Cyl(x,h+1.612,0,.146,.63,Cyan,6,.032);
            }
            m.Box(0,1.02,-1.997,4.12,2.04,1.209,Steel);
            m.Box(0,1.13,-1.997,4.174,.563,1.247,Cyan);
            m.Box(0,2.077,-1.997,4.236,.143,1.36,Gold);
            for(int i=-2;i<=2;i++)
            {
                m.Box(i*.897,1.09,-1.997,.107,1.979,1.322,Bronze);
                m.Cyl(i*.897,2.404,-1.997,.259,.55,Orchid,6);
                m.Cyl(i*.897,2.69,-1.997,.306,.101,Gold,6);
            }
            foreach(int sign in Signs)Lantern(sign*1.781,0,1.947,.874);
        }
        private void Belfry()
        {
            foreach(int sign in Signs)
            {
                double x=sign*1.959,y=finest || sign<0?3.031:1.862;
                m.Box(x,(y+.76)/2,-.16,1.622,y+.76,1.646,Ecru);
                m.Box(x,.245,-.16,1.964,.49,1.991,Steel);
                foreach(int k in Signs)
                {
                    m.Box(x+k*.786,(y+.702)/2,-.16,.13,y+.702,1.773,Brass);
                    m.Box(x+k*.35,1.072,.685,.238,.737,.09,Teal);
                }
                m.Box(x,y+.739,-.16,2.019,.27,2.031,Gold);
                m.Cyl(x,y+1.491,-.16,1.42,1.272,Deep,4,.383,45);
                foreach(int row in Signs)foreach(int side in Signs)
                {
                    m.Rod(new(x+row*.991,y+.859,-.16+side*.991),new(x+row*.26,y+2.132,-.16+side*.26),.046,Brass,4);
                    m.Box(x+row*.89,y*.52,-.16+side*.368,.088,y*.689,.406,Steel);
                    m.Box(x+row*.933,y*.52,-.16+side*.368,.052,y*.571,.22,light);
                }
                m.Box(x,y-.926,-.16,1.887,.181,1.832,Brass);
                m.Box(x,1.02,.696,.082,.757,.066,Brass);
                Lantern(x,y+2.096,-.16,.212);
                m.Rod(new(x,y,.63),new(x,y,.848),.873,Brass,16);
                m.Rod(new(x,y,.831),new(x,y,.865),.738,light,16);
                for(int k=0;k<12;k++)
                {
                    double a=k*PI/6;
                    m.Box(x+.631*Sin(a),y+.631*Cos(a),.891,.081,k%3==0?.168:.083,.056,Coal);
                }
                Rotor(x,y,0,2,-15).Box(x,y+.243,.956,.081,.617,.055,Coal);
                Rotor(x,y,0,2,-1.25).Box(x+.175,y,1.02,.451,.096,.055,Wine);
                m.Rod(new(x,y,.932),new(x,y,1.099),.114,Gold,8);
            }
            if(!finest)return;
            m.Box(0,1.453,-1.897,3.976,2.906,1.12,Teal);
            m.Box(0,2.918,-1.897,4.166,.166,1.244,Gold);
            Flywheel(0,1.539,-2.649,1.255,-19);
            foreach(int side in Signs)Lantern(side*1.735,0,1.943,.689);
        }
        private void Orrery()
        {
            Drum(-1.965,0,2.38,Deep,Cyan);
            const double x=-1.965,y=3.891;
            m.Cyl(x,2.608,0,.265,.131,Gold,8);
            m.Ball(x,y,0,.624,.624,.624,Cyan,12);
            var band=Rotor(x,y,0,1,18);
            band.Torus(x,y,0,.885,.065,Ecru,2,20,4);
            band.Ball(x+.891,y,0,.139,.139,.139,Clay,8);
            if(finest)
            {
                var outer=Rotor(x,y,0,1,-12);
                outer.Torus(x,y,0,1.088,.062,Gold,0,24,4);
                outer.Ball(x,y+.624,.895,.135,.135,.135,light,8);
            }
            Drum(1.95,0,2.974,Teal,light);
            m.Ball(1.95,3.107,0,.98,.916,.98,Deep,12);
            m.Cyl(1.95,3.107,0,1.027,.165,Gold,12);
            m.Cyl(1.95,3.868,0,.581,.098,Gold,10);
            if(finest)
            {
                var scope=Rotor(1.95,3.69,0,1,8);
                scope.Rod(new(1.95,3.69,0),new(2.951,4.939,0),.297,Brass,10,.416);
                scope.Rod(new(2.498,4.372,0),new(2.577,4.472,0),.409,Teal,10);
                scope.Rod(new(2.668,4.589,0),new(2.724,4.656,0),.427,Gold,10);
                scope.Rod(new(2.872,4.839,0),new(2.993,4.99,0),.47,Coal,10);
                scope.Rod(new(2.993,4.99,0),new(3.017,5.02,0),.397,Cyan,10);
            }
            m.Cyl(0,.938,-2.113,.886,1.876,Orchid,10);
            m.Cyl(0,1.884,-2.113,.929,.171,Gold,10);
            m.Ball(0,1.941,-2.113,.763,.763,.763,Glass,10);
            foreach(int side in Signs)Lantern(side*1.791,0,1.846,1.117);
        }
    }
}
