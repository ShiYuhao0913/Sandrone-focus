using System.Windows.Media.Media3D;

namespace Atelier;

internal sealed partial class Residence
{
    private void Board(double x,double y,double z,double w,double d,string finish=Wood)
    {
        m.Box(x,y-.083,z,w,.123,d,finish);
        m.Box(x,y-.047,z,w+.036,.021,d+.034,Fine?Gold:Oak);
        m.Box(x,y-.013,z,w+.018,.026,d+.027,finish);
    }
    private void Table(double w,double h,double d)
    {
        Board(0,h,0,w,d);
        foreach(int a in Sides)
        foreach(int b in Sides)
        {
            double x=a*(w*.5-.139),z=b*(d*.5-.139);
            m.Cyl(x,(h-.138)/2,z,.06,h-.138,Wood,8,.102);
            m.Cyl(x,.061,z,.084,.122,Brass,8);
            if(Fine)m.Ball(x,h-.229,z,.116,.095,.116,Brass,8);
        }
        if(Rare)m.Box(0,h-.192,0,w-.155,.123,d-.176,Brass);
    }
    private void Chest(double w,double h,double d,int drawers)
    {
        m.Box(0,h*.51,0,w-.129,h-.134,d-.113,Walnut);
        Board(0,h,0,w,d);
        m.Box(0,.087,0,w,.174,d,Wood);
        double row=(h-.358)/drawers;
        for(int i=0;i<drawers;i++)
        {
            double y=.188+(i+.5)*row;
            m.Box(0,y,d*.5-.028,w-.224,row-.018,.075,Wood);
            m.Box(0,y,d*.5+.017,w-.315,row*.718,.028,Fine?colors.Trim:Oak);
            foreach(int a in Sides)m.Ball(w*.212*a,y,d*.5+.058,.05,.04,.05,Gold,8);
        }
        foreach(int a in Sides)m.Cyl((w*.5-.084)*a,h*.5,d*.5-.081,.052,h-.164,Fine?Brass:Oak,8);
    }
    private void Lamp(double x,double y,double z)
    {
        m.Cyl(x,y+.034,z,.193,.068,Brass,12,.148);
        m.Cyl(x,y+.299,z,.035,.495,Gold,10);
        m.Ball(x,y+.234,z,.086,.143,.086,colors.Panel);
        m.Cyl(x,y+.612,z,.303,.366,Fire,12,.19);
        m.Cyl(x,y+.439,z,.312,.036,Brass,12);
        m.Cyl(x,y+.793,z,.204,.035,Gold,12);
        m.Ball(x,y+.866,z,.051,.076,.051,Gold,8);
    }
    private void Books(double x,double y,double z,double w,int count)
    {
        string[] spines=[Claret,Jade,Ink,Oak,colors.Velvet,Walnut,"#4A748C",colors.Panel];
        double pitch=w/count;
        for(int i=0;i<count;i++)
        {
            double u=x+(i+.5)*pitch,h=.242+.036*((i+item*3)%5);
            m.Box(u,y+h*.5,z,pitch-.009,h,.311,spines[(i*5+item)%spines.Length]);
            m.Box(u,y+h-.058,z+.158,pitch*.83,.021,.016,Gold);
            m.Box(u,y+h+.001,z,pitch-.036,.012,.268,Lace);
        }
    }
    private void Shelf(int rows,bool china)
    {
        const double w=2.285,d=.748,h=.754;
        double top=h+.475*rows+.104;
        Chest(w,h,d,2);
        m.Box(0,(top+h)*.5,-.297,w-.178,top-h,.08,colors.Trim);
        foreach(int a in Sides)
        {
            m.Box(a*(w/2-.109),(top+h)*.5,0,.104,top-h,d-.026,Wood);
            m.Cyl(a*(w/2-.11),(top+h)*.5,d*.5,.041,top-h,Fine?Brass:Oak,8);
            if(Rare)m.Ball(a*(w/2-.127),top+.069,0,.072,.136,.072,Gold,8);
        }
        for(int j=0;j<rows;j++)
        {
            double y=h+.475*j;
            if(j>0)m.Box(0,y-.034,0,w-.256,.071,d-.026,Wood);
            if(!china)Books(-.958,y,.002,1.91-(j%2)*.29,14-j%3);
            else for(int i=-2;i<=2;i++)
            {
                double x=.38*i;
                m.Cyl(x,y+.052,.038,.118,.104,Ivory,12,.157);
                m.Cyl(x,y+.135,.038,.157,.062,j%2==0?Jade:Claret,12,.124);
                m.Cyl(x,y+.232,.038,.124,.136,Ivory,12,.061);
                m.Torus(x,y+.304,.038,.071,.014,Gold,1,10,4);
            }
        }
        Board(0,top,0,w+.076,d+.064);
    }
    private void Settee(bool shortSeat=false)
    {
        double h=shortSeat?.58:1.098;
        foreach(int a in Sides)
        {
            foreach(int b in Sides)m.Cyl(a*(h-.067),.126,b*.341,.056,.252,Wood,8,.105);
            m.Box(a*h,.586,0,.195,.624,1.008,colors.Trim);
            m.Rod(new(a*h,.896,-.498),new(a*h,.896,.499),.147,colors.Velvet,12);
            m.Ball(a*h,.896,.499,.09,.09,.036,Gold);
        }
        m.Box(0,.337,0,h*2,.22,1.076,colors.Trim);
        m.Box(0,.424,0,h*2,.034,1.084,Gold);
        m.Box(0,.891,-.445,h*2,.935,.216,colors.Velvet);
        m.Box(0,.563,.065,h*2-.155,.239,.86,colors.Velvet);
        m.Ball(0,1.31,-.447,h,.248,.131,colors.Velvet,18);
        if(Fine)
        {
            for(int i=-2;i<=2;i++)m.Ball(i*h*.335,1.137,-.337,.042,.042,.026,Gold,8);
            m.Ball(-h*.56,.859,-.094,h*.317,.274,.134,Lace);
        }
        if(Rare)
        {
            m.Ball(h*.56,.875,-.118,h*.317,.249,.149,colors.Light);
            m.Ball(0,1.565,-.454,.13,.106,.061,Gold);
            foreach(int i in Sides)Rail(new(i*h,1.36,-.45),new(0,1.548,-.45));
        }
    }
    private void Pedestal(double radius,double h)
    {
        m.Cyl(0,.121,0,radius*.824,.242,Iron,24,radius*.691);
        m.Cyl(0,.231,0,radius*.732,.065,Gold,24);
        m.Cyl(0,(h+.123)*.5,0,radius*.498,h-.301,colors.Trim,16,radius*.382);
        m.Cyl(0,h-.099,0,radius*.785,.198,Brass,24,radius);
        m.Cyl(0,h-.036,0,radius+.018,.071,Iron,24);
        if(Fine)m.Torus(0,h-.052,0,radius+.014,.032,Gold,1,24);
        if(Rare)
        {
            for(int i=0;i<8;i++)
            {
                var p=Polar(0,.245,0,radius*.552,i*Math.PI/4);
                var q=Polar(0,h-.176,0,radius*.578,i*Math.PI/4);
                Rail(p,q,.036,Brass);
            }
        }
    }
}
