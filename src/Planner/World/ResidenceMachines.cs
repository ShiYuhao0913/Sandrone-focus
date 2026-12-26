using System.Windows.Media.Media3D;

namespace Atelier;

internal sealed partial class Residence
{
    private void Drawing(int slot)
    {
        switch(slot)
        {
            case 0:
                Table(2.752,1.036,1.835);
                foreach(int a in Sides)
                {
                    Rail(new(a*1.039,1.032,-.64),new(a*1.039,1.746,-.64),.066,Brass);
                    if(Rare)
                    {
                        Rail(new(a*1.049,1.445,.09),new(a*1.349,1.445,.09),.036,Brass);
                        Wheel(a*1.348,1.445,.09,.215,a*13,0,12);
                    }
                }
                Point3D Sheet(double x,double z,double h=0)=>new(x,1.478-z*.469+h,z);
                void Panel(double w,double d,double h,string color)=>m.Quad(Sheet(-w,d,h),Sheet(w,d,h),Sheet(w,-d,h),Sheet(-w,-d,h),color);
                Panel(1.277,.85,0,Wood);
                Panel(1.095,.713,.013,"#275988");
                foreach(int a in Sides)
                    Rail(Sheet(-1.062,.733*a,.054),Sheet(1.061,.733*a,.054),.06,Lace);
                for(int i=-3;i<=3;i++)
                {
                    Rail(Sheet(i*.277,-.598,.022),Sheet(i*.277,.598,.022),.009,Glass);
                    if(i%2==0)Rail(Sheet(-1.039,i*.219,.022),Sheet(1.039,i*.219,.022),.009,Glass);
                }
                if(Fine)
                {
                    for(int i=0;i<18;i++)
                    {
                        Point3D Ring(int j)=>Sheet(.502*Math.Cos(Math.Tau*j/18),.429*Math.Sin(Math.Tau*j/18),.053);
                        Rail(Ring(i),Ring(i+1),.024,Ivory);
                        if(i%3==0)Rail(Sheet(0,0,.055),Ring(i),.019,Silk);
                    }
                    Rail(Sheet(-1.004,.588,.088),Sheet(.363,-.516,.088),.038,Gold);
                }
                if(Rare)
                {
                    m.Cyl(0,.298,1.398,.233,.603,Iron,12,.115);
                    m.Cyl(0,.621,1.398,.388,.181,colors.Velvet);
                }
                break;
            case 1:
                Chest(2.193,.925,.953,2);
                m.Box(0,1.832,-.417,2.078,1.895,.148,Iron);
                m.Box(0,2.746,-.411,2.218,.134,.392,Brass);
                for(int i=-2;i<=2;i++)
                {
                    double x=i*.38;
                    Rail(new(x,2.229,-.268),new(x,1.426+.091*(i%2),-.268),.057,i%2==0?Slate:Brass);
                    m.Torus(x,2.345,-.268,.128,.045,i%2==0?Slate:Brass,2,16);
                }
                if(Fine)Wheel(-.465,1.332,.138,.399,11);
                if(Rare)Wheel(.224,1.232,.138,.329,-13,2,15);
                break;
            case 2:
                Chest(2.309,.926,.987,3);
                for(int j=0;j<(Rare?3:Fine?2:1);j++)
                    for(int i=0;i<4-j;i++)
                    {
                        double y=1.056+j*.216,z=(i-(3-j)*.5)*.257;
                        Rail(new(-.971,y,z),new(.97,y,z),.127,Lace);
                        Rail(new(.105,y,z),new(.249,y,z),.132,Claret);
                    }
                break;
            case 3:
                Pedestal(.795,.731);
                Point3D[] joints=[new(0,.771,0),new(.522,2.201,-.117),new(-.493,1.869,.16),new(-.748,1.431,.183)];
                for(int j=1;j<joints.Length;j++)
                {
                    var p=joints[j-1];var q=joints[j];
                    Rail(p,q,.153,Brass);
                    if(Fine)
                    {
                        var t=new Vector3D(0,0,.13);
                        Rail(p+t,q+t,.072,Iron);
                    }
                    m.Ball(p.X,p.Y,p.Z,.217,.216,.223,Iron);
                    m.Ball(p.X,p.Y,p.Z+.181,.099,.097,.081,Rare?Frost:Gold);
                }
                foreach(int a in Sides)Rail(joints[3],new(-.748+a*.166,1.154,.183),.062,Iron);
                if(Rare)m.Ball(-.748,1.182,.183,.124,.146,.126,Frost);
                break;
            case 4:
                Table(1.987,.938,1.437);
                m.Box(0,.981,0,1.635,.067,1.123,Lace);
                foreach(int a in Sides)
                {
                    double x=a*.807;
                    m.Box(x,1.283,0,.127,.705,1.213,Iron);
                    if(Fine)Wheel(x*1.135,1.602,0,.412,a*9,0);
                }
                Rail(new(-.77,1.231,0),new(.77,1.231,0),.221,Copper);
                Rail(new(-.77,1.66,0),new(.77,1.66,0),.204,Rare?Gold:Slate);
                if(Rare)Rail(new(.995,1.583,.366),new(1.333,1.583,.366),.055,Wood);
                break;
            case 5:
                Pedestal(1.016,.829);
                m.Cyl(0,.889,0,.89,.119,Jade,32);
                for(int i=0;i<(Rare?8:Fine?5:3);i++)
                {
                    var p=Polar(0,.946,0,.634,Math.Tau*i/8);
                    double h=.268+i%3*.113;
                    m.Box(p.X,p.Y+h*.5,p.Z,.274,h,.292,Lace);
                    m.Cyl(p.X,p.Y+h+.132,p.Z,.219,.264,i%2==0?Claret:Ink,6,0);
                }
                if(Rare)
                {
                    m.Cyl(0,1.399,0,.202,.906,Ivory,8);
                    m.Cyl(0,2.049,0,.31,.394,Copper,8,0);
                }
                break;
        }
    }
    private void Laboratory(int slot)
    {
        switch(slot)
        {
            case 0:
                Pedestal(1.308,.724);
                m.Cyl(0,.751,0,.434,.054,Brass,16,.216);
                m.Cyl(0,.876,0,.082,.195,Iron,12);
                m.Torus(0,.971,0,.167,.039,Frost);
                m.Ball(0,1.852,0,.296,.301,.296,Frost,18);
                Wheel(0,.841,0,.842,7,1,24);
                foreach(int sign in Sides)
                {
                    m.Cyl(sign,1.337,0,.105,1.222,Copper,12);
                    m.Cyl(sign,1.841,0,.147,.191,Gold);
                    if(Fine)m.Ball(sign,2.008,0,.142,.196,.142,Fire);
                }
                if(Fine)
                {
                    var ring=Rotor(0,1.852,0,1,21);
                    ring.Torus(0,1.852,0,.644,.053,Gold,2,36);
                    ring.Ball(.644,1.852,0,.117,.117,.117,Frost);
                }
                if(Rare)
                {
                    m.Torus(0,1.852,0,.83,.047,Copper,2,36);
                    foreach(int a in Sides)Rail(new(a*.818,1.852,0),new(a,1.852,0),.063);
                    var halo=Rotor(0,1.852,0,1,-23);
                    halo.Torus(0,1.852,0,.464,.024,Glass,0,28);
                }
                break;
            case 1:
                Table(2.154,.949,1.136);
                foreach(int a in Sides)
                {
                    double x=.557*a;
                    m.Cyl(x,1.027,0,.382,.154,Iron);
                    m.Ball(x,1.403,0,.319,.361,.319,a>0?Frost:Fire);
                    m.Cyl(x,1.912,0,.109,.376,Glass,12);
                    if(Fine)m.Torus(x,1.344,0,.32,.037,Brass);
                    if(Rare)
                    {
                        m.Cyl(x,2.233,0,.129,.326,Copper);
                        Rail(new(x,2.399,0),new(0,2.399,0),.081,Copper);
                    }
                }
                break;
            case 2:
                Chest(2.184,.854,.945,2);
                m.Cyl(0,.932,0,.35,.156,Iron);
                Rail(new(0,.943,-.275),new(0,1.787,-.275),.088,Brass);
                Rail(new(-.063,1.363,.163),new(.246,1.947,-.194),.149,Brass);
                Rail(new(.232,1.897,-.177),new(.331,2.101,-.277),.094,Iron);
                m.Box(0,1.198,0,.477,.052,.463,Iron);
                if(Fine)m.Torus(0,1.528,-.032,.245,.046,Gold,0);
                if(Rare)foreach(int a in Sides)
                {
                    m.Cyl(a*.769,1.057,0,.094,.418,Frost,10);
                    m.Cyl(a*.769,1.267,0,.131,.039,Brass,10);
                }
                break;
            case 3:
                Pedestal(.867,.652);
                m.Cyl(0,1.568,0,.435,1.868,Iron);
                for(int j=0;j<8;j++)m.Torus(0,.838+j*.216,0,.469,.071,Fine&&j%2==0?Frost:Copper);
                m.Cyl(0,2.537,0,.548,.247,Brass,16,.322);
                if(!Rare)m.Ball(0,2.813,0,.245,.268,.245,Fine?Frost:Glass);
                if(Rare)
                {
                    m.Cyl(0,2.736,0,.08,.184,Iron);
                    Wheel(0,2.733,0,.818,8,1);
                    m.Ball(0,2.996,0,.245,.248,.245,Frost);
                }
                break;
            case 4:
                Chest(2.01,.698,1.313,1);
                m.Box(0,1.184,0,1.841,1.079,1.14,Iron);
                for(int j=-1;j<=1;j++)
                {
                    double x=.537*j;
                    Rail(new(x,1.342,.568),new(x,1.342,.676),.218,Ivory);
                    m.Torus(x,1.342,.664,.224,.026,Brass,2);
                    Rail(new(x,1.342,.684),new(x+.126*j,1.475,.684),.016,Claret);
                    m.Cyl(x,1.944,0,.165,.526,Copper);
                    if(Fine)m.Cyl(x,2.209,0,.193,.114,Gold);
                    if(Rare)m.Ball(x,.937,.613,.061,.061,.064,j==0?Fire:Frost);
                }
                if(Rare)Rail(new(-.748,2.341,0),new(.747,2.341,0),.097,Copper);
                break;
            case 5:
                Pedestal(.841,.867);
                for(int j=0;j<(Rare?7:Fine?5:3);j++)
                {
                    var p=Polar(0,.861,0,.429,j*Math.Tau/7);
                    var q=Polar(0,1.493+(j%3)*.201,0,.626,j*Math.Tau/7);
                    m.Rod(p,q,.16,j%2==0?Glass:"#947CC5",6,.106);
                    m.Rod(q,q+(q-p)*.34,.108,j%2==0?Frost:"#C7AED4",6,0);
                }
                if(Rare)m.Ball(0,1.442,0,.242,.441,.241,Fire);
                break;
        }
    }
}
