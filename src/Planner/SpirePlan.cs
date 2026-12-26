namespace Atelier;

// 塔序沿岛岸顺时针。坐标用原城建网格，空中桥梁使用与轨道相同的世界坐标。
internal static class SpirePlan
{
    public const int Columns=12,Floors=6,Count=Columns*Floors;
    public const double FirstDeck=10,Step=7.5;
    public static readonly (int x,int z)[] Sites=[
        (-7,-5),(-3,-7),(1,-6),(5,-7),(7,-3),(6,1),
        (7,5),(3,6),(-1,5),(-5,6),(-7,3),(-9,-1)];
    public static readonly int[] Heights=[5,6,4,6,5,3,4,2,1,3,4,3];
    public static readonly string[] Bands=["动力基座","铸造环廊","空中街巷","浮庭花园","精密学宫","星钟天台"];
    public static readonly string[] Works=["动力炉","转运站","精密铸坊","工匠公寓","空中花园","研究院","报时塔","星象台"];
    public static readonly string[] Use=[
        "给升降井供能","装卸货箱，接驳上下行列车","为制图工坊铸造工具","安置轮班工匠",
        "为茶会厅培育花草","校准实验仪器","校准所有车站的时刻","为飞空航线测定方位"];
    // 同一层有环线和跨区捷径。上层只用较高的塔换乘，不在中途跨过未完工的站点。
    private static readonly (int,int)[][] Chords=[
        [(11,2),(5,7),(8,10)],[(1,10),(2,9)],[(0,5),(11,6)],[(1,6),(2,4)],[],[]];
    private static readonly int[][] Uses=[
        [0,1,2,0,1,2,0,1,3,2,1,0],
        [2,5,1,2,0,3,1,4,-1,2,3,1],
        [3,2,5,3,1,4,3,-1,-1,4,1,3],
        [4,5,4,6,5,-1,4,-1,-1,-1,6,-1],
        [5,6,-1,5,7,-1,-1,-1,-1,-1,-1,-1],
        [-1,7,-1,6,-1,-1,-1,-1,-1,-1,-1,-1]];
    public static bool Exists(int id)=>id>=0 && id<Count && id/Columns<Heights[id%Columns];
    public static int Kind(int id)=>Uses[id/Columns][id%Columns];
    public static string Code(int id)=>$"{(char)('A'+id%Columns)}{id/Columns+1}";
    public static string Name(int id)=>Code(id)+" · "+Works[Kind(id)];
    public static (double x,double y,double z) Point(int id)
    {
        var (x,z)=Sites[id%Columns];return (x*MetroMap.Span,FirstDeck+Step*(id/Columns),z*MetroMap.Span);
    }
    public static IEnumerable<(int a,int b)> Links(int floor)
    {
        int start=floor*Columns;
        int[] ring=Enumerable.Range(start,Columns).Where(Exists).ToArray();
        for(int i=1;i<ring.Length;i++)yield return (ring[i-1],ring[i]);
        if(ring.Length>2)yield return (ring[^1],ring[0]);
        foreach(var (i,j) in Chords[floor])yield return (start+i,start+j);
    }
    public static readonly int[] All=Enumerable.Range(0,Count).Where(Exists).ToArray();
    public static readonly (int a,int b)[] Edges=Enumerable.Range(0,Floors).SelectMany(Links).ToArray();
    public static IEnumerable<int> Neighbours(int id)=>Links(id/Columns).Where(e=>e.a==id||e.b==id).Select(e=>e.a==id?e.b:e.a);
    private static readonly int[][] Price=[
        [8,18,36],[30,70,110],[84,185,360],[170,410,745],[420,795,1510],[825,1690,3200]];
    public static int Cost(int id,int stage)=>stage>=3?0:Price[id/Columns][stage];
    public static readonly int[] KeyPrices=[8,25,55,120,240,480];
    public static int ItemCost(int item,int stage)=>stage>=3?0:(stage switch{0=>8,1=>21,_=>48})*(1+item/6)+item%6*3;
}

internal sealed class EstateData
{
    public int[] Decks {get;set;}=new int[SpirePlan.Count];
    public int Rooms {get;set;}
    public int[] Furniture {get;set;}=new int[36];
    public int[] Finishes {get;set;}=[0,1,2,3,4,5];
    // 已建房型和摆放位置分开保存，位置损坏时仍能恢复已购房间、装潢和支出。
    public int[]? RoomIds {get;set;}
    public int[]? RoomOrder {get;set;}
    public bool HasRoom(int id)
    {
        if(id is <0 or >=6)return false;
        if(RoomIds!=null)return RoomIds.Contains(id);
        return RoomOrder!=null && RoomOrder.Contains(-1)?RoomOrder.Contains(id):id<Rooms;
    }
    public int[] SuggestedLayout()=>RoomCatalog.Suggested(HasRoom);
    public int[] Layout()
    {
        if(RoomIds==null && RoomOrder?.Contains(-1)!=true)return RoomCatalog.LegacyLayout(Rooms,RoomOrder);
        return RoomOrder==null?SuggestedLayout():(int[])RoomOrder.Clone();
    }
    public bool Valid(PlannerData data)
    {
        if(Decks is not {Length:SpirePlan.Count} || Furniture is not {Length:36} || Rooms is <0 or >6 ||
            Finishes is not {Length:6} || Finishes.Any(i=>i is <0 or >=6))return false;
        for(int i=0;i<Decks.Length;i++)
        {
            if(Decks[i]==0)continue;
            if(!data.Founded || Decks[i] is <1 or >3 || !SpirePlan.Exists(i))return false;
            if(i>=SpirePlan.Columns){if(Decks[i-SpirePlan.Columns]<2)return false;}
            else if(data.Lots.Any(p=>(p.X,p.Z)==SpirePlan.Sites[i]))return false;
        }
        if(!data.Founded && Rooms>0)return false;
        if(RoomIds==null)
        {
            // 沿用旧存档已经看到的楼层，扩建时不会自动重排。
            var prior=Layout();
            RoomIds=prior.Where(id=>id!=-1).ToArray();
            if(RoomOrder!=null || !prior.SequenceEqual(SuggestedLayout()))RoomOrder=prior;
        }
        if(RoomIds.Length!=Rooms || RoomIds.Any(id=>id is <0 or >=6) || RoomIds.Distinct().Count()!=Rooms)return false;
        for(int i=0;i<Furniture.Length;i++)if(Furniture[i]<0 || Furniture[i]>(HasRoom(i/6)?3:0))return false;
        if(RoomOrder!=null && !RoomCatalog.Fits(RoomOrder,RoomIds))RoomOrder=null;
        return true;
    }
    public int Installed=>Decks.Count(value=>value>=2);
    public int Links=>SpirePlan.Edges.Count(e=>Decks[e.a]>0 && Decks[e.b]>0);
    public int Expense
    {
        get
        {
            int result=0;
            for(int i=0;i<6;i++)if(HasRoom(i))result+=SpirePlan.KeyPrices[i];
            foreach(int i in SpirePlan.All)
                for(int j=0;j<Decks[i];j++)result+=SpirePlan.Cost(i,j);
            for(int i=0;i<Furniture.Length;i++)
                for(int j=0;j<Furniture[i];j++)result+=SpirePlan.ItemCost(i,j);
            return result;
        }
    }
    // 线路要连到已投产的站才获得加成。每条货运线偏好不同的产业组合。
    public int Bonus(int route)
    {
        int points=0;
        foreach(var (a,b) in SpirePlan.Edges)
        {
            if(Decks[a]<2 || Decks[b]<2)continue;
            int weight(int id)=>SpirePlan.Kind(id) switch{1 or 6=>1,0 or 4=>route==0?2:0,2 or 3=>route==1?2:0,_=>route==2?2:0};
            points+=weight(a)+weight(b)+(Decks[a]==3 && Decks[b]==3?1:0);
        }
        return Math.Min(25,(points+3)/4);
    }
    public static EstateData Exhibition()
    {
        var full=new EstateData{Rooms=6,RoomIds=[0,1,2,3,4,5]};
        Array.Fill(full.Furniture,3);
        foreach(int id in SpirePlan.All)full.Decks[id]=3;
        return full;
    }
}

internal sealed partial class PlannerHost
{
    public string BlockedDeck(int id)
    {
        if(!Data.Founded || !SpirePlan.Exists(id))return "请先建立河心岛工坊。";
        var stages=Data.Estate.Decks;
        if(stages[id]>=3)return "本层已精修完成。";
        if(id>=SpirePlan.Columns && stages[id-SpirePlan.Columns]<2)
            return "先投产正下方的 "+SpirePlan.Name(id-SpirePlan.Columns)+"，接通承重井。";
        var (x,z)=SpirePlan.Sites[id%SpirePlan.Columns];
        if(Town.At(x,z) is {Kind:not 0} c)return $"塔基 ({x}, {z}) 已有{MetroMap.Names[c.Kind]}，请先在城建腾出。";
        return "";
    }
    private bool CanSpend(int cost,bool allowFounding=false)
    {
        if(cost<=0 || !Data.Founded && !allowFounding)return false;
        if(Balance>=cost)return true;
        Notify($"还差 {cost-Balance} 枚齿轮。");return false;
    }
    public bool RaiseDeck(int id)
    {
        string reason=BlockedDeck(id);
        if(reason.Length>0){Notify(reason);return false;}
        var decks=Data.Estate.Decks;
        if(!CanSpend(SpirePlan.Cost(id,decks[id])))return false;
        decks[id]++;
        if(id<SpirePlan.Columns && decks[id]==1)town=null;
        var note=SpirePlan.Name(id)+" · "+new[]{"","升降台就位","工位投产","精修完成"}[decks[id]];
        Save(note,false);
        if(decks[id]==2)Reward?.Invoke(SpirePlan.Kind(id)==6?42:39,note);
        return true;
    }
    public bool OpenRoom(int room,int slot)
    {
        var home=Data.Estate;
        if(room is <0 or >=6 || slot is <0 or >=6 || home.HasRoom(room))return false;
        var plan=home.Layout();
        if(plan[slot]!=-1 || !CanSpend(SpirePlan.KeyPrices[room],allowFounding:true))return false;
        // 允许先建家，免费工坊与首间房同时落盘，选址和预算不足不会触发建城。
        if(!Data.Founded){Data.Founded=true;town=null;}
        plan[slot]=room;
        home.RoomOrder=plan;
        home.RoomIds=plan.Where(id=>id!=-1).ToArray();
        home.Rooms=home.RoomIds.Length;
        string note=RoomCatalog.Position(slot)+" · "+RoomCatalog.Names[room]+"已建成";
        Save(note,false);Reward?.Invoke(40,note);return true;
    }
    public bool Furnish(int room,int slot)
    {
        var home=Data.Estate;
        if(!home.HasRoom(room) || slot is <0 or >=6)return false;
        int i=room*6+slot;
        if(!CanSpend(SpirePlan.ItemCost(i,home.Furniture[i])))return false;
        home.Furniture[i]++;
        Save(RoomCatalog.Items[room][slot]+" · "+new[]{"","已安放","精作完成","典藏完成"}[home.Furniture[i]],false);
        if(home.Furniture.Skip(room*6).Take(6).Sum()==18)
            Reward?.Invoke(38,RoomCatalog.Names[room]+" · 全室典藏");
        return true;
    }
    public bool Decorate(int room,int style)
    {
        var home=Data.Estate;
        if(!home.HasRoom(room) || style is <0 or >=6 || home.Finishes[room]==style)return false;
        home.Finishes[room]=style;
        Save(RoomCatalog.Names[room]+"已重新装饰。",false);return true;
    }
    public bool ArrangeRooms(int[]? order)
    {
        var home=Data.Estate;
        if(home.Rooms==0)return false;
        var owned=home.RoomIds??home.Layout().Where(id=>id!=-1).ToArray();
        if(order!=null && !RoomCatalog.Fits(order,owned))return false;
        home.RoomIds=owned;
        home.RoomOrder=order==null?null:(int[])order.Clone();
        Save(order==null?"已按房间用途自动安排楼层。":"私邸布局已保存，家具和装潢随房间移动。",false);
        return true;
    }
}
