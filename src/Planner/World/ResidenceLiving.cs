namespace Atelier;

internal sealed partial class Residence
{
    private void Bedroom(int slot)
    {
        switch(slot)
        {
            case 0:
                m.Box(0,.321,0,2.382,.429,3.05,Wood);
                m.Box(0,.474,0,2.411,.069,3.072,Gold);
                m.Box(0,.64,0,2.286,.261,2.975,Ivory);
                m.Box(0,1.002,-1.423,2.321,1.213,.179,Walnut);
                m.Ball(0,1.343,-1.316,1.123,.534,.158,colors.Velvet,20);
                m.Box(0,.774,.381,2.327,.209,2.248,colors.Velvet);
                m.Box(0,.875,-.625,2.334,.055,.228,Lace);
                m.Box(0,.878,1.068,2.328,.046,.442,colors.Light);
                for(int i=-4;i<=4;i++)m.Box(i*.239,.909,1.069,.089,.024,.089,Silk,45);
                foreach(int a in Sides)
                {
                    m.Ball(a*.526,.931,-.989,.501,.176,.324,Ivory);
                    foreach(int b in Sides)
                    {
                        double x=1.169*a,z=1.466*b,h=Fine?2.904:1.281;
                        m.Cyl(x,h*.5,z,.065,h,Wood,10);
                        m.Cyl(x,h-.107,z,.095,.137,Brass);
                        m.Ball(x,h+.049,z,.117,.138,.117,Gold);
                        if(Rare)
                        {
                            m.Cyl(x,1.982,z,.073,1.484,colors.Velvet,10,.258);
                            m.Cyl(x,.739,z,.178,.999,colors.Velvet,10,.079);
                            m.Cyl(x,1.232,z,.1,.088,Silk);
                        }
                    }
                    if(Fine)
                    {
                        m.Box(1.169*a,2.79,0,.119,.14,2.933,Gold);
                        m.Box(0,2.79,1.466*a,2.337,.14,.119,Gold);
                        if(Rare)
                        {
                            m.Box(1.094*a,2.711,0,.253,.236,2.903,colors.Velvet);
                            m.Box(0,2.711,1.396*a,2.337,.236,.237,colors.Velvet);
                            for(int i=-2;i<=2;i++)
                                m.Ball(i*.45,2.606,1.39*a,.27,.133,.129,colors.Velvet);
                        }
                    }
                }
                break;
            case 1:
                Chest(2.11,.728,.985,2);
                m.Box(0,1.727,0,1.991,2.002,.945,Walnut);
                foreach(int a in Sides)
                {
                    m.Box(a*.488,1.705,.469,.937,1.839,.09,Wood);
                    m.Box(a*.488,1.746,.525,.752,1.606,.038,Fine?Brass:Oak);
                    m.Box(a*.488,1.746,.553,.66,1.502,.027,colors.Trim);
                    m.Ball(a*.124,1.617,.598,.053,.053,.079,Gold);
                    if(Rare)m.Torus(a*.488,1.912,.592,.209,.031,Gold,2);
                }
                Board(0,2.861,0,2.18,1.059);
                if(Rare)m.Ball(0,2.877,0,.873,.194,.198,Brass);
                break;
            case 2:
                Chest(2.27,.916,.886,2);
                m.Ball(0,1.614,-.269,.563,.67,.104,Brass,18);
                m.Ball(0,1.614,-.213,.5,.617,.093,"#AFD4DF",18);
                if(Fine)foreach(int a in Sides)
                {
                    m.Ball(a*.792,1.063,.054,.139,.151,.127,a>0?Jade:Claret);
                    m.Cyl(a*.792,1.231,.054,.067,.127,Gold,10);
                }
                if(Rare)m.Box(0,1.006,.203,.535,.183,.294,Claret);
                break;
            case 3:
                m.Cyl(0,.078,0,.559,.156,Wood,16,.421);
                m.Cyl(0,1.284,0,.046,2.466,Gold);
                m.Cyl(0,.877,0,.904,1.044,colors.Velvet,20,.261);
                m.Cyl(0,.392,0,.915,.092,Lace,20,.87);
                m.Cyl(0,1.615,0,.26,.506,Ivory,16,.435);
                m.Cyl(0,1.977,0,.435,.224,Ivory,16,.14);
                m.Cyl(0,2.145,0,.131,.163,Gold);
                if(Fine)
                {
                    m.Cyl(0,1.434,0,.302,.142,Brass,12);
                    foreach(int a in Sides)m.Ball(a*.44,1.812,0,.208,.207,.205,Lace);
                }
                if(Rare)
                {
                    m.Cyl(0,2.281,0,.554,.073,colors.Trim);
                    m.Cyl(0,2.41,0,.312,.209,colors.Velvet);
                    m.Ball(0,1.825,.393,.091,.114,.079,Jade);
                }
                break;
            case 4:Settee();break;
            case 5:
                Chest(1.646,.925,1.107,2);
                Lamp(-.337,.925,-.111);
                if(Fine)Books(.066,.925,-.071,.623,5);
                if(Rare)
                {
                    m.Box(.347,.966,.334,.521,.079,.345,Claret);
                    m.Box(.36,1.029,.329,.472,.043,.301,Lace);
                }
                break;
        }
    }
    private void Tea(int slot)
    {
        switch(slot)
        {
            case 0:
                Pedestal(1.187,1.006);
                m.Cyl(0,.823,0,1.298,.434,Ivory,32,1.216);
                m.Torus(0,.665,0,1.283,.023,Gold,1,32);
                m.Cyl(0,1.052,0,.911,.022,colors.Velvet,32);
                m.Torus(0,1.063,0,.84,.022,Silk,1,32);
                Pot(-.114,1.065,-.189);
                foreach(int a in Sides)
                {
                    Cup(.779*a,1.042,.435);
                    if(Fine)
                    {
                        double x=a*1.633;
                        m.Cyl(x,.288,0,.178,.576,Brass,8,.114);
                        m.Cyl(x,.548,0,.403,.151,colors.Velvet);
                        m.Box(x+a*.343,.879,0,.101,.818,.646,Wood);
                        m.Ball(x+a*.343,1.233,0,.114,.203,.355,colors.Velvet);
                    }
                }
                if(Rare){Cake(0,1.065,.527);Cake(.659,1.065,-.446);Cake(-.73,1.065,-.469);}
                break;
            case 1:Shelf(Fine?4:3,true);break;
            case 2:
                Chest(2.181,.873,1,2);
                m.Cyl(0,1.049,0,.374,.352,Brass,12,.245);
                m.Ball(0,1.586,0,.452,.506,.398,Ivory,18);
                m.Cyl(0,2.06,0,.423,.131,Gold,16,.237);
                m.Ball(0,2.172,0,.08,.092,.08,Iron);
                Rail(new(0,1.322,.294),new(0,1.322,.512),.054);
                if(Fine)foreach(int a in Sides)m.Torus(a*.449,1.785,0,.183,.035,Gold,2);
                if(Rare)foreach(int a in Sides)Cup(a*.783,.874,.138);
                break;
            case 3:
                m.Cyl(0,.411,0,.384,.822,Jade,12,.588);
                m.Torus(0,.801,0,.59,.054,Gold);
                m.Cyl(0,.851,0,.567,.023,Walnut);
                m.Cyl(0,1.44,0,.117,1.298,Wood,9,.049);
                for(int i=0;i<(Rare?13:Fine?9:5);i++)
                {
                    double a=i*2.41,h=1.48+i*.102;
                    var p=Polar(0,h,0,.708-i*.041,a);
                    Rail(new(0,Math.Min(2,h-.395),0),p,.038,Wood);
                    m.Ball(p.X,p.Y,p.Z,.353,.319,.36,i%2==0?Jade:"#58854D",10);
                    foreach(int j in Sides)
                        m.Ball(p.X+.134*j,p.Y+.202,p.Z+.171,.117,.122,.118,j==1?Ivory:colors.Light,8);
                }
                break;
            case 4:Settee();break;
            case 5:
                foreach(int a in Sides)
                foreach(int b in Sides)
                {
                    double x=a*.727,z=b*.412;
                    m.Cyl(x,.733,z,.04,1.22,Brass,8);
                    m.Torus(x,.143,z,.133,.034,Iron,2,12);
                }
                foreach(double h in new[]{.431,1.193})Board(0,h,0,1.728,1.051);
                for(int i=-1;i<=1;i++)
                {
                    Cake(.513*i,1.195,.19);
                    if(Fine)Cup(.513*i,.431,.067);
                }
                if(Rare)for(int j=-1;j<=1;j++)Cake(.504*j,1.195,-.234);
                break;
        }
    }
    private void Cup(double x,double y,double z)
    {
        m.Cyl(x,y+.018,z,.218,.036,Lace);
        m.Cyl(x,y+.115,z,.081,.16,Ivory,12,.157);
        m.Torus(x,y+.191,z,.155,.014,Gold,1,12,4);
        m.Cyl(x,y+.201,z,.137,.009,Copper,12);
        m.Torus(x+.155,y+.129,z,.063,.014,Gold,2,10,4);
    }
    private void Pot(double x,double y,double z)
    {
        m.Ball(x,y+.245,z,.327,.262,.32,Ivory,16);
        m.Cyl(x,y+.48,z,.236,.074,Gold,16,.165);
        m.Ball(x,y+.549,z,.062,.057,.062,Brass);
        m.Torus(x,y+.247,z,.328,.019,Jade);
        m.Torus(x+.318,y+.27,z,.19,.036,Gold,2);
        m.Rod(new(x-.217,y+.216,z),new(x-.505,y+.458,z),.114,Ivory,10,.04);
    }
    private void Cake(double x,double y,double z)
    {
        m.Cyl(x,y+.016,z,.209,.032,Lace);
        m.Cyl(x,y+.123,z,.161,.182,Oak,12);
        m.Cyl(x,y+.209,z,.167,.063,Ivory,12);
        m.Ball(x,y+.274,z,.068,.069,.068,Claret,8);
    }
}
