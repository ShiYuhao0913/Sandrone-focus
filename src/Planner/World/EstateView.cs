namespace Atelier;

// 视口只拿快照。切换楼层或在预览中进入宅邸时，绝不把演示等级回写进账本。
internal sealed class EstateView
{
    public static readonly EstateView Ground=new(new(),false);
    // Sky 表示高架施工视图。全城只叠加已经落成的构件，不启用选址和剖切。
    public readonly bool Sky,Manor,Overview;
    public bool HasDecks=>Sky || Overview;
    public readonly int Floor,Cut,Room,Finish;
    public const int Outside=-2,Whole=-1;
    public readonly int Section;
    private readonly int rooms;
    private readonly int[] stages;
    private readonly int[] layout,finishes,furniture;
    public readonly int[] Items;
    public EstateView(EstateData data,bool sky,int floor=0,int cut=0,int room=-1,bool manor=false,
        int section=Outside,int[]? arrangement=null,bool overview=false)
    {
        if(section>=Whole)room=-1;
        Sky=sky;Floor=floor;Cut=cut;Room=room;Manor=sky || manor;
        Overview=overview && !Manor && data.Decks.Any(d=>d>0);
        rooms=data.Rooms;
        Section=section;
        layout=rooms>0?(arrangement==null?data.Layout():(int[])arrangement.Clone()):[];
        finishes=Shared?(int[])data.Finishes.Clone():[];
        furniture=Shared?(int[])data.Furniture.Clone():[];
        Finish=room<0?-1:data.Finishes[room];
        stages=HasDecks?(int[])data.Decks.Clone():[];
        Items=room>=0?data.Furniture[(room*6)..(room*6+6)]:[];
    }
    public bool Solo=>Sky && Cut==2;
    public bool Shared=>Section>=Whole;
    public bool Inside=>Room>=0 || Shared;
    public int Occupied=>rooms;
    public int AtSlot(int slot)=>slot>=0 && slot<layout.Length?layout[slot]:-1;
    public int SlotOf(int id)=>Home(id)?Array.IndexOf(layout,id):-1;
    public bool VisibleRoom(int slot)=>AtSlot(slot)>=0 && (Section==Whole || Section==slot/2);
    public EstateView Suite(int id)=>new(new(){Rooms=rooms,Finishes=finishes,Furniture=furniture,RoomOrder=layout},false,room:id,manor:true);
    // 首次选址先展示六个候选位置。单层可预览尚未开工的楼层，外观只按实际建造高度绘制。
    public int Storeys=>Shared && rooms==0?3:Math.Max(Section+1,(Array.FindLastIndex(layout,id=>id>=0)+2)/2);
    public bool Home(int room)=>room>=0 && Array.IndexOf(layout,room)>=0;
    public bool Visible(int floor)=>Overview || Sky && (Cut==0 || floor==Floor || Cut==1 && floor<Floor);
    public bool Ghost(int id)=>Sky && id/SpirePlan.Columns==Floor && SpirePlan.Exists(id) && Stage(id)==0;
    public int Stage(int id)=>HasDecks && SpirePlan.Exists(id)?stages[id]:0;
    public EstateView BaseView()=>new(new(){Rooms=rooms,RoomOrder=layout},false,manor:Manor && !Sky);
    public bool Same(EstateView other)=>ReferenceEquals(this,other) ||
        Sky==other.Sky && Overview==other.Overview && Manor==other.Manor && rooms==other.rooms && Floor==other.Floor && Cut==other.Cut && Room==other.Room && Finish==other.Finish &&
        Section==other.Section && layout.SequenceEqual(other.layout) && finishes.SequenceEqual(other.finishes) &&
        furniture.SequenceEqual(other.furniture) && stages.SequenceEqual(other.stages) && Items.SequenceEqual(other.Items);
}
