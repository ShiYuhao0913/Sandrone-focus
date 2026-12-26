namespace Atelier;

// 保留每处地块的落成时间与朝向。服务、等级、车流和人口均可从账本重新推导。
internal sealed record Lot(int X,int Z,int Kind,int Facing,long Built);
internal sealed class Cell
{
    public int X,Z,Kind,Level,Facing,Roads;
    public bool Water,Mountain,Linked,Operating;
    public bool Pier;
    public double CX=>X*MetroMap.Span;
    public double CZ=>Z*MetroMap.Span;
    public bool Gate=>Kind==-1 && ((Math.Abs(X)==3&&Z==0)||(Math.Abs(Z)==2&&X==0));
    public string State="";
    public int Services;
    public long NextLevel;
    public bool Served(int kind)=>(Services & (1<<kind))!=0;
    public bool Waterfront;
    public int Demand=>Kind switch{2=>1,3=>2,4=>3,7=>2,9=>2,10=>5,_=>0};
}

internal sealed class MetroMap
{
    public const double Span=3.6;
    public const int X=20,Z=16;
    private readonly Cell[,] table=new Cell[X*2+1,Z*2+1];
    private readonly List<Cell> all=[];
    public IEnumerable<Cell> Cells=>all;
    public static readonly string[] Names=["拆除","铁轨","居住舱","交易台","齿轮车床","动力炉","水轮泵","电车站","机械花园","调压站","配重塔"];
    public static readonly int[] Prices=[0,1,2,3,4,6,5,7,2,10,12];
    public static readonly (int x,int z)[] Directions=[(0,1),(1,0),(0,-1),(-1,0)];
    public int Population {get;private set;}
    public int Jobs {get;private set;}
    public int Power {get;private set;}
    public int Water {get;private set;}
    public int Used {get;private set;}
    public int Buildings {get;private set;}
    public int Offline {get;private set;}
    public int RoadCount {get;private set;}
    public int Connections {get;private set;}
    public int TrafficBonus {get;private set;}
    public int Cost {get;private set;}
    public int Capacity {get;private set;}
    public bool Founded {get;}
    public static double Radius(int x,int z)=>Math.Pow(x*Span/17.55,2)+Math.Pow(z*Span/13.04,2);
    private static double River(int z)=>10.45+Math.Sin((z+1.5)*.293)*2.38+Math.Cos(z*.64)*.67;
    public static bool OnMap(int x,int z)=>x>=-X&&x<=X&&z>=-Z&&z<=Z;
    public Cell? At(int x,int z)=>OnMap(x,z)?table[x+X,z+Z]:null;
    public Cell? Neighbour(Cell c,int facing)=>At(c.X+Directions[facing].x,c.Z+Directions[facing].z);
    private IEnumerable<Cell> Adjacent(Cell c)
    {
        for(int j=0;j<4;j++)if(Neighbour(c,j) is {} near)yield return near;
    }
    public static int Price(Cell c,int kind)=>kind==1 && c.Water?3:Prices[kind];
    public string Restriction(Cell c,int kind)
    {
        if(c.Pier)return "此处为高架城区的升降井，须保留承重地基。";
        if(c.Kind<0)return "这是核心区，地标请在「营造」中建造。";
        if(kind==0)return c.Kind==0?"这里已经是空地。":"";
        if(c.Mountain)return "山脊保留为自然保护地。";
        if(c.Kind!=0)return "这里已有建筑或铁轨。";
        if(c.Water && kind!=1)return "水面仅可架桥。";
        if(c.Water && Radius(c.X,c.Z)<=1 && c.X!=0 && c.Z!=0)return "港湾保留航道，请从东西南北四个码头架桥。";
        if(kind==6 && !c.Waterfront)return "水轮泵需建在距水岸两格内的陆地上。";
        return "";
    }
    public MetroMap(IReadOnlyList<Lot> plots,long growth,bool founded,EstateData? estate=null)
    {
        Founded=founded;
        for(int x=-X;x<=X;x++)for(int z=-Z;z<=Z;z++)
        {
            var c=new Cell{X=x,Z=z};
            bool centre=Math.Pow(c.CX/12.3,2)+Math.Pow(c.CZ/7.8,2)<1;
            if(centre)c.Kind=-1;
            else
            {
                // 主河、环港及西南支流。四个码头连向城心。
                c.Water=Radius(x,z)<=1 || Math.Abs(x-River(z))<1.18
                    || x<1 && Math.Abs(z-8.5+x*.14-1.4*Math.Sin(x*.47))<.88
                    || x < -10 && Math.Pow((x+14)/3.45,2)+Math.Pow((z+7)/2.6,2)<1;
                c.Mountain=!c.Water && (z<-13+Math.Cos(.51*x)*1.8 || z>14+Math.Cos(.53*x)*1.33 ||
                    Math.Abs(x)>18+Math.Sin(z*.48)*1.44 || (x<-14 && z<-9) || (x>14 && z>11));
                if(!c.Mountain && !c.Water)Capacity++;
            }
            all.Add(c);table[x+X,z+Z]=c;
        }
        foreach(var c in all.Where(p=>p.Water))
            for(int i=-2;i<=2;i++)for(int j=-2;j<=2;j++)
                if(Math.Abs(i)+Math.Abs(j)<=2 && At(c.X+i,c.Z+j) is {} edge)edge.Waterfront=true;
        if(estate!=null)
            for(int i=0;i<SpirePlan.Columns;i++)
            {
                var (x,z)=SpirePlan.Sites[i];
                if(estate.Decks[i]>0)At(x,z)!.Pier=true;
            }
        foreach(var p in plots)
        {
            if(At(p.X,p.Z) is not {} cell || p.Kind is <1 or >10 || Restriction(cell,p.Kind)!="")continue;
            cell.Kind=p.Kind;cell.Facing=p.Facing&3;Cost+=Price(cell,p.Kind);
        }
        if(!founded)return;
        var roads=new Queue<Cell>();
        foreach(var cell in all.Where(c=>c.Gate)){cell.Linked=true;roads.Enqueue(cell);}
        foreach(var c in all.Where(c=>c.Kind==1))
        {
            RoadCount++;
            for(int i=0;i<4;i++)
                if(Neighbour(c,i) is {Kind:1} or {Gate:true})c.Roads|=1<<i;
            if(Adjacent(c).Any(next=>next.Gate))Connections++;
        }
        while(roads.TryDequeue(out var source))
            foreach(var n in Adjacent(source).Where(c=>c.Kind==1 && !c.Linked))
            {n.Linked=true;n.Operating=true;roads.Enqueue(n);}
        var buildings=plots.Select(p=>(lot:p,cell:At(p.X,p.Z)!)).Where(i=>i.cell is {Kind:>=2}).ToArray();
        Buildings=buildings.Length;
        // 老工坊能供给第一条轨道。扩张之后需要沿轨道接入动力炉和水轮泵。
        Power=Water=10;
        int transit=0;
        foreach(var (_,c) in buildings)
        {
            c.Linked=Adjacent(c).Any(n=>n.Kind==1 && n.Linked);
            if(!c.Linked){c.State="待接通核心区铁轨";continue;}
            if(c.Kind==5)Power+=55;
            if(c.Kind==6)Water+=62;
        }
        foreach(var (_,c) in buildings)
        {
            if(!c.Linked)continue;
            if(Used+c.Demand>Math.Min(Power,Water)){c.State=Power<Water?"动力不足，增建动力炉":"供水不足，增建水轮泵";continue;}
            Used+=c.Demand;c.Operating=true;c.Level=1;c.State="已投用";
            if(c.Kind==7)transit++;
        }
        // 规划时看到的覆盖范围直接用于升级判断。设施须先投入使用，沿街地块须与铁轨共边。
        foreach(var c in all.Where(c=>c.Operating))
        {
            int radius=c.Kind switch{1=>1,7=>7,8=>5,9=>9,_=>0};
            if(radius==0)continue;
            for(int x=-radius;x<=radius;x++)
            {
                int dz=radius-Math.Abs(x);
                for(int z=-dz;z<=dz;z++)
                    if(At(c.X+x,c.Z+z) is {} covered)covered.Services|=1<<c.Kind;
            }
        }
        int supply=buildings.Count(b=>b.cell is {Kind:4,Operating:true});
        int housing=buildings.Count(b=>b.cell is {Kind:2,Operating:true});
        foreach(var (p,c) in buildings)
        {
            if(!c.Operating){Offline++;continue;}
            long age=growth-p.Built;
            if(age>=12)
            {
                bool ready=c.Kind switch{2=>c.Served(8),3=>housing>0,4=>transit>0,10=>c.Served(9),_=>true};
                if(ready)c.Level=2;
                else c.State=c.Kind switch{2=>"五格内需要机械花园",3=>"需有居住舱入住",4=>"需开通电车站",_=>"九格内需要调压站"};
            }
            else c.NextLevel=p.Built+12;
            if(c.Level==2)
            {
                if(age<45)c.NextLevel=p.Built+45;
                else if((c.Kind is 2 or 3 or 4 or 10) && !c.Served(7))c.State="七格内需要电车站";
                else {c.Level=3;c.State="三级 · 满负荷";}
            }
            Population+=c.Kind switch{2=>12*c.Level,10=>45*c.Level,_=>0};
            Jobs+=c.Kind switch{3=>8*c.Level,4=>22*c.Level,5 or 6 or 7 or 9=>6*c.Level,10=>15*c.Level,_=>0};
        }
        TrafficBonus=Math.Min(35,Math.Min(supply,housing)*2+transit*3);
        UpdateCountdown(growth);
    }
    public void UpdateCountdown(long growth)
    {
        foreach(var c in all)
            if(c.NextLevel>0)c.State=$"还差 {c.NextLevel-growth} 点成长升"+(c.Level==1?"二":"三")+"级";
    }
    public static MetroMap Showcase()=>Showcase(false);
    public static MetroMap Showcase(bool sky)
    {
        var lots=new List<Lot>();
        var map=new MetroMap(lots,0,true);
        void Plan(Cell c,int k)
        {
            if(map.Restriction(c,k)!="")return;
            int front=k==1?0:Enumerable.Range(0,4).First(n=>map.Neighbour(c,n)?.Kind==1);
            c.Kind=k;lots.Add(new(c.X,c.Z,k,front,0));
        }
        bool Main(Cell c)=>c.X==0||c.Z==0;
        foreach(var c in map.Cells)
        {
            if(c.Kind<0 || c.Mountain || Math.Abs(c.X)>16 || Math.Abs(c.Z)>12)continue;
            if(!(Main(c) || c.Z%4==0 && Math.Abs(c.X)<=14 || c.X%4==0 && Math.Abs(c.Z)<=12))continue;
            if(c.Water && !Main(c) && (c.Z%8!=0 || c.X==0) && c.X%8!=0)continue;
            Plan(c,1);
        }
        var seed=new Random(916);
        foreach(var c in map.Cells.OrderBy(p=>Math.Abs(p.X)+Math.Abs(p.Z)))
        {
            if(c.Kind!=0 || c.Water || c.Mountain || !map.Adjacent(c).Any(n=>n.Kind==1))continue;
            if(Math.Abs(c.Z)>11 || Math.Abs(c.X)>15 || seed.NextDouble()<.19)continue;
            double chance=seed.NextDouble();
            int k=chance switch{
                <.075=>5,<.225 when c.Waterfront=>6,<.22=>8,<.27=>9,<.34=>7,
                <.64 when c.Z<0=>10,<.59=>2,<.79=>3,_=>4};
            if(c.Z>5 && c.X>-5 && c.X<6)k=chance<.55?8:2;
            Plan(c,k);
        }
        // 外圈支线在湖岸和主河被截断。保留航道，单独接通这四处跨河段。
        foreach(var c in map.Cells.Where(c=>c.Water && (c.X==-12 && c.Z is >=-9 and <=-4
            || c.Z==12 && c.X is >=-12 and <=-8 || c.Z==12 && c.X is >=8 and <=12
            || c.Z==4 && c.X is >=8 and <=14)))Plan(c,1);
        return new(lots,200,true,sky?EstateData.Exhibition():null);
    }
}
