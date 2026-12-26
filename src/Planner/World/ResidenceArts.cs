using System.Windows.Media.Media3D;

namespace Atelier;

internal sealed partial class Residence
{
    private void Keyboard(double y,double z)
    {
        m.Box(0,y-.059,z,1.946,.119,.407,Walnut);
        for(int j=0;j<28;j++)
        {
            double x=(j-13.5)*.062;
            m.Box(x,y+.033,z,.059,.064,.372,Ivory);
            if(j%7 is not (2 or 6))m.Box(x+.031,y+.084,z-.066,.03,.041,.238,Coal);
        }
    }
    private void Music(int slot)
    {
        switch(slot)
        {
            case 0:
                Piano();
                break;
            case 1:
                Chest(2.277,1.086,1.117,2);
                m.Box(0,1.873,-.451,2.126,1.586,.16,Walnut);
                for(int i=-5;i<=5;i++)
                {
                    double h=1.123+.198*Math.Abs(i);
                    m.Cyl(i*.18,1.086+h*.5,-.176,.076,h,Fine?Brass:Slate,12);
                    m.Cyl(i*.18,1.113+h,-.176,.09,.089,Gold,12);
                    m.Box(i*.18,1.498,-.097,.074,.112,.014,Coal);
                }
                Keyboard(1.117,.343);
                if(Rare)
                {
                    m.Box(0,2.536,-.057,2.144,.108,.123,Gold);
                    Wheel(0,2.541,.066,.449,9);
                }
                break;
            case 2:
                Chest(2.167,.836,.934,2);
                Books(-.822,.836,-.037,1.021,8);
                if(Fine)Lamp(.688,.835,.004);
                if(Rare)
                {
                    m.Box(-.245,.881,.299,.931,.086,.338,Lace);
                    for(int i=0;i<5;i++)m.Box(-.244,.929,.204+i*.048,.797,.009,.014,Ink);
                }
                break;
            case 3:
                m.Cyl(0,.114,0,.721,.228,Wood,14,.554);
                m.Cyl(-.462,1.463,0,.084,2.501,Brass,12,.109);
                m.Rod(new(-.482,.261,0),new(.896,2.327,0),.185,Wood,12,.126);
                for(int j=0;j<14;j++)
                {
                    double x=-.392+.095*j,bottom=.37+.141*j,top=2.634-.365*Math.Sin(j*.215)-.025*j;
                    if(top>bottom)Rail(new(x,bottom,0),new(x,top,0),.012,Silk);
                    if(j<13)
                        Rail(new(x,top,0),new(x+.095,2.634-.365*Math.Sin((j+1)*.215)-.025*(j+1),0),.091,Fine?Gold:Wood);
                }
                if(Fine)m.Ball(-.465,2.787,0,.156,.197,.156,Gold);
                if(Rare)
                {
                    m.Torus(-.446,.364,0,.163,.027,Gold,2);
                    m.Ball(.918,2.334,0,.152,.141,.139,Gold);
                }
                break;
            case 4:Settee();break;
            case 5:
                Chest(1.629,.815,1.232,1);
                var disc=Rotor(-.102,.831,.117,1,44);
                disc.Cyl(-.102,.844,.117,.458,.054,Iron,24);
                disc.Cyl(-.102,.88,.117,.158,.023,Claret);
                disc.Ball(-.22,.895,.117,.027,.017,.027,Gold,8);
                Rail(new(.563,.819,-.388),new(.563,1.703,-.388),.068,Copper);
                Rail(new(.562,1.702,-.388),new(.278,1.78,-.207),.088,Brass);
                var mouth=new Point3D(-.237,1.996,.37);
                var neck=new Point3D(.278,1.78,-.207);
                m.Rod(neck,mouth,.078,Gold,16,.597);
                m.Rod(mouth,mouth+(mouth-neck)*.016,.572,Brass,16,.556);
                if(Fine)
                {
                    var axis=mouth-neck;axis.Normalize();
                    var u=Vector3D.CrossProduct(axis,new(0,1,0));u.Normalize();
                    var v=Vector3D.CrossProduct(axis,u);
                    for(int i=0;i<16;i++)
                    {
                        double t=i*Math.Tau/16;
                        var p=mouth+.586*(u*Math.Cos(t)+v*Math.Sin(t));
                        m.Ball(p.X,p.Y,p.Z,.117,.117,.117,Gold,8);
                    }
                }
                if(Rare)Rail(new(.568,1.072,-.378),new(.148,.923,.111),.033,Gold);
                break;
        }
    }
    private void Piano()
    {
        foreach(var p in new[]{new Point3D(-.901,0,.668),new(.901,0,.668),new(-.584,0,-.934)})
        {
            m.Cyl(p.X,.527,p.Z,.069,1.064,Coal,10,.116);
            m.Cyl(p.X,.066,p.Z,.095,.133,Gold);
        }
        (double x,double z)[] outline=[(-1,.825),(1,.825),(1,.037),(.92,-.193),(.566,-.401),(.184,-.569),
            (.007,-.968),(-.175,-1.217),(-.41,-1.333),(-.766,-1.316),(-.948,-1.196),(-1,-1)];
        for(int i=0;i<outline.Length;i++)
        {
            var a=outline[i];var b=outline[(i+1)%outline.Length];
            Point3D Point((double x,double z) p,double y)=>new(p.x,y,p.z);
            m.Quad(Point(a,.967),Point(b,.967),Point(b,1.357),Point(a,1.357),Coal);
            m.Tri(new(-.344,1.296,.133),Point(a,1.296),Point(b,1.296),Brass);
            Rail(Point(a,1.361),Point(b,1.361),.022,Gold);
            double Lid(double x)=>1.398+(Fine?(x+1)*.502:0);
            m.Tri(new(-.344,Lid(-.344),.133),Point(a,Lid(a.x)),Point(b,Lid(b.x)),Navy);
            Rail(Point(a,Lid(a.x)),Point(b,Lid(b.x)),.037,Coal);
        }
        Keyboard(1.101,.998);
        if(Fine)
        {
            Rail(new(.764,1.291,.628),new(.542,2.176,.626),.031,Gold);
            for(int i=-4;i<=4;i++)Rail(new(i*.157,1.318,.717),new(i*.157,1.318,-.193),.012,Silk);
        }
        if(Rare)
        {
            m.Box(0,.511,1.708,1.121,.149,.548,colors.Velvet);
            foreach(int a in Sides)foreach(int b in Sides)
                m.Cyl(a*.446,.221,1.708+b*.191,.053,.454,Wood,8);
        }
    }
    private void Library(int slot)
    {
        switch(slot)
        {
            case 0:
                Pedestal(1.067,.763);
                m.Cyl(0,1.296,0,.062,1.137,Brass,12);
                m.Ball(0,1.786,0,.343,.351,.343,Fire,20);
                Wheel(0,.849,0,.895,-7,1);
                for(int i=0;i<(Rare?4:Fine?3:2);i++)
                {
                    double r=.493+i*.26,h=1.446+i*.172;
                    var orbit=Rotor(0,h,0,1,15-i*3);
                    orbit.Torus(0,h,0,r,.021,Gold,1,48);
                    var planet=Polar(0,h,0,r,i*1.618);
                    orbit.Ball(planet.X,planet.Y,planet.Z,.113,.114,.113,i%2==0?Glass:Claret,12);
                    orbit.Rod(new(0,h,0),planet,.014,Brass);
                }
                if(Rare)
                {
                    const double r=1.466;
                    for(int i=0;i<35;i++)
                    {
                        Point3D Arc(int j)=>new(r*Math.Cos((j-5)*Math.PI/25),1.813+r*Math.Sin((j-5)*Math.PI/25),0);
                        Rail(Arc(i),Arc(i+1),.038,Brass);
                    }
                    foreach(int a in Sides)Rail(new(a*1.187,.951,0),new(a*.926,.693,0),.046,Brass);
                }
                break;
            case 1:Shelf(Rare?5:Fine?4:3,false);break;
            case 2:
                Chest(2.298,.901,.979,2);
                m.Box(0,.962,0,1.919,.116,.819,colors.Velvet);
                for(int i=-2;i<=2;i++)
                {
                    m.Box(i*.366,1.066,0,.312,.097,.502,Lace);
                    if(Fine)for(int j=-2;j<=2;j++)
                        m.Box(i*.366,1.12,j*.052,.211,.009,.012,Wood);
                }
                if(Rare)
                {
                    foreach(int a in Sides)foreach(int b in Sides)
                        m.Cyl(a*.977,1.188,b*.397,.033,.398,Brass,8);
                    foreach(int a in Sides)
                    {
                        m.Box(0,1.39,a*.399,2.024,.053,.056,Gold);
                        m.Box(a*.982,1.39,0,.06,.053,.837,Gold);
                    }
                }
                break;
            case 3:
                for(int i=0;i<3;i++)
                    Rail(Polar(0,0,0,.866,i*Math.Tau/3),new(0,1.572,0),.058,Wood);
                var p=new Point3D(-.82,1.264,.738);
                var q=new Point3D(.922,2.291,-.694);
                m.Rod(p,q,.112,Brass,16,.271);
                m.Rod(q,q+(q-p)*.065,.298,Iron,16,.309);
                m.Rod(q+(q-p)*.065,q+(q-p)*.074,.236,Glass,16);
                if(Fine)m.Rod(p+(q-p)*.295,p+(q-p)*.641,.203,colors.Trim,12,.247);
                if(Rare)m.Torus(0,1.644,0,.253,.044,Gold,2);
                break;
            case 4:Settee(true);break;
            case 5:
                Table(1.976,.927,1.307);
                m.Box(-.119,.968,.196,1.043,.08,.594,Claret);
                foreach(int a in Sides)m.Box(-.119+a*.247,1.039,.187,.475,.076,.553,Ivory);
                if(Fine)Lamp(.66,.927,-.289);
                if(Rare)Books(-.788,.927,-.361,.837,6);
                break;
        }
    }
}
