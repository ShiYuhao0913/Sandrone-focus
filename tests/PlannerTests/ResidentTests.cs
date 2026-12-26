using Atelier;
using System.Text.Json;

internal static class ResidentTests
{
    public static void Run(Action<bool,string> check)
    {
        DateTime day=new(2026,12,25,0,0,0,DateTimeKind.Local);
        int[] bare=new int[6],founded=[1,0,0,0,0,0],built=[3,3,3,3,3,3];
        var estate=new EstateData();
        var camp=ResidentRoutine.At(day.AddMinutes(9).AddSeconds(59),bare,estate);
        check(camp.Kind=="camp" && camp.Start==day && camp.End==day.AddMinutes(10) &&
            ResidentRoutine.Count(bare,estate)==1,"开工前在河谷营地筹备，按本地整十分换段");
        check(Enumerable.Range(0,12).Select(i=>ResidentRoutine.At(day.AddMinutes(10*i),bare,estate).Action)
            .Distinct().Count()>=4,"只有营地时也会踏勘、读清单、看图纸和饮茶");
        check(Enumerable.Range(0,12).Select(i=>ResidentRoutine.At(day.AddMinutes(10*i),founded,estate).Action)
            .SequenceEqual(Enumerable.Range(0,12).Select(i=>i%2==0?"work":"walk")),"基础工坊独立运转时切换工作和巡检");
        estate.Rooms=1;estate.RoomIds=[4];estate.RoomOrder=[-1,-1,-1,-1,-1,4];
        var tea=ResidentRoutine.At(day.AddHours(20),founded,estate);
        check(tea is {Kind:"room",Id:4,Action:"tea",FurnitureSlot:-1} &&
            tea.Place.Contains("3F") && tea.Place.Contains("东翼"),"首间茶会厅可在夜间用随身茶具开茶会");
        check(ResidentRoutine.At(tea.End.AddTicks(-1),founded,estate)==tea &&
            ResidentRoutine.At(tea.End,founded,estate) is {Kind:"landmark",Id:0},"整段行程不跳动，下一段回工坊");
        estate.RoomOrder=[4,-1,-1,-1,-1,-1];
        estate.Furniture[24]=1;
        var moved=ResidentRoutine.At(day.AddHours(20),founded,estate);
        check(moved.Place.Contains("1F") && moved.Place.Contains("西翼") && moved.FurnitureSlot==0 &&
            moved.Activity.Contains("瓷花茶席"),"换房后沿用新位置，陈设安装后出现对应活动");
        estate.Furniture[24]=0;estate.Furniture[29]=1;
        check(Enumerable.Range(0,18).Any(i=>ResidentRoutine.At(day.AddMinutes(10*i),founded,estate).FurnitureSlot==5),
            "只买了一辆点心推车，也会在往返两地的茶会中使用");
        estate.Decks[0]=1;
        check(ResidentRoutine.Count(founded,estate)==2,"未投产升降台不进入巡检");
        estate.Decks[0]=2;
        check(ResidentRoutine.Places(day,founded,estate).Last() is {Kind:"deck",Id:0,Action:"work"},
            "首座动力炉投产后有自己的工作行程");

        var full=EstateData.Exhibition();
        var map=MetroMap.Showcase(true);
        var before=JsonSerializer.Serialize(full);
        var places=ResidentRoutine.Places(day,built,full,map);
        var unlocked=places.Select(v=>(v.Kind,v.Id)).ToHashSet();
        check(places.Length==67 && unlocked.Count==places.Length && ResidentRoutine.Count(built,full,map)==67 &&
            ResidentRoutine.Count(built,full)==58,"竣工城有六间房、六处地标、四十六个工位和九类地面街区");
        check(places.Where(v=>v.Kind=="lot").All(v=>ResidentRoutine.Lot(map,v.Id) is {Operating:true} c &&
            map.Cells.All(other=>!other.Operating || other.Kind!=v.Id || other.Level<=c.Level)),
            "同类设施仅去一处已投用的最高级地块");
        var unlinked=new MetroMap([new Lot(2,6,4,0,0)],20,true);
        check(unlinked.At(2,6) is {Kind:4,Operating:false} && ResidentRoutine.Lot(unlinked,4)==null &&
            ResidentRoutine.Count(founded,new(),unlinked)==1,"未通轨道或停产的街区不会被选中");
        check(places.Where(v=>v.Kind=="deck" && SpirePlan.Kind(v.Id)==5).All(v=>v.Action=="work" &&
            v.Activity.Contains("研究")) && places.Single(v=>v is {Kind:"room",Id:5}).Action=="read" &&
            places.Single(v=>v is {Kind:"room",Id:4}).Action=="tea","图鉴按场所展示研究、读书和茶会");
        ResidentVisit At(int hour)=>ResidentRoutine.At(day.AddHours(hour),built,full,map);
        check(At(10).Place.Contains("研究院") && At(15).Action=="tea" && At(20).Action=="tea" &&
            At(23).Place.Contains("藏书室") && At(23).Action=="read","白天研究、午后及晚间茶会、夜间读书");
        check(At(14).Place.Contains("研究院") && At(10).Id!=At(14).Id,"已建多座研究院时上下午轮换");
        var appointment=ResidentRoutine.At(At(15).End,built,full,map);
        check(appointment.Place==At(14).Place && appointment.Action=="work","下午茶后返回当值的研究院继续工作");
        check(Enumerable.Range(7,12).All(hour=>ResidentRoutine.At(day.AddHours(hour).AddMinutes(20),built,full,map).Kind=="lot"),
            "晨间与午后均有街区巡访");

        var seen=new HashSet<(string,int)>();
        var furniture=new HashSet<int>();
        ResidentVisit? prior=null;
        for(int i=0;i<144*14;i++)
        {
            var now=day.AddMinutes(i*10);
            var v=ResidentRoutine.At(now,built,full,map);
            if(v!=ResidentRoutine.At(now.AddMinutes(10).AddTicks(-1),built,full,map) ||
               v.Start!=now || v.End!=now.AddMinutes(10) ||
               !unlocked.Contains((v.Kind,v.Id)) || prior!=null && prior.Kind==v.Kind && prior.Id==v.Id ||
               v.Action is not ("idle" or "walk" or "read" or "tea" or "work" or "music" or "rest"))
                throw new InvalidOperationException($"无效行程 {now} {prior} → {v}");
            seen.Add((v.Kind,v.Id));
            if(v.FurnitureSlot>=0)furniture.Add(v.Id*6+v.FurnitureSlot);
            prior=v;
        }
        check(seen.SetEquals(unlocked),"连续十四日跨日无断档、无相邻重复，所有目的地都可抵达");
        check(furniture.Count==36,$"全部陈设对应活动均可触发，实际触发 {furniture.Count} 件");
        check(JsonSerializer.Serialize(full)==before,"跟随与查看图鉴不会更改城建账本");
    }
}
