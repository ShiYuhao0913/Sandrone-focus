namespace Atelier;

internal static partial class Streets
{
    private static readonly string[] Paint=["#AF512F","#327779","#B07839","#245171","#AC503A","#D8BF92"];
    private static void Vehicle(MeshKit m,CityScene s,int index,bool tram)
    {
        string body=tram?"#A44934":Paint[index%Paint.Length];
        double length=tram?1.008:.736;
        bool freight=!tram && index%4==2;
        string glass=s.Night?"!#FAB955":"#3F868A";
        double edge=length*.51;
        m.Quad(new(-edge,-.002,-.186),new(-edge,-.002,.186),new(edge,-.002,.186),new(edge,-.002,-.186),"#111D26");
        m.Box(0,.109,0,length-.08,.10,.286,Ink);
        m.Box(0,.168,0,length,.086,.352,body);
        m.Box(0,.203,0,length,.024,.373,Gold);
        if(tram)
        {
            m.Box(0,.321,0,.976,.202,.329,glass);
            m.Box(0,.436,0,1.003,.039,.358,Stone);
            m.Box(0,.472,0,.886,.041,.313,Teal);
            m.Box(0,.521,0,.357,.063,.195,Bronze);
            for(int i=0;i<5;i++)m.Box((i-2)*.23,.318,0,.028,.209,.34,Stone);
            foreach(int side in Sides)
            {
                m.Box(0,.215,.172*side,1.002,.031,.016,Gold);
                m.Rod(new(-.13,.53,.065*side),new(.093,.613,.065*side),.014,Ink,4);
                m.Rod(new(.093,.613,.065*side),new(-.112,.716,.065*side),.014,Ink,4);
            }
            m.Box(-.112,.715,0,.034,.024,.325,BrassTone);
        }
        else
        {
            // 两条窄轨上混编蓄压罐车和小型铆接机车，烟囱低于码头的上横梁。
            double cab=freight?.238:-.224;
            m.Box(cab,.322,0,.206,.238,.33,body);
            m.Box(cab,.361,0,.215,.089,.351,glass);
            m.Box(cab,.465,0,.281,.055,.393,Ink);
            m.Box(cab,.504,0,.218,.027,.355,Gold);
            double x=freight?-.104:.11;
            m.Rod(new(x-.224,.325,0),new(x+.224,.325,0),.139,freight?Teal:Steel,8);
            foreach(int sign in Sides)m.Rod(new(x+sign*.146-.021,.325,0),new(x+sign*.146+.021,.325,0),.152,Gold,8);
            if(!freight)
            {
                m.Cyl(.224,.508,0,.048,.179,Ink,6,.07);
                m.Cyl(.224,.592,0,.081,.044,Bronze,6);
                m.Cyl(.017,.474,0,.063,.09,Gold,6,.052);
                m.Rod(new(.329,.323,0),new(.352,.323,0),.104,Ink,8);
                m.Rod(new(.348,.323,0),new(.361,.323,0),.055,Signal,8);
            }
        }
        foreach(int side in Sides)
        {
            m.Box(length/2,.141,.107*side,.028,.047,.089,s.Lamp);
            m.Box(-length/2,.146,.105*side,.023,.046,.081,"!#DE5329");
            double axle=length*.302*side;
            m.Rod(new(axle,.087,-.182),new(axle,.087,.182),.088,Ink,7);
            foreach(int wheel in Sides)
            {
                m.Rod(new(axle,.087,.182*wheel),new(axle,.087,.194*wheel),.049,Gold,6);
                if(s.Detail)m.Rod(new(axle,.087,.194*wheel),new(axle,.087,.202*wheel),.023,Ink,5);
            }
            if(s.Detail)m.Box(0,.082,side*.198,length*.66,.023,.019,Bronze);
        }
    }

    private const string BrassTone="#D69B4F";
    private static void Automaton(MeshKit m,CityScene s,int sign)
    {
        m.Box(0,.071,0,.087,.145,.108,Ink);
        m.Box(0,.202,0,.145,.164,.158,sign>0?Teal:"#B0583A");
        m.Box(0,.33,0,.145,.11,.154,Gold);
        m.Box(.076,.333,0,.016,.057,.133,Ink);
        m.Box(.084,.331,0,.013,.026,.091,s.Lamp);
        m.Box(0,.389,0,.179,.042,.19,Ink);
        foreach(int side in Sides)m.Box(.011,.205,side*.109,.052,.123,.043,Bronze);
        if(s.Detail)m.Cyl(0,.432,0,.064,.051,Bronze,6);
    }
}
