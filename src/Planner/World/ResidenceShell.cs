using System.Windows.Media.Media3D;

namespace Atelier;

internal sealed partial class Residence
{
    private void Wall(double width)
    {
        m.Box(0,1.965,0,width,3.93,.17,colors.Panel);
        m.Box(0,.508,.084,width,1.015,.07,colors.Trim);
        m.Box(0,.101,.138,width,.18,.14,Iron);
        m.Box(0,.217,.144,width,.039,.12,Brass);
        m.Box(0,1.024,.141,width,.088,.136,Brass);
        m.Box(0,1.081,.141,width,.033,.153,Silk);
        int n=(int)Math.Round(width/.84);
        for(int i=0;i<n;i++)
        {
            double x=width*((i+.5)/n-.5);
            m.Box(x,.627,.125,width/n-.112,.598,.026,colors.Panel);
            m.Box(x,.627,.141,width/n-.188,.529,.015,colors.Trim);
            m.Box(x,2.46,.091,.018,2.69,.018,colors.Trim);
            m.Box(x,3.599,.107,.132,.132,.024,Brass);
        }
        m.Box(0,3.789,.112,width,.196,.146,colors.Trim);
        m.Box(0,3.733,.18,width,.034,.062,Gold);
        m.Box(0,3.924,.066,width,.144,.313,Iron);
        m.Box(0,4.025,.077,width+.092,.073,.35,Brass);
        m.Box(0,4.07,.065,width+.024,.032,.258,Gold);
    }
    private void Column(double x,double z)
    {
        m.Cyl(x,2,z,.148,4,Iron,10);
        foreach(double y in new[]{.17,1.03,3.74})
        {
            m.Cyl(x,y,z,.207,.117,Brass,10);
            m.Cyl(x,y+.09,z,.177,.062,Gold,10);
        }
        m.Cyl(x,4.019,z,.212,.206,Copper,10);
        m.Ball(x,4.18,z,.119,.146,.119,Gold);
    }
    private void Window(double x)
    {
        // 窗扇、放射状拱券和收束的帘布分开铺面，确保转动镜头时没有同面闪烁。
        const double y=2.52,r=1.053;
        m.Box(x,1.81,.119,2*r,1.42,.026,GlassPane);
        m.Box(x,1.307,.136,2*r,.371,.005,scene.Night?"!#735B91":"!#FFE6AA");
        for(int j=0;j<18;j++)
        {
            double start=j*Math.PI/18,end=(j+1)*Math.PI/18;
            Point3D Rim(double a,double z)=>new(x+r*Math.Cos(a),y+r*Math.Sin(a),z);
            m.Tri(new(x,y,.128),Rim(start,.128),Rim(end,.128),GlassPane);
            Rail(Rim(start,.173),Rim(end,.173),.079,colors.Trim);
            Rail(Rim(start,.228),Rim(end,.228),.032,Gold);
            if(j%3==0)Rail(new(x,y,.155),Rim(start,.155),.023,Brass);
        }
        for(int j=-2;j<=2;j++)
            m.Box(x+j*r*.5,1.813,.165,j%2==0?.056:.036,1.425,.044,Brass);
        m.Torus(x,y,.173,.397,.024,Gold,2);
        m.Torus(x,y,.173,.273,.024,Brass,2);
        m.Box(x,y,.183,r*2,.058,.049,Gold);
        m.Box(x,1.768,.182,r*2,.035,.056,Brass);
        m.Box(x,1.104,.198,2.578,.119,.23,Gold);
        m.Box(x,3.578,.217,2.86,.057,.08,Gold);
        foreach(int sign in Sides)
        {
            m.Ball(x+1.438*sign,3.578,.217,.071,.08,.079,Gold);
            void Pleat(double bottom,double bx,double bw,double top,double tx,double tw)
            {
                Point3D P(double h,double u,double w,int i)=>new(x+sign*(u+i*w/8),h,.244+(i%2)*.094);
                for(int j=0;j<8;j++)
                {
                    var a=P(bottom,bx,bw,j);var b=P(top,tx,tw,j);
                    var c=P(top,tx,tw,j+1);var d=P(bottom,bx,bw,j+1);
                    string shade=j%2==0?colors.Velvet:colors.Trim;
                    if(sign>0)m.Quad(a,d,c,b,shade);else m.Quad(a,b,c,d,shade);
                    if(j==0)Rail(a,b,.018,Silk);
                }
            }
            Pleat(1.761,1.024,.261,3.553,.448,.863);
            Pleat(.763,.858,.48,1.761,1.024,.261);
            m.Box(x+1.154*sign,1.76,.303,.336,.086,.122,Gold);
            m.Cyl(x+sign*.978,1.561,.34,.059,.22,Gold,10,.014);
        }
    }
    private void Sconce(double x,double y)
    {
        m.Box(x,y,.181,.182,.61,.126,Iron);
        m.Box(x,y-.14,.28,.081,.066,.21,Brass);
        m.Cyl(x,y+.023,.36,.108,.303,Fire,8,.151);
        m.Cyl(x,y-.149,.36,.135,.083,Gold,8);
        m.Cyl(x,y+.221,.36,.196,.11,Brass,8,.067);
        m.Ball(x,y+.32,.36,.044,.079,.044,Silk,8);
    }
    private void Clock(double x,double y)
    {
        Rail(new(x,y,.10),new(x,y,.183),.968,colors.Trim);
        m.Rod(new(x,y,.19),new(x,y,.212),.831,Lace,36);
        m.Torus(x,y,.211,.931,.065,Gold,2,48);
        m.Torus(x,y,.207,.756,.018,Brass,2,48);
        for(int i=0;i<12;i++)
        {
            double a=i*Math.Tau/12;
            Point3D Tick(double r)=>new(x+r*Math.Cos(a),y+r*Math.Sin(a),.238);
            Rail(Tick(i%3==0?.538:.598),Tick(.724),.028,Ink);
            m.Ball(x+.854*Math.Cos(a),y+.854*Math.Sin(a),.214,.023,.023,.023,Gold,8);
        }
        Wheel(x,y,.251,.354,6);
        var large=Rotor(x,y,.293,2,-1);
        large.Rod(new(x,y,.309),new(x+.174,y+.587,.309),.033,Navy,8,.015);
        var small=Rotor(x,y,.317,2,-1.0/12);
        small.Rod(new(x,y,.341),new(x-.368,y+.269,.341),.058,Claret,8,.023);
        m.Ball(x,y,.378,.083,.083,.058,Gold);
    }
    private void Drive(double x)
    {
        m.Box(x,2.349,.147,2.653,2.201,.112,Iron);
        for(int i=-1;i<=1;i++)
        {
            double a=x+i*.916;
            Rail(new(a,1.162,.204),new(a,3.721,.204),.064,Copper);
            m.Cyl(a,1.321,.204,.098,.16,Gold,10);
            m.Cyl(a,3.406,.204,.098,.16,Gold,10);
        }
        Wheel(x-.345,2.233,.32,.821,8,2,24);
        Wheel(x+.739,2.775,.32,.429,-16,2,12);
        m.Box(x,1.382,.248,2.6,.068,.061,Gold);
    }
}
