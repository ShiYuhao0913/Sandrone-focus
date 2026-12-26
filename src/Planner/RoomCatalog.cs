namespace Atelier;

internal static class RoomCatalog
{
    // 房间编号绑定造价与陈设，六个位置按从低到高、先西后东排列。-1 表示留空。
    private static readonly int[] ByPurpose=[1,2,3,4,0,5];
    public static int[] Suggested(Func<int,bool> hasRoom)=>ByPurpose.Select(i=>hasRoom(i)?i:-1).ToArray();
    public static bool Fits(int[]? order,int[] owned)=>order is {Length:6} &&
        order.Where(i=>i!=-1).Order().SequenceEqual(owned.Order());

    // 3.4.1 及以前只有前几间已购，布局末尾的编号是待解锁占位，不能计为新房。
    public static int[] LegacyLayout(int rooms,int[]? order)
    {
        var prior=order is {Length:6} && order.Take(rooms).Order().SequenceEqual(Enumerable.Range(0,rooms))
            ?order.Take(rooms):ByPurpose.Where(i=>i<rooms);
        return prior.Concat(Enumerable.Repeat(-1,6-rooms)).ToArray();
    }
    public static string Position(int slot)=>(slot/2+1)+"F · "+(slot%2==0?"西翼":"东翼");
    public static readonly string[] Names=["卧室","制图工坊","实验室","音乐休息室","茶会厅","藏书室"];
    // 每间房的首件都是主陈设，其余依次沿两侧展开。顺序也是存档中的槽号。
    public static readonly string[][] Items=[
        ["云缎四柱床","胡桃木衣橱","月镜妆台","礼服人台","贵妃榻","夜读床柜"],
        ["倾斜绘图桌","量具挂架","卷轴柜","关节装配臂","铜版印机","工坊沙盘"],
        ["感应环炉","蒸馏台","精密显微台","蓄能塔","蒸汽仪表箱","晶簇样品台"],
        ["三角钢琴","管风琴","窗边琴谱柜","金弦竖琴","丝绒沙发","黄铜留声机"],
        ["瓷花茶席","骨瓷餐柜","银壶茶炉","山茶盆景","会客软榻","点心推车"],
        ["行星仪","馆藏书墙","手稿展柜","观星望远镜","扶手读椅","抄书台"]
    ];
}
