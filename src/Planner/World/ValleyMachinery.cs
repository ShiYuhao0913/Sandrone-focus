using System.Windows.Media.Media3D;
using static System.Math;

namespace Atelier;

internal sealed partial class Valley
{
    private const string Rivet="#D8A466",Deep="#1B303B",Copper="#AB673B",Rib="#4D6873",Shaft="#364D58";
    private static readonly string[] Enamel=["#55717A","#486471","#4B636E","#4D6974","#45616C","#40616B"];
    private static readonly int[] Ends=[-1,1];

    // 地板按铆接检修板逐格铺设，靠近水岸时窄收，工位投产后替换成建筑基座。
    static void Plate(CityScene s,MeshKit mesh,Cell c)
    {
        if(c.Kind>=2)return;
        int x=c.X,z=c.Z;
        int k=(int)(Noise(x,z,33)*5913);
        double r=c.Waterfront?1.43:1.752;
        if(c.Waterfront && MetroMap.Radius(x,z)<1.45)r=1.257;
        mesh.Origin=new(c.CX,0,c.CZ);
        void Panel(double u,double v,double w,double d,double y,string tint)
        {
            mesh.Quad(new(u-w,y,v-d),new(u-w,y,v+d),new(u+w,y,v+d),new(u+w,y,v-d),tint);
        }
        string steel=Enamel[k%Enamel.Length];
        Panel(0,0,r,r,.022,steel);
        foreach(int j in Ends)
        {
            double e=r*j;
            mesh.Quad(new(-r,.022,e),new(r,.022,e),new(r,-.112,e),new(-r,-.112,e),Deep);
            mesh.Quad(new(e,.022,-r),new(e,.022,r),new(e,-.112,r),new(e,-.112,-r),Shaft);
        }
        Panel(.015,r-.051,r-.063,.037,.032,Deep);
        Panel(r-.053,0,.033,r-.07,.033,"#658080");
        if(s.Detail || c.Kind==0)
        {
            foreach(int i in Ends)
            foreach(int j in Ends)
            {
                double v=(r-.18)*i,w=(r-.18)*j;
                Panel(v,w,.067,.067,.034,k%3==0?Rivet:Deep);
            }
        }
        if(c.Kind==1 || c.Pier || k%4!=0)return;
        if(k%20==0)
        {
            // 圆形阀盖。整片旧厂区只保留少数带刻度的主检修井。
            double rad=.65+Noise(x,z,11)*.34;
            mesh.Cyl(0,.032,0,rad,.036,Deep,10);
            mesh.Cyl(0,.06,0,.88*rad,.024,Copper,10);
            mesh.Cyl(0,.079,0,.79*rad,.025,Shaft,10);
            for(int j=0;j<6;j++)
                Panel(0,(j-2.5)*rad*.184,rad*(j%5==0?.39:.558),.037,.098,j==2 && s.CityBuilt?"!#E1924E":Deep);
        }
        else
        {
            for(int j=0;j<6;j++)
                Panel(-.741-.05*j,-.78+j*.194,.347,.045,.04,j==0&&k%3==0?Copper:Deep);
        }
    }

}
