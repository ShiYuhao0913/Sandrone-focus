using Atelier;
using System.Text.Json;

internal static class SpireTests
{
    public static void Run(Action<bool,string> check)
    {
        // 在水平面检查同层桥的通行包络。两端之外至少还要避开整座平台。
        static double D(int i,int j)
        {
            var a=SpirePlan.Point(i);var b=SpirePlan.Point(j);
            return Math.Sqrt(Math.Pow(b.x-a.x,2)+Math.Pow(b.z-a.z,2));
        }
        static double Side(int i,int j,int k)
        {
            var a=SpirePlan.Point(i);var b=SpirePlan.Point(j);var c=SpirePlan.Point(k);
            return (b.x-a.x)*(c.z-a.z)-(c.x-a.x)*(b.z-a.z);
        }
        static double Clearance(int i,int j,int k)
        {
            double span=D(i,j),p=D(i,k),q=D(j,k);
            if(q*q>=p*p+span*span)return p;
            if(p*p>=q*q+span*span)return q;
            return Math.Abs(Side(i,j,k))/span;
        }
        check(SpirePlan.Step>5.7+1.4 && SpirePlan.FirstDeck>8.2+1.4,"相邻层屋顶与桥底、地面与第一层分开");
        var atlas=MetroMap.Showcase(true);
        var plain=new MetroMap([],0,true);
        check(SpirePlan.Sites.All(p=>plain.At(p.x,p.z) is {Kind:0,Water:false,Mountain:false} &&
            atlas.At(p.x,p.z) is {Kind:0,Pier:true}),"所有塔脚独占陆地格，展城不覆盖建筑或轨道");
        check(SpirePlan.Sites.Select(p=>Math.Sqrt(p.x*p.x+p.z*p.z)*MetroMap.Span).Min()>16,"承重井避开飞艇和运河");
        for(int floor=0;floor<SpirePlan.Floors;floor++)
        {
            var links=SpirePlan.Links(floor).ToArray();
            var nodes=SpirePlan.All.Where(i=>i/SpirePlan.Columns==floor).ToArray();
            check(nodes.All(i=>SpirePlan.Kind(i) is >=0 and <8 && SpirePlan.Neighbours(i).Any()),"每座站台有工位与接驳");
            check(nodes.All(i=>nodes.All(j=>i==j || D(i,j)>10.75)),"站台外廓不重叠，桥端留出停车位");
            foreach(var (a,b) in links)
            {
                check(a!=b && nodes.Contains(a) && nodes.Contains(b) && nodes.All(k=>k==a || k==b || Clearance(a,b,k)>6.5),
                    $"桥梁 {a}—{b} 绕开其余塔身");
                check(!links.Any(e=>Side(a,b,e.a)*Side(a,b,e.b)<0 && Side(e.a,e.b,a)*Side(e.a,e.b,b)<0),
                    $"同层桥梁 {a}—{b} 不交叉");
                var mid=SpirePlan.Point(a);var end=SpirePlan.Point(b);
                if(floor==0)
                {
                    double near=Enumerable.Range(0,101).Min(n=>Math.Sqrt(Math.Pow(mid.x+(end.x-mid.x)*n/100,2)+Math.Pow(mid.z+(end.z-mid.z)*n/100,2)));
                    check(near>7,"首层桥梁绕过中央私邸");
                }
                foreach(int k in SpirePlan.Neighbours(a).Where(k=>k!=b))
                    check((D(a,k)*D(a,k)+D(a,b)*D(a,b)-D(b,k)*D(b,k))/(2*D(a,k)*D(a,b))<Math.Cos(23*Math.PI/180),"站口夹角需容纳两路轨道与护栏");
            }
        }
        var now=new DateTime(2026,12,25);
        var folder=Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory,"spire-"+Guid.NewGuid().ToString("N")));
        string path=Path.Combine(folder.FullName,"planner.json");
        string homePath=Path.Combine(folder.FullName,"home.json");
        try
        {
            File.WriteAllText(homePath,"""{"Founded":true,"Target":-1,"Estate":{"Rooms":1}}""");
            var legacy=new PlannerHost(()=>now,homePath);
            check(legacy.Data.Estate.Layout().SequenceEqual(new[]{0,-1,-1,-1,-1,-1}) &&
                legacy.Spent==8,"旧存档中的首间卧室保留一楼西翼原址");
            File.WriteAllText(homePath,"""{"Founded":true,"Target":-1,"Estate":{"Rooms":3,"RoomOrder":[2,0,1,3,4,5]}}""");
            legacy=new PlannerHost(()=>now,homePath);
            check(legacy.Data.Estate.Layout().SequenceEqual(new[]{2,0,1,-1,-1,-1}) &&
                legacy.Spent==88 && !legacy.Data.Estate.HasRoom(3),"旧自定义布局不把预留房型当成已购买");
            legacy.Data.Entries.Add(new(){Focus=true,Start=now.AddMinutes(-568),End=now});
            check(legacy.OpenRoom(5,5) && legacy.Balance==0,"旧存档可直接在三楼东翼加建藏书室");
            legacy=new PlannerHost(()=>now,homePath);
            check(legacy.Data.Estate.Layout().SequenceEqual(new[]{2,0,1,-1,-1,5}) &&
                legacy.Data.Estate.HasRoom(5) && legacy.Balance==0,"跨版本扩建后重载保留已有位置和余额");
            var sample=new EstateData{Rooms=1,RoomOrder=[-1,-1,-1,-1,-1,4]};
            check(sample.HasRoom(4) && !sample.HasRoom(0) && sample.Expense==240 &&
                sample.Layout().SequenceEqual(sample.RoomOrder),"渲染快照中的空位保持空置");
            var invalid=new EstateData{Rooms=2,RoomIds=[4,4]};
            check(!invalid.Valid(legacy.Data),"存档不接受重复房型");
            invalid.RoomIds=[4,6];
            check(!invalid.Valid(legacy.Data),"存档不接受无效房型");
            invalid.RoomIds=[4,5];invalid.Furniture[0]=1;
            check(!invalid.Valid(legacy.Data),"未建卧室时不能保存卧室家具");
            invalid.RoomOrder=[0,1,-1,-1,-1,-1];invalid.Furniture[0]=0;invalid.Furniture[30]=2;
            check(invalid.Valid(legacy.Data) && invalid.Layout().SequenceEqual(new[]{-1,-1,-1,4,-1,5}) &&
                invalid.Furniture[30]==2,"布局与房型冲突时按用途恢复茶会厅与藏书室，保留陈设");
            // 逐一覆盖第一间房的全部 36 种选择，包含任意位置的单间装修和空位换层。
            int[] prices=[8,25,55,120,240,480];
            for(int id=0;id<6;id++)
            for(int slot=0;slot<6;slot++)
            {
                var single=new PlannerHost(()=>now);
                single.Found();
                single.Data.Entries.Add(new(){Focus=true,Start=now.AddDays(-1),End=now});
                int fixtureCost=SpirePlan.ItemCost(id*6,0);
                var target=Enumerable.Repeat(-1,6).ToArray();
                target[(slot+3)%6]=id;
                check(single.OpenRoom(id,slot) && single.Data.Estate.Layout()[slot]==id &&
                    single.Furnish(id,0) && single.Decorate(id,(id+1)%6) && single.ArrangeRooms(target) &&
                    single.Spent==prices[id]+fixtureCost && single.Data.Estate.Valid(single.Data) &&
                    single.Data.Estate.Layout().SequenceEqual(target) && single.Data.Estate.Furniture[id*6]==1 &&
                    single.Data.Estate.Finishes[id]==(id+1)%6,$"{RoomCatalog.Position(slot)} 首建{RoomCatalog.Names[id]}，迁移后装修和支出保持一致");
            }
            File.WriteAllText(homePath,"""{"Founded":false,"Target":-1}""");
            // 先在三楼东翼建茶会厅，再按任意顺序填入其他房型。每次购买后均从磁盘重载。
            var home=new PlannerHost(()=>now,homePath);
            check(!home.OpenRoom(4,5) && !home.Data.Founded && home.Spent==0,"齿轮不足时不会开辟房间或建城");
            home.Data.Entries.Add(new(){Focus=true,Start=now.AddMinutes(-240),End=now});
            int[] rooms=[4,5,1,2,0,3],slots=[5,2,4,1,3,0],expected=[-1,-1,-1,-1,-1,-1];
            for(int i=0;i<prices.Length;i++)
            {
                int id=rooms[i],slot=slots[i];
                if(i>0)
                {
                    check(!home.OpenRoom(id,slot) && home.Balance==0,"逐间开辟不能透支");
                    home.Data.Entries[0].Start=home.Data.Entries[0].Start.AddMinutes(-prices[id]);
                    check(!home.OpenRoom(id,5) && !home.OpenRoom(4,slot) && home.Balance==prices[id],
                        "已用位置和已购房型均不可重复购买");
                }
                check(home.OpenRoom(id,slot) && home.Data.Founded && home.Balance==0,"首间房同时免费建城，任选位置并按房型原价结算");
                expected[slot]=id;
                home=new PlannerHost(()=>now,homePath);
                check(home.Warning=="" && home.Recovery=="" && home.Data.Estate.Rooms==i+1 &&
                    home.Data.Estate.Decks.All(d=>d==0) && home.Balance==0 && home.Data.Estate.Layout().SequenceEqual(expected),
                    "没有高架也能重载私邸位置和账本");
                if(i==0)
                {
                    check(!home.ArrangeRooms([0,-1,-1,-1,-1,-1]) && !home.ArrangeRooms([-1,-1,-1,-1,-1,-1]) &&
                        !home.ArrangeRooms([4,-1,-1,-1,-1,4]),"布局不得改换房型、移除房间或复制已购房间");
                    check(home.Decorate(4,2) && !home.Decorate(0,1) && home.ArrangeRooms([-1,4,-1,-1,-1,-1]),
                        "第一间可独立换装潢和移到空位");
                    check(home.ArrangeRooms(null) && home.Data.Estate.Layout().SequenceEqual(new[]{-1,-1,-1,4,-1,-1}),
                        "仅有茶会厅时按用途分区只占用二楼东翼");
                    check(home.ArrangeRooms(expected) && home.Balance==0 && home.Data.Estate.Finishes[4]==2,
                        "移回原处保留装潢且不扣齿轮");
                }
            }
            check(home.Spent==928 && !home.OpenRoom(6,0),"六间私邸开辟费用不含任何高架开支");
            File.WriteAllText(path,"{\"Founded\":true,\"Target\":-1}");
            var host=new PlannerHost(()=>now,path);
            check(host.Data.Founded && host.Data.Estate.Expense==0 && host.Warning=="","旧存档可继续建造");
            check(!host.RaiseDeck(0) && !host.OpenRoom(0,0) && host.Spent==0,"不能透支或用地面补贴支付高架和家具");
            host.Data.Entries.Add(new(){Focus=true,Start=now.AddDays(-100),End=now});
            check(!host.RaiseDeck(12)&&!host.RaiseDeck(71)&&!host.OpenRoom(2,6)&&!host.OpenRoom(-1,2)&&!host.Furnish(0,0),
                "拒绝悬空站台、无效位置、无效房型及未解锁家具");
            var point=SpirePlan.Sites[0];
            check(host.Zone([point],2,0,out _) && !host.RaiseDeck(0),"保护已有地面工位");
            check(host.Zone([point],0,0,out _) && host.RaiseDeck(0),"腾出地基后落成升降井");
            check(!host.Zone([point],1,0,out _) && host.UndoPlan().Contains("升降井"),"轨道和撤销操作都不能穿过升降井");
            check(!host.RaiseDeck(12) && host.RaiseDeck(0),"下层投产后才可继续新建上层");
            var saved=new PlannerHost(()=>now,path);
            check(saved.Data.Estate.Decks[0]==2 && saved.Data.Estate.Installed==1 && saved.Data.Estate.Links==0 &&
                saved.Balance==host.Balance && saved.Town.At(point.x,point.z)!.Pier,"仅有一座高架工位的存档重读后保留原址、阶段和余额");
            check(host.RaiseDeck(12),"已投产的 A1 可承接 A2");
            int rate=host.Efficiency(0);
            check(host.RaiseDeck(1) && host.Data.Estate.Links==1 && host.Efficiency(0)==rate,"搭桥只需站台，单侧投产无加成");
            check(host.RaiseDeck(1) && host.Efficiency(0)>rate,"投产的站点互通后增加货运效率");
            foreach(int i in SpirePlan.All)
                while(host.Data.Estate.Decks[i]<3)check(host.RaiseDeck(i),"所有站台都能实际修建至终级");
            for(int i=0;i<6;i++)
            {
                check(host.OpenRoom(i,i) && !host.OpenRoom(i,i),"房间不可重复购买");
                check(RoomCatalog.Fits(host.Data.Estate.Layout(),Enumerable.Range(0,i+1).ToArray()),"所有已建房间都恰好有一个位置");
                if(i==1)
                {
                    check(!host.ArrangeRooms([0,2,-1,-1,-1,-1]),"不能调入尚未解锁的房间");
                    check(host.ArrangeRooms([0,1,-1,-1,-1,-1]),"两房时可选择自定布局");
                }
                if(i==2)
                {
                    check(host.Data.Estate.Layout().SequenceEqual(new[]{0,1,2,-1,-1,-1}),"新房间不打乱已保存的自定布局");
                }
                for(int j=0;j<6;j++)
                    check(host.Furnish(i,j)&&host.Furnish(i,j)&&host.Furnish(i,j)&&!host.Furnish(i,j),"完整三级陈设");
            }
            check(host.Decorate(3,2) && !host.Decorate(0,6),"选择墙饰并拒绝无效配色");
            check(host.ArrangeRooms(null),"恢复自动分区");
            var order=host.Data.Estate.Layout();
            check(order.SequenceEqual(new[]{1,2,3,4,0,5}),"工作、休闲、起居各自成层");
            check(!host.ArrangeRooms([1,1,2,3,4,0]) && !host.ArrangeRooms([-1,0,1,2,3,4]),"拒绝重复和无效房间号");
            long balance=host.Balance;
            check(host.ArrangeRooms([3,2,1,0,4,5]) && host.Balance==balance,"跨层调整保留投入，不扣齿轮");
            var restored=new PlannerHost(()=>now,path);
            check(restored.Data.Estate.Finishes[3]==2,"装潢跟随房间存档");
            check(restored.Data.Estate.Layout()[0]==3 && restored.Data.Estate.Layout()[2]==1,"重启后还原自定房间位置");
            var fixture=restored.Data.Estate;
            fixture.RoomOrder=[1,1];
            check(fixture.Valid(restored.Data) && fixture.RoomOrder==null && fixture.Finishes[3]==2,"可恢复损坏的排布，不损失原有装修");
            var full=EstateData.Exhibition();
            check(restored.Warning=="" && restored.Spent==host.Spent && restored.Data.Estate.Expense==full.Expense &&
                restored.Data.Estate.Furniture.All(x=>x==3) && restored.Data.Estate.Links==SpirePlan.Edges.Length,"进度、账本和交通网络重载一致");
            check(full.Expense==52389 && full.Links==54 && SpirePlan.All.Length==46 && !host.RaiseDeck(0) && host.Data.Estate.Valid(host.Data),"图纸数量、造价与手册一致且不允许重复扣款");
            var broken=JsonSerializer.Deserialize<PlannerData>(File.ReadAllText(path))!;
            broken.Estate.Decks[0]=0;
            check(!broken.Estate.Valid(broken),"存档中不接受悬空站台");
            Console.WriteLine($"垂直城区共 {SpirePlan.All.Length} 个站台、{full.Links} 条桥、{full.Expense} 枚齿轮。");
        }
        finally
        {
            foreach(string file in new[]{path,homePath})
                foreach(string suffix in new[]{"",".bak",".tmp"})File.Delete(file+suffix);
            folder.Delete();
        }
    }
}
