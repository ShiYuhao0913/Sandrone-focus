using System.Windows.Media.Media3D;

namespace Atelier;

internal static partial class Streets
{
    private const double Span=MetroMap.Span, Half=.93, Lane=.307;
    private const string Bed="#15232E", Shoulder="#405867", Ink="#162734",
        Stone="#EDD7AD", Steel="#526D7B", Bronze="#A46739", Gold="#DDA150", Teal="#247779",
        Rail="#E8BE82", Tie="#6F6152", Signal="!#FFAF40", Glow="!#6CE7DF";
    private static readonly int[] Sides=[-1,1];
    private static double Width(Cell c)=>c.Gate?.647:Half;
    private static double Height(Cell c)=>c.Water?.839:.065;
    private static bool Has(Cell c,int i)=>(c.Roads&(1<<i))!=0;
    private static bool WorkingStop(MetroMap map,Cell c)
    {
        if(c.Gate || !c.Linked)return false;
        for(int i=0;i<4;i++)if(map.Neighbour(c,i) is {Kind:7,Operating:true})return true;
        return false;
    }

    public static void Build(CityScene s)
    {
        if(!s.CityBuilt)return;
        var roads=s.Map.Cells.Where(c=>c.Kind==1).ToArray();
        if(roads.Length==0)return;
        bool fine=s.Detail && roads.Length<225;
        bool sparse=roads.Length>390;
        // 轨道以地块中心为节点。每条连边只生成一次，坡道和车辆共用同一组坐标。
        var m=s.Batch();
        var links=new Dictionary<Cell,int>();
        int sequence=0;
        foreach(var c in roads)
        {
            if((sequence++%150)==0 && sequence>1)m=s.Batch();
            Intersection(m,s,c,fine,sparse);
            if(c.Linked)links[c]=c.Roads;
            for(int d=0;d<4;d++)
            {
                if(!Has(c,d) || s.Map.Neighbour(c,d) is not {} b)continue;
                if(b.Gate)
                {
                    links[b]=1<<((d+2)%4);
                    Gate(m,b,(d+2)%4,fine);
                }
                else if(d>=2)continue;
                Road(m,c,b,d,fine,sparse,s.Night);
            }
        }
        Traffic(s,links);
    }

    private static Point3D At(Cell c,int dir,double distance,double across,double y)
    {
        var (x,z)=MetroMap.Directions[dir];
        return new(c.CX+x*distance-z*across,y,c.CZ+z*distance+x*across);
    }

    // 水上跨线要给船上的桅杆留出净空，四座入城桥在越过航道后才开始下坡。
    private static double Lip(Cell c,Cell other)=>other.Gate?1.748:Width(c);
    private static void Gate(MeshKit m,Cell gate,int exit,bool fine)
    {
        double w=Width(gate);
        m.Box(gate.CX,-.049,gate.CZ,2*w,.228,2*w,Ink);
        m.Cyl(gate.CX,.07,gate.CZ,w,.012,Bronze,20);
        m.Cyl(gate.CX,.077,gate.CZ,w*.91,.009,Bed,20);
        Junction(m,gate,1<<exit,fine);
    }

    // 道岔、回转盘和车辆共用同一组曲线，外轨与内轨分别沿切线法向偏置。
    private static void Junction(MeshKit m,Cell c,int mask,bool fine)
    {
        for(int i=0;i<4;i++)
        {
            if((mask&(1<<i))==0)continue;
            int exit=Exit(mask,i,c);
            var centerline=new Loop();
            Bend(centerline,c,i,exit);
            var points=centerline.Points;
            Vector3D Normal(int j)
            {
                var tangent=points[Math.Min(points.Count-1,j+1)]-points[Math.Max(j-1,0)];
                tangent.Normalize();return new(-tangent.Z,0,tangent.X);
            }
            var n=Normal(0);
            for(int j=1;j<points.Count;j++)
            {
                var a=points[j-1];var b=points[j];
                var t=Normal(j);
                var rise=new Vector3D(0,.049+.002*(i%2),0);
                foreach(int side in Sides)
                {
                    double edge=side*.141;
                    var pa=a+n*edge+rise;var pb=b+t*edge+rise;
                    m.Quad(pa+n*.022,pb+t*.022,pb-t*.022,pa-n*.022,c.Linked?Rail:Bronze);
                    if(fine)
                        m.Quad(pa+n*(.022*side),pb+t*(.022*side),pb+t*(.022*side)-rise,pa+n*(.022*side)-rise,Bronze);
                }
                int ties=points.Count==2?6:1;
                for(int k=0;k<ties;k++)
                {
                    if(!fine && points.Count>2 && j%2==0)continue;
                    var w=(k+.5)/ties;
                    var h=(t*w+n*(1-w))*.226;
                    var p=a+(b-a)*w+new Vector3D(0,.021+.002*i,0);
                    var l=new Vector3D(h.Z,0,-h.X)*.23;
                    m.Quad(p+h-l,p+h+l,p-h+l,p-h-l,Tie);
                }
                n=t;
            }
        }
    }

    private static void Intersection(MeshKit m,CityScene s,Cell c,bool fine,bool sparse)
    {
        var y=Height(c);int hash=Math.Abs(c.X*127+c.Z*193);
        int exits=System.Numerics.BitOperations.PopCount((uint)c.Roads);
        bool stop=WorkingStop(s.Map,c);
        var at=new Point3D(c.CX,y,c.CZ);
        void Tile(double x,double z,double width,double depth,double lift,string tone)
        {
            double x1=x-width/2,x2=x+width/2,z1=z-depth/2,z2=z+depth/2;
            m.Quad(at+new Vector3D(x1,lift,z1),at+new Vector3D(x1,lift,z2),
                at+new Vector3D(x2,lift,z2),at+new Vector3D(x2,lift,z1),tone);
        }
        if(c.Water)
        {
            m.Box(c.CX,y-.091,c.CZ,2*Half,.182,2*Half,Ink);
            // 码头前方的椭圆主航道不落墩，蒸汽船从钢梁下穿过。
            double channel=Math.Sqrt(c.CX*c.CX/196+c.CZ*c.CZ/92.16);
            if(Math.Abs(channel-1)>.119)
            {
                m.Cyl(c.CX,-.15,c.CZ,.39,1.601,Steel,8,.31);
                m.Cyl(c.CX,.551,c.CZ,.52,.188,Bronze,8);
                m.Cyl(c.CX,-.44,c.CZ,.55,.24,Ink,8);
            }
        }
        Tile(0,0,2*Half,2*Half,c.Water?.005:0,c.Linked?Bed:"#503C36");
        if(exits==0)
        {
            m.Cyl(c.CX,y+.012,c.CZ,.58,.024,Bronze,12);
            m.Cyl(c.CX,y+.023,c.CZ,.49,.014,Ink,12);
            Tile(0,0,.061,.536,.034,Signal);
            Tile(0,0,.527,.061,.035,Signal);
        }
        if(exits==1 && fine)
        {
            m.Cyl(c.CX,y+.007,c.CZ,.613,.011,Gold,16);
            m.Cyl(c.CX,y+.013,c.CZ,.566,.008,Shoulder,16);
        }
        Junction(m,c,c.Roads,fine&&!sparse);
        for(int i=0;i<4;i++)
        {
            if(Has(c,i))continue;
            var (x,z)=MetroMap.Directions[i];
            var face=At(c,i,.814,0,y+.014);
            Tile(x*.786,z*.786,x==0?2*Half:.286,x==0?.286:2*Half,.011,Shoulder);
            Tile(x*.665,z*.665,x==0?1.47:.057,x==0?.057:1.47,.017,c.Linked?Gold:Bronze);
            if(!c.Water && s.Map.Neighbour(c,i) is {Kind:>=2} frontage)
            {
                double width=frontage.Kind is 4 or 5 or 6 ?1.078:.84;
                m.Box(c.CX+x*1.354,.042,c.CZ+z*1.354,x==0?width:.9,.092,x==0?.9:width,Shoulder);
                foreach(int sign in Sides)
                    Tile(1.366*x+sign*z*.332,1.366*z+sign*x*.332,x==0?.085:.88,x==0?.88:.085,.098,Bronze);
                if(fine)for(int j=0;j<5;j++)
                    Tile(x*(1.048+.16*j),z*(1.048+.16*j),x==0?.505:.082,x==0?.082:.505,.10,Steel);
            }
            if(c.Water)
            {
                m.Box(face.X,y+.058,face.Z,x==0?1.86:.113,.11,x==0?.113:1.86,Bronze);
                m.Box(face.X,y+.246,face.Z,x==0?1.86:.079,.072,x==0?.079:1.86,Gold);
                foreach(int side in Sides)
                    m.Box(face.X+side*z*.863,y+.124,face.Z+side*x*.863,.095,.279,.095,Steel);
            }
            else if(c.Linked && s.Map.Neighbour(c,i) is {Kind:7,Operating:true})
            {
                m.Box(face.X,y+.18,face.Z,x==0?1.36:.173,.348,x==0?.173:1.36,Teal);
                m.Box(face.X,y+.42,face.Z,x==0?1.42:.24,.122,x==0?.24:1.42,Glow);
                m.Box(face.X,y+.498,face.Z,x==0?1.52:.36,.055,x==0?.36:1.52,Ink);
            }
        }
        if(s.Night && c.Linked)
        {
            if(c.Roads is 5 or 10)
                foreach(int side in Sides)
                    Tile(c.Roads==5?.663*side:0,c.Roads==5?0:.663*side,c.Roads==5?.066:1.82,c.Roads==5?1.82:.066,.025,"!#AF7230");
            else if(exits>=3)foreach(int dx in Sides)foreach(int dz in Sides)
                Tile(.721*dx,.721*dz,.162,.162,.025,"!#F5AF49");
        }
        if(!c.Linked || c.Water || (exits<3 && !stop && hash%(fine?3:7)!=0))return;
        int corner=hash%2==0?1:-1;
        double tx=c.CX+corner*.862,tz=c.CZ+(hash%3==0?-1:1)*.85;
        m.Box(tx,y+.431,tz,.105,.87,.105,Ink);
        m.Box(tx,y+.894,tz,.208,.243,.208,stop?Glow:Signal);
        m.Box(tx,y+1.035,tz,.243,.064,.243,Bronze);
        if(fine)
        {
            m.Cyl(tx,y+1.133,tz,.137,.157,Ink,6,.024);
            m.Cyl(tx,y+.119,tz,.096,.237,Bronze,6,.068);
            m.Box(tx,y+.595,tz,.149,.085,.149,Gold);
        }
    }

    private static void Road(MeshKit m,Cell a,Cell b,int dir,bool fine,bool sparse,bool night)
    {
        bool water=a.Water||b.Water;
        double start=Width(a),end=Span-Width(b),elbow=Lip(a,b);
        double y1=Height(a),y2=Height(b);
        string paving=a.Linked?Bed:"#503C36";
        double Elevation(double t)=>t<=elbow?y1:y1+(y2-y1)*(t-elbow)/(end-elbow);
        double WidthAt(double t)=>b.Gate?Half-(Half-Width(b))*(t-start)/(end-start):Half;
        Point3D P(double t,double w,double lift=0)=>At(a,dir,t,w,Elevation(t)+lift);
        void Piece(double u,double v)
        {
            var wu=WidthAt(u);var wv=WidthAt(v);
            m.Quad(P(u,-wu),P(u,wu),P(v,wv),P(v,-wv),paving);
            int count=(int)Math.Ceiling((v-u)/.32);
            for(int j=0;j<count;j++)
            {
                double x=u+(v-u)*(j+.5)/count;
                m.Quad(P(x-.065,-.545,.024),P(x-.065,.545,.024),P(x+.065,.545,.024),P(x+.065,-.545,.024),Tie);
            }
            foreach(int k in Sides)
            {
                foreach(int side in Sides)
                {
                    double rail=k*Lane+side*.141;
                    m.Quad(P(u,rail-.022,.05),P(u,rail+.022,.05),P(v,rail+.022,.05),P(v,rail-.022,.05),a.Linked?Rail:Bronze);
                    if(fine)
                        m.Quad(P(u,rail+.022*k,.05),P(v,rail+.022*k,.05),P(v,rail+.022*k),P(u,rail+.022*k),Bronze);
                }
                double left=k*wu,right=k*wv;
                double curb1=left*.741,curb2=right*.741;
                m.Quad(P(u,curb1,.007),P(v,curb2,.007),P(v,right,.007),P(u,left,.007),Shoulder);
                m.Quad(P(u,curb1,.012),P(v,curb2,.012),P(v,curb2+.046*k,.012),P(u,curb1+.046*k,.012),a.Linked?(night?"!#AF7230":Gold):Bronze);
                if(water)
                {
                    m.Quad(P(u,left,-.179),P(v,right,-.179),P(v,right,.013),P(u,left,.013),Ink);
                    double w1=left-.076*k,w2=right-.076*k;
                    m.Quad(P(u,w1,.028),P(v,w2,.028),P(v,w2,.128),P(u,w1,.128),Bronze);
                    m.Rod(P(u,w1,.247),P(v,w2,.247),.05,Gold,4);
                    var post=P(u,w1,.126);
                    m.Box(post.X,post.Y,post.Z,.088,.26,.088,Ink);
                    double center=(u+v)/2,w=(left+right)/2;
                    m.Rod(P(u,w1,.215),P(center,w,-.073),.046,Steel,4);
                    m.Rod(P(center,w,-.073),P(v,w2,.215),.046,Steel,4);
                }
            }
            if(water)m.Quad(P(v,-wv,-.18),P(v,wv,-.18),P(u,wu,-.18),P(u,-wu,-.18),Ink);
        }
        if(elbow>start)Piece(start,elbow);
        Piece(elbow,end);
        if(b.Gate)
        {
            foreach(int side in Sides)
            {
                var foot=P(elbow,.754*side);
                m.Box(foot.X,foot.Y+.759,foot.Z,.168,1.56,.168,Ink);
                m.Box(foot.X,foot.Y+1.504,foot.Z,.257,.184,.257,Gold);
                m.Box(foot.X,foot.Y+1.665,foot.Z,.13,.144,.13,Signal);
                var upper=foot+new Vector3D(0,1.381,0);
                m.Rod(P(-.69,side*.848,.23),upper,.049,Gold,5);
                m.Rod(upper,P(end,side*.58,.196),.049,Gold,5);
            }
            m.Rod(P(elbow,-.778,1.499),P(elbow,.778,1.499),.095,Steel,6);
        }
        if(!water && a.Linked && !sparse)Conduit(m,a,b,dir,fine);
    }

    // 同一排动力管共用转角阀座。直线段延伸到两端，遇交会的横向轨道则回到地面。
    private static void Conduit(MeshKit m,Cell a,Cell b,int dir,bool fine)
    {
        int side=dir==0?1:-1;
        int crossing=(dir+4-side)%4;
        bool start=!Has(a,crossing),end=!Has(b,crossing);
        if(!start&&!end)return;
        double h=dir==0?1.09:1.43;
        double u=start?0:1.111,v=end?Span:Span-1.111;
        Point3D Q(double t,double y,double w=1.094)=>At(a,dir,t,side*w,y);
        m.Rod(Q(u,h),Q(v,h),.094,Bronze,5);
        m.Rod(Q(u,h+.062),Q(v,h+.062),.048,Gold,4);
        if(fine)m.Rod(Q(u,h-.192),Q(v,h-.192),.057,Teal,6);
        foreach(double t in new[]{u,v})
        {
            if(t==v && end && Has(b,dir))continue;
            var p=Q(t,h*.5);
            m.Box(p.X,h*.5,p.Z,.113,h,.113,Ink);
            m.Box(p.X,h-.041,p.Z,.213,.304,.207,Steel);
            m.Rod(Q(t-.057,h),Q(t+.057,h),.149,Gold,6);
            if(fine)
            {
                m.Box(p.X,.122,p.Z,.274,.254,.274,Bronze);
                m.Box(p.X,h+.172,p.Z,.119,.124,.119,Signal);
            }
        }
    }
}
