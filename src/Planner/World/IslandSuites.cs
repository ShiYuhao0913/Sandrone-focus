using System.Windows.Media.Media3D;
using static System.Math;

namespace Atelier;

internal static partial class Island
{
    static void WingDeck(MeshKit m,int side,bool ground)
    {
        // 房间交换不改变基座和承重墙。每一翼只在当前最高楼层封顶。
        if(ground)
        {
            m.Box(0,-.29,0,2.339,.589,2.936,Stone);
            m.Box(0,-.416,0,2.371,.191,2.981,Iron);
            m.Box(0,-.008,0,2.399,.074,3.073,Plaster);
            if(side>0)m.Cyl(1.318,-.295,0,.482,.609,Iron,12,.471);
        }
        else
        {
            m.Box(0,-.079,0,2.363,.114,3.022,Dark);
            m.Box(0,-.011,0,2.399,.05,3.067,Gold);
        }
    }
    static void Suite(CityScene s,MeshKit m,int id,int side,bool top)
    {
        string trim=id switch{0=>Silk,1=>Slates,2=>Green,3=>Walnut,4=>Turquoise,_=>Slates};
        string pane=id switch{2 or 4=>s.Night?"!#89F0D8":"#A8DAD5",0 or 3=>s.Night?"!#FFBA78":"#FFD7A3",_=>s.Lamp};
        m.Box(0,.67,0,2.25,1.333,2.476,Plaster);
        m.Box(0,.177,0,2.301,.237,2.538,trim);
        m.Box(0,.294,0,2.32,.049,2.577,Gold);
        m.Box(0,1.268,0,2.317,.111,2.575,trim);
        m.Box(0,1.316,0,2.35,.054,2.597,Bronze);
        foreach(int dir in Signs)
        {
            // 手工厂窗按内外立面生成，梁框收在柱内，不向邻房延伸。
            foreach(int t in Signs)
            {
                double x=t*1.047,z=dir*1.233;
                m.Box(x,.777,z,.137,1.074,.139,Walnut);
                m.Box(x,.778,z+.061*dir,.039,1.026,.062,Gold);
            }
            if(dir<0 || id is 0 or 1 or 4)
                for(int j=-1;j<=1;j++)Sash(m,j*.611,.754,dir*1.239,dir,trim,pane,id==0&&dir>0);
        }
        for(int j=-1;j<=1;j++)
        {
            if(side>0 && j==0)continue;
            double z=j*(side>0?.815:.676);
            m.Box(1.129*side,.752,z,.069,.833,.551,Dark);
            m.Box(1.169*side,.737,z,.043,.706,.447,pane);
            m.Box(1.201*side,.737,z,.03,.72,.047,Bronze);
            m.Box(1.201*side,.862,z,.03,.049,.48,trim);
        }
        if(id is 0 or 1 or 4)
        {
            Balcony(m,id);
            if(id==4)TeaService(m);
        }
        if(id==2)Retorts(s,m);
        if(id==3)Organ(m,pane);
        if(id==5)Books(m,pane);
        if(!top)return;
        if(side<0)PalmRoof(m);
        else Loft(m);
    }

    static void Sash(MeshKit m,double x,double y,double z,int dir,string trim,string light,bool drape)
    {
        m.Box(x,y,z,.544,.862,.071,Dark);
        m.Box(x,y,z+.041*dir,.427,.723,.051,light);
        m.Box(x,y,z+.072*dir,.041,.762,.024,Bronze);
        m.Box(x,y+.104,z+.072*dir,.45,.054,.022,trim);
        m.Box(x,y+.426,z+.041*dir,.587,.082,.157,trim);
        if(!drape)return;
        foreach(int t in Signs)
        {
            var tie=new Point3D(x+.223*t,y-.053,z+.154);
            m.Rod(tie,new(x+.141*t,y+.391,z+.138),.039,Silk,6,.109);
            m.Rod(tie,new(x+.198*t,y-.363,z+.149),.031,Silk,6,.078);
            m.Ball(tie.X,tie.Y,tie.Z,.051,.048,.051,Gold,6);
        }
    }

    static void Balcony(MeshKit m,int id)
    {
        const double front=1.938;
        m.Box(0,.089,1.583,2.197,.127,.797,Dark);
        m.Box(0,.145,1.583,2.231,.053,.804,Gold);
        m.Box(0,.171,1.583,2.118,.022,.765,Stone);
        for(int j=-5;j<=5;j++)
            m.Box(j*.208,.338,front,.038,.336,.041,Iron);
        m.Box(0,.501,front,2.151,.053,.062,Gold);
        m.Box(0,.319,front,2.121,.032,.034,Bronze);
        foreach(int t in Signs)
        {
            m.Box(t*1.044,.501,1.594,.055,.053,.691,Gold);
            m.Ball(t*1.044,.548,front,.056,.056,.056,Edge,6);
        }
        if(id==0)
        {
            m.Box(-.242,.262,front+.096,1.085,.134,.194,Walnut);
            for(int j=0;j<6;j++)
            {
                double x=-.701+j*.18;
                m.Cyl(x,.404,front+.092,.067,.21,Pine,6,.116);
                m.Ball(x,.533,front+.092,.079,.073,.079,j%2==0?Silk:Plaster,6);
            }
            return;
        }
        if(id==1)
        {
            m.Box(0,.383,1.572,1.545,.395,.341,Walnut);
            m.Box(0,.594,1.572,1.646,.067,.412,Bronze);
            m.Box(-.011,.637,1.572,.667,.026,.325,Plaster);
            m.Gear(.531,.782,1.53,.161,.041,9,Gold,2);
            for(int j=0;j<7;j++)
            {
                double x=(j-3)*.303;
                string c=j%2==0?Slates:Ivory;
                m.Quad(new(x-.151,1.221,1.259),new(x-.151,1.051,1.917),
                       new(x+.151,1.051,1.917),new(x+.151,1.221,1.259),c);
                m.Box(x,1.001,1.919,.302,.107,.038,c);
            }
        }
    }

    static void TeaService(MeshKit m)
    {
        m.Cyl(0,.316,1.654,.079,.327,Bronze,7);
        m.Cyl(0,.483,1.654,.311,.061,Plaster,12);
        m.Ball(.056,.608,1.615,.119,.116,.119,Silk,7);
        m.Rod(new(-.032,.606,1.621),new(-.161,.707,1.622),.032,Gold,5);
        m.Cyl(.056,.729,1.615,.051,.056,Gold,6);
        foreach(int side in Signs)
        {
            m.Cyl(.192*side,.563,1.771,.045,.102,Plaster,6,.072);
            m.Cyl(.584*side,.318,1.627,.097,.293,Dark,7);
            m.Cyl(.584*side,.467,1.627,.183,.073,Silk,8);
            m.Box(.741*side,.639,1.627,.076,.351,.267,Walnut);
            m.Cyl(.876*side,.32,1.762,.103,.317,Bronze,8,.143);
            m.Ball(.876*side,.639,1.762,.19,.265,.177,Green,7);
            m.Ball(.876*side,.882,1.762,.133,.147,.129,Turquoise,7);
        }
    }

    static void Retorts(CityScene s,MeshKit m)
    {
        m.Box(0,.727,1.267,1.858,.961,.112,Dark);
        m.Box(0,.271,1.41,2.049,.165,.459,Iron);
        for(int j=-2;j<=2;j++)
        {
            double x=j*.374,h=.718-.089*Abs(j);
            m.Cyl(x,.417+h*.5,1.455,.123,h,s.Night?"!#80F7D0":Mint,8);
            foreach(double y in new[]{.402,.437+h})
                m.Cyl(x,y,1.455,.157,.101,Gold,8);
            foreach(int d in Signs)
                m.Cyl(x+.124*d,.417+h*.5,1.494,.019,h,Iron,5);
            m.Rod(new(x,.472+h,1.455),new(x,1.252,1.315),.052,Bronze,6);
        }
    }

    static void Organ(MeshKit m,string pane)
    {
        m.Box(0,.722,1.274,1.862,.942,.133,Slates);
        for(int j=-5;j<=5;j++)
        {
            double x=.15*j,h=.62+.22*Cos(1.213*j);
            m.Cyl(x,.354+h*.5,1.405,.054,h,j%2==0?Gold:Bronze,7);
            m.Cyl(x,.355+h,1.405,.067,.039,Edge,7);
            m.Box(x,.397,1.456,.086,.049,.041,pane);
        }
        m.Box(0,.292,1.412,1.951,.111,.359,Walnut);
        m.Box(0,.315,1.593,1.875,.074,.048,Gold);
    }

    static void Books(MeshKit m,string pane)
    {
        m.Box(0,.767,1.282,1.866,.936,.113,Walnut);
        for(int j=-2;j<=2;j++)
        {
            double x=.351*j;
            m.Box(x,.769,1.347,.282,.812,.053,pane);
            for(int k=0;k<3;k++)
            {
                for(int a=0;a<3;a++)
                {
                    string color=((j+3+k+a)%3) switch{0=>Brick,1=>Green,_=>Slates};
                    m.Box(x-.073+.073*a,.466+k*.269,1.403,.062,.143+.027*(a%2),.06,color);
                }
                m.Box(x,.374+k*.269,1.393,.316,.031,.151,Bronze);
            }
        }
    }

    static void PalmRoof(MeshKit m)
    {
        m.Box(0,1.381,0,2.315,.124,2.826,Green);
        m.Box(0,1.453,0,2.337,.054,2.839,Gold);
        m.Cyl(0,1.556,0,1.129,.165,Ink,16);
        m.Cyl(0,1.627,0,1.141,.058,Bronze,16);
        Point3D Node(int n,int k)
        {
            double a=n*PI/8,t=k*PI/8;
            return new(1.09*Sin(a)*Cos(t),1.664+.779*Sin(t),1.09*Cos(a)*Cos(t));
        }
        for(int n=0;n<16;n++)
        for(int k=0;k<4;k++)
        {
            var a=Node(n,k);var b=Node(n+1,k);var c=Node(n+1,k+1);var d=Node(n,k+1);
            string glass=n%2==0?(k<2?Green:Mint):Turquoise;
            if(k<3)m.Quad(a,b,c,d,glass);else m.Tri(a,b,d,glass);
            if(n%2==0)m.Rod(a,d,.032,Gold,5);
            if(k==0||k==2)m.Rod(a,b,.022,Gold,5);
        }
        m.Cyl(0,2.475,0,.193,.115,Dark,10,.142);
        m.Cyl(0,2.64,0,.036,.283,Gold,6);
        m.Ball(0,2.779,0,.077,.113,.077,Edge,7);
    }

    static void Loft(MeshKit m)
    {
        m.Box(0,1.383,0,2.315,.121,2.821,Dark);
        m.Box(0,1.448,0,2.358,.051,2.869,Gold);
        foreach(int t in Signs)
        {
            double z=t*1.402;
            m.Tri(new(-1.134,1.461,z),new(1.134,1.461,z),new(0,2.392,z),Green);
            m.Rod(new(0,1.783,z),new(0,1.783,z+.043*t),.258,Gold,12);
            m.Rod(new(0,1.783,z+.044*t),new(0,1.783,z+.058*t),.194,Ink,12);
            m.Box(0,1.783,z+.061*t,.352,.041,.035,Ivory);
            m.Box(0,1.783,z+.061*t,.043,.351,.035,Ivory);
            double x=t*1.161;
            for(int k=0;k<7;k++)
            {
                double back=-1.442+k*.412,front=back+.412;
                m.Quad(new(x,1.464,back),new(0,2.414,back),new(0,2.414,front),new(x,1.464,front),k%2==0?Slates:Blue);
                m.Rod(new(x,1.464,back),new(0,2.414,back),.026,k==0?Gold:Iron,5);
            }
            m.Rod(new(x,1.464,1.446),new(0,2.414,1.446),.041,Gold,6);
        }
        m.Rod(new(0,2.412,-1.463),new(0,2.412,1.474),.063,Gold,7);
        foreach(double z in new[]{-.964,-.482})
        {
            m.Cyl(.701,2.179,z,.158,.784,Walnut,8,.119);
            m.Cyl(.701,2.566,z,.164,.119,Bronze,8,.183);
            m.Cyl(.701,2.633,z,.117,.031,Ink,8);
        }
    }
}
