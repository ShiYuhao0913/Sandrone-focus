using System.Windows.Media.Media3D;

namespace Atelier;

// 左右套间保持独立。楼板在后方给升降机留下贯穿井口，前厅只跨过来往两侧房间的通道。
internal sealed partial class ResidenceHall(CityScene scene,int first,int last)
{
    private const double Storey=CityScene.FloorHeight,Width=4.37;
    private const string Iron="#203344",Steel="#435C69",Dark="#192632",Bronze="#996134",Gold="#E7AA54",
        Brass="#C3873D",Silk="#FFE2A5",Walnut="#4E2B25",Jade="#346C6B",Copper="#B75D35",Claret="#853549";
    private static readonly int[] Sides=[-1,1];
    private static readonly string[] Rugs=[Claret,"#176669","#3C537B"];
    private string Glow=>scene.Night?"!#FFAF46":"!#FFF3BC";
    private MeshKit m=null!;

    public static ResidenceHall? Build(CityScene s,int floors,int soloFloor)
    {
        if(floors<1 || soloFloor>=floors)return null;
        int start=soloFloor<0?0:soloFloor,end=soloFloor<0?floors-1:soloFloor;
        var hall=new ResidenceHall(s,start,end);
        for(int floor=start;floor<=end;floor++)hall.Landing(floor);
        hall.BuildLift();
        return hall;
    }
    private void Landing(int floor)
    {
        m=scene.Batch(610+floor);
        m.Origin=new(0,Storey*floor,0);
        Floor(floor);
        Shaft(floor);
        foreach(int side in Sides)
        {
            Gate(floor,side);
            Portico(side);
            Joint(side,floor);
        }
        if(floor>0)Balustrade(0,3.764,3.92,0);
        Pendant();
    }
    private void Joint(int side,int floor)
    {
        // 房间最外缘是伸出的饰条。只在饰条的上、下方补接缝，避免把翼室的铜线埋掉。
        m.Box(2.264*side,-.007,0,.158,.037,7.515,Brass);
        m.Box(2.218*side,-.062,0,.066,.074,7.517,Steel);
        m.Box(2.205*side,-.34,0,.04,.307,7.528,Iron);
        double h=floor==last?3.859:Storey-.522;
        m.Box(2.2675*side,h*.5,-3.782,.165,h,.144,Iron);
        m.Box(2.2675*side,h-.102,-3.778,.165,.134,.184,Brass);
    }
    private void Floor(int floor)
    {
        // 井口 x ±1.43、z -3.44 至 -.91，轿厢与配重的包围盒都在孔内。
        void Slab(double x,double z,double width,double depth)
        {
            m.Box(x,-.287,z,width,.47,depth,Iron);
            m.Box(x,-.026,z,width,.052,depth,Steel);
        }
        Slab(0,-3.67,Width,.46);
        foreach(int side in Sides)
        {
            Slab(side*1.8075,-2.175,.755,2.53);
            if(floor==0)Slab(side*1.6225,3.393,1.125,.966);
        }
        double edge=floor==0?2.91:3.876;
        Slab(0,(edge-.91)/2,Width,edge+.91);
        if(floor==first)m.Box(0,-.419,-2.175,2.86,.205,2.53,Dark);
        foreach(int side in Sides)
        {
            m.Box(1.602*side,.008,-2.175,.081,.017,2.53,Brass);
            for(int j=0;j<6;j++)
            {
                m.Box(side*1.618,.009,-.554+j*.614,1.021,.019,.583,j%2==0?Iron:Dark);
                m.Box(side*1.618,.022,-.554+j*.614,.093,.009,.093,Brass,45);
            }
            m.Box(side*1.058,.021,1.02,.044,.021,3.736,Gold);
        }
        m.Box(0,.015,.993,2.077,.03,3.816,Rugs[floor]);
        m.Box(0,.026,.777,Width,.023,1.51,Rugs[floor]);
        foreach(int side in Sides)
        {
            m.Box(0,.038,.779+side*.682,Width,.012,.035,Gold);
            m.Box(side*.938,.038,.99,.032,.012,3.726,Gold);
        }
        m.Cyl(0,.046,.779,.894,.011,Iron,36);
        m.Torus(0,.052,.779,.804,.019,Gold,1,32,4);
        for(int j=0;j<8;j++)
        {
            double a=j*Math.PI/4;
            Point3D P(double r,double t)=>new(r*Math.Cos(t),.055,.779+r*Math.Sin(t));
            var tip=P(j%2==0?.757:.559,a);
            m.Tri(P(.11,a-.613),P(.31,a),tip,Brass);
            m.Tri(P(.31,a),P(.11,a+.613),tip,Silk);
        }
        m.Cyl(0,.064,.779,.118,.032,Copper,8);
        if(floor==0)
        {
            for(int j=0;j<4;j++)
            {
                double h=.522-j*.127;
                m.Box(0,-.522+h/2,3.03375+j*.2475,2.12,h,.2475,Walnut);
                m.Box(0,-.522+h,3.03+j*.2475,2.119,.016,.238,Claret);
                m.Box(0,-.522+h,3.137+j*.2475,2.123,.034,.037,Gold);
            }
        }
        else m.Box(0,.021,3.061,2.067,.042,.353,Brass);
        foreach(int side in Sides)
        {
            double width=floor==0?1.125:Width/2;
            double center=(Width/2-width/2)*side;
            m.Box(center,-.354,3.873,width,.167,.035,Bronze);
            m.Box(center,-.197,3.875,width,.047,.044,Gold);
            m.Box(center,-.476,3.875,width,.044,.044,Gold);
            for(int j=0;j<3;j++)m.Box(center+(j-1)*width*.293,-.349,3.892,.057,.077,.011,Gold);
        }
    }
    private void Shaft(int floor)
    {
        double h=floor==last?4.075:Storey-.522;
        m.Box(0,h*.5,-3.754,Width,h,.177,Iron);
        m.Box(0,h-.107,-3.661,Width,.167,.247,Brass);
        m.Box(0,h*.5,-3.618,2.803,h-.236,.076,Dark);
        m.Box(0,.062,-.791,1.978,.055,.228,Brass);
        foreach(int side in Sides)
        {
            double sign=side;
            m.Box(sign*1.795,h*.5,-2.207,.537,h,2.55,Iron);
            m.Box(sign*1.757,h*.5,-.935,.67,h,.144,Jade);
            m.Cyl(sign*1.714,h*.5,-.977,.211,h,Bronze,10);
            m.Cyl(sign*1.129,1.388,-.926,.107,2.778,Brass,10);
            foreach(double y in new[]{.18,2.568})
                m.Cyl(sign*1.129,y,-.926,.16,.129,Gold,12);
            m.Box(sign*1.904,1.621,-.677,.116,.748,.411,Walnut);
            m.Cyl(sign*1.727,1.632,-.307,.138,.388,Glow,8,.177);
            m.Cyl(sign*1.727,1.388,-.307,.17,.106,Brass,8,.145);
            m.Cyl(sign*1.727,1.868,-.307,.207,.147,Brass,8,.039);
            m.Box(sign*1.827,1.371,-.398,.222,.079,.227,Gold);
            for(int j=0;j<3;j++)
                m.Box(sign*1.129,.755+.15*j,-.793,.111,.089,.073,j==floor?Glow:Steel);
            // 纵向导轨越过楼板断面，在各层之间无缝衔接。
            double height=floor==last?3.092:Storey;
            m.Cyl(sign*1.034,height*.5,-2.068,.064,height,Steel,8);
            m.Cyl(sign*1.036,height*.5,-3.241,.076,height,Copper,8);
            m.Cyl(sign*1.388,height*.5,-2.073,.031,height,Bronze,8);
        }
        m.Box(0,2.63,-.725,3.536,.194,.362,Iron);
        m.Box(0,2.561,-.545,3.617,.059,.047,Gold);
        m.Box(0,2.996,-.898,2.081,.534,.096,Jade);
        m.Box(0,3.269,-.867,2.188,.059,.121,Brass);
        m.Box(0,2.958,-.831,.837,.383,.076,Iron);
        for(int j=0;j<=floor;j++)m.Box((j-floor/2.0)*.173,2.953,-.784,.056,.262,.027,Glow);
        foreach(int side in Sides)m.Box(side*.678,2.992,-.825,.273,.048,.082,Gold);
    }
}
