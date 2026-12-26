namespace Atelier;

internal sealed record ResidentVisit(string Kind,int Id,string Place,string Activity,string Line,string Action,
    DateTime Start,DateTime End)
{
    // 本房间内的陈设序号。随身带来的书、图纸和茶杯不依赖某件家具。
    public int FurnitureSlot {get;init;}=-1;
}

internal static class ResidentRoutine
{
    private enum Area { Camp,Landmark,Room,Deck,Lot }
    private readonly record struct Stop(Area Area,int Id);
    private readonly record struct Act(string Pose,string Title,string Line);
    private const int Minutes=10,PerHour=60/Minutes,Capacity=12+SpirePlan.Count+9;

    // 所有入口使用同一份可达清单。升降台只有投产后才有可工作的设施。
    private static int Collect(int[] levels,EstateData estate,MetroMap? map,Span<Stop> open)
    {
        if(levels.Length==0 || levels[0]==0)
        {
            open[0]=new(Area.Camp,0);
            return 1;
        }
        int n=0;
        for(int i=0;i<PlannerHost.Sites.Length && i<levels.Length;i++)
            if(levels[i]>0)open[n++]=new(Area.Landmark,i);
        for(int i=0;i<RoomCatalog.Names.Length;i++)
            if(estate.HasRoom(i))open[n++]=new(Area.Room,i);
        foreach(int id in SpirePlan.All)
            if(estate.Decks[id]>=2)open[n++]=new(Area.Deck,id);
        if(map!=null)
        {
            int kinds=0;
            foreach(var c in map.Cells)
                if(c.Operating && c.Kind>=2)kinds|=1<<c.Kind;
            for(int id=2;id<MetroMap.Names.Length;id++)
                if((kinds&(1<<id))!=0)open[n++]=new(Area.Lot,id);
        }
        return n;
    }

    internal static Cell? Lot(MetroMap map,int id)
    {
        if(id<2 || id>=MetroMap.Names.Length)return null;
        // 地块顺序由坐标确定，同级的设施固定使用同一处。
        Cell? best=null;
        foreach(var c in map.Cells)
            if(c.Kind==id && c.Operating && (best==null || c.Level>best.Level))best=c;
        return best;
    }

    public static int Count(int[] levels,EstateData estate,MetroMap? map=null)=>
        Collect(levels,estate,map,stackalloc Stop[Capacity]);

    private static DateTime Start(DateTime now)=>now.Date.AddMinutes(now.Hour*60+now.Minute/Minutes*Minutes);

    public static ResidentVisit[] Places(DateTime now,int[] levels,EstateData estate,MetroMap? map=null)
    {
        Span<Stop> open=stackalloc Stop[Capacity];
        int n=Collect(levels,estate,map,open);
        var start=Start(now);
        var visits=new ResidentVisit[n];
        for(int i=0;i<n;i++)visits[i]=Describe(open[i],start,levels,estate,true);
        return visits;
    }

    public static ResidentVisit At(DateTime now,int[] levels,EstateData estate,MetroMap? map=null)
    {
        Span<Stop> open=stackalloc Stop[Capacity];
        int n=Collect(levels,estate,map,open);
        var start=Start(now);
        var stop=Select(open[..n],start);
        bool appointment=start.Hour==15 && start.Minute==10 && stop.Area==Area.Deck && SpirePlan.Kind(stop.Id)==5;
        return Describe(stop,start,levels,estate,start.Minute==0 || appointment);
    }

    private static Stop Anchor(ReadOnlySpan<Stop> open,int day,int hour)
    {
        // 只有工坊和一处新地点时，偶数时段留给新地点，奇数时段回工坊。
        if(open.Length<=2)return open[^1];
        var wish=hour switch
        {
            0 or 2 or 4 or 5=>new Stop(Area.Room,0),
            1 or 21 or 23=>new Stop(Area.Room,5),
            3 or 22=>new Stop(Area.Landmark,4),
            6 or 11=>new Stop(Area.Landmark,2),
            7 or 15 or 20=>new Stop(Area.Room,4),
            8=>new Stop(Area.Landmark,1),
            9=>new Stop(Area.Room,1),
            10 or 14=>new Stop(Area.Deck,5),
            12 or 19=>new Stop(Area.Room,3),
            16=>new Stop(Area.Room,2),
            17=>new Stop(Area.Landmark,3),
            18=>new Stop(Area.Landmark,5),
            _=>new Stop(Area.Landmark,0)
        };
        // 有多座研究院时分开轮值。尚未投产可回私邸的实验室。
        if(wish.Area==Area.Deck)
        {
            Span<Stop> labs=stackalloc Stop[SpirePlan.Count];
            int n=0;
            foreach(var stop in open)
                if(stop.Area==Area.Deck && SpirePlan.Kind(stop.Id)==wish.Id)labs[n++]=stop;
            if(n>0)return labs[(day+hour/4)%n];
            wish=new(Area.Room,2);
        }
        return open.Contains(wish)?wish:open[(day+hour)%open.Length];
    }

    private static Stop Select(ReadOnlySpan<Stop> open,DateTime start)
    {
        int day=(int)(start.Ticks/TimeSpan.TicksPerDay),hour=start.Hour;
        int part=start.Minute/Minutes;
        Stop current=Anchor(open,day,hour);
        if(open.Length==1 || part==0)return current;
        if(open.Length==2)return open[1-part%2];

        // 从本小时整点重放最多五次选择，切换页面、重新启动或回看同一时段都不会重新抽签。
        Stop earlier=default;
        for(int i=1;i<=part;i++)
        {
            var area=i switch
            {
                1 or 4=>Area.Deck,
                2 when hour is >=7 and <=18 && open[^1].Area==Area.Lot=>Area.Lot,
                3=>Area.Landmark,
                _=>Area.Room
            };
            int first=-1,count=0;
            for(int k=0;k<open.Length;k++)
                if(open[k].Area==area){if(first<0)first=k;count++;}
            // 每小时两趟高架巡检，按站台顺序轮换，避免拥有大量同类工位后一直重复第一座。
            int turn=day+(area is Area.Landmark or Area.Lot?hour:hour*2+(i>3?1:0));
            int wanted=count==0?(day+hour*PerHour+i)%open.Length:first+turn%count;
            var next=i==PerHour-1?Anchor(open,day+(hour+1)/24,(hour+1)%24):default;
            var choice=open[wanted];
            // 午后从茶席回到当值的研究院。仍用开放清单判断投产状态，缺站时沿用普通巡检。
            if(hour==15 && i==1 && current==new Stop(Area.Room,4))
            {
                var lab=Anchor(open,day,14);
                if(lab.Area==Area.Deck && SpirePlan.Kind(lab.Id)==5)choice=lab;
            }
            if(choice==current || choice==next || choice==earlier)
            {
                // 优先同类地点，避开上一站和下个整点的约定。只有三站时允许隔站返回。
                int best=-1;
                for(int offset=0;offset<open.Length;offset++)
                {
                    var stop=open[(wanted+offset)%open.Length];
                    if(stop==current || stop==next)continue;
                    int score=(stop!=earlier?2:0)+(stop.Area==area?1:0);
                    if(score>best){choice=stop;best=score;}
                }
            }
            earlier=current;current=choice;
        }
        return current;
    }

    private static ResidentVisit Describe(Stop stop,DateTime start,int[] levels,EstateData estate,bool signature)
    {
        int id=stop.Id,slot=start.Hour*PerHour+start.Minute/Minutes;
        // 小时也参与轮换，避免来回走两站时整天都遇不到新买的那一件家具。
        int turn=(int)(start.Ticks/TimeSpan.TicksPerDay)+slot+slot/2+start.Hour+id;
        string kind,place;
        Act act;
        int item=-1;
        switch(stop.Area)
        {
            case Area.Room:
                kind="room";
                int position=Array.IndexOf(estate.Layout(),id);
                place=RoomCatalog.Position(position)+" · "+RoomCatalog.Names[id];
                Span<int> installed=stackalloc int[6];
                int n=0;
                for(int i=0;i<6;i++)if(estate.Furniture[6*id+i]>0)installed[n++]=i;
                if(signature)
                {
                    // 图鉴与整点优先展示本室招牌活动，缺少陈设时改用随身物品。
                    int main=SignatureItems[id];
                    if(estate.Furniture[6*id+main]>0)item=main;
                }
                else if(n>0 && turn%(n+2)<n)item=installed[turn%(n+2)];
                act=item>=0?Fittings[id][item]:Rooms[id][signature?0:turn%2];
                break;
            case Area.Deck:
                kind="deck";place=SpirePlan.Name(id);
                act=Decks[SpirePlan.Kind(id)][signature?0:turn%estate.Decks[id]];
                break;
            case Area.Landmark:
                kind="landmark";place=id==0?"河心岛工坊":PlannerHost.Sites[id];
                act=Landmarks[id][signature?0:(id==0?slot:turn)%(levels[id]+1)];
                break;
            case Area.Lot:
                kind="lot";place="街区 · "+MetroMap.Names[id];
                act=Street[id-2];
                break;
            default:
                kind="camp";place="河谷营地";
                act=Camp[turn%Camp.Length];
                break;
        }
        return new(kind,id,place,act.Title,act.Line,act.Pose,start,start.AddMinutes(Minutes)){FurnitureSlot=item};
    }

    private static readonly Act[] Camp=[
        new("work","铺开第一张工坊图纸","这块岩盘，正好能托住一整排传动轴。"),
        new("walk","踏勘河岸地基","再往岸边挪两步。给河道留出转弯的余地。"),
        new("read","核对开工清单","黄铜、弹簧、轴承……你的那枚齿轮也算在内。"),
        new("idle","听河谷的风向","风是从那边来的。炉烟就让它往下游去。"),
        new("tea","温一杯随行茶","开工之前，先让我安静喝完这一口。")
    ];

    // 地块编号自 2 起，拆除和铁轨不是独立巡访地点。
    private static readonly Act[] Street=[
        new("walk","巡视居住舱的门锁","锁舌缩回去的时候，别吵醒里面的人。"),
        new("read","在交易台核对铜料","报上来的毛重，可得记得扣掉木箱。"),
        new("work","测绘车床进给量","再把进刀量减半。我要看最后一圈的切面。"),
        new("idle","听动力炉运转","这声音倒让我想起第一台会走路的人偶。"),
        new("work","测算水轮泵流量","河水涨了。把今天的刻度标在这里。"),
        new("read","检查电车时刻表","两班车之间空得太久。该添一班短途车了。"),
        new("tea","在机械花园小坐","那朵黄铜花每转一圈，茶就凉一点。"),
        new("work","调整街区供压曲线","换班前把这段压差补上，阀门就不会震。"),
        new("idle","观察配重塔回落","落到标线就停。嗯，比上次稳。")
    ];

    // 每座地标的前两项从落成起就可用，后两项依次随二级、三级开放。
    private static readonly Act[][] Landmarks=[
        [new("work","校准主传动轴","第三组轮齿咬得太紧了。把图纸给我。"),
         new("walk","巡听齿轮啮合声","嘘。听得见吗？有一颗齿在抢拍。"),
         new("read","复核切齿机公差","小数点后第三位，也要抄进检验簿。"),
         new("idle","听双联飞轮合拍","两只飞轮，听起来只有一声。总算调好了。")],
        [new("work","给钟楼校时","别急着报时。我还要对一次怀表。"),
         new("idle","听整点余响","铜钟的尾音，比图纸上算的长一些。"),
         new("read","验算擒纵轮齿数","少一颗齿，整座城都会迟到。"),
         new("work","校对星芒表盘","指针该落在星芒正中。还差一点。")],
        [new("walk","巡视玻璃穹顶","看，水珠都积在同一块玻璃上。"),
         new("read","记录花期","这朵花倒有自己的时刻表。"),
         new("work","调整暖水管阀门","花瓣受不了这种温差。把回水阀再开一点。"),
         new("idle","观察自动灌溉","这回终于学会绕开花蕊了。")],
        [new("walk","检查桥轨间隙","桥面留的这道缝，正好容得下热胀。"),
         new("read","核对货运班次","车厢里还有位置。把你的那箱零件也带上。"),
         new("work","修订机车配重图","弯道上的那一声响，我可没漏听。"),
         new("idle","等夜行专列靠站","最后一班车亮灯了。要一起绕城一周吗？")],
        [new("read","修订星图","把这颗星标在这里。以后就能拿它校时。"),
         new("idle","辨认星轨方位","先找那颗最亮的。其余的，我指给你看。"),
         new("work","标定黄铜镜筒","镜架偏了半格。难怪昨晚的读数不对。"),
         new("work","校正天球仪转轴","让这颗小小的星也按自己的速度转起来吧。")],
        [new("work","核算系泊索张力","风要转了。把背风侧的绞盘再收一圈。"),
         new("walk","沿泊位巡查","这些绳结，得等我看过才准松开。"),
         new("read","审阅飞艇试航日志","这条航线可以再往云层上面抬一点。"),
         new("work","编排远航舰队","领航艇留在最前面。你的位置？自然在我身边。")]
    ];

    private static readonly Act[][] Rooms=[
        [new("rest","闭目小憩","发条还在走。让我安静一会儿。"),
         new("read","翻看床边读物","这一章读完就休息。你也是。")],
        [new("work","绘制人偶关节","手指要能捏住一根细针，还得能放开。"),
         new("read","校对装配图","这里少了一条剖面线。难怪装不上。")],
        [new("work","推演驱动实验","先把空载的误差扣掉。现在再看这条曲线。"),
         new("read","复核实验记录","连失败的那一页也留下。下次用得着。")],
        [new("music","试打八音盒的节拍","人偶走路的声音，也可以编进圆舞曲里。"),
         new("read","读一页乐谱","这处休止，正好够齿轮转过一格。")],
        [new("tea","主持小茶会","杯子给你留着。要不要再添一点糖？"),
         new("tea","试泡新茶","这一壶少浸十秒。现在尝尝。")],
        [new("read","研读机关术手稿","这一页的齿轮竟然画反了。有意思。"),
         new("read","重读人偶制作笔记","折角的这一页，是我第一次让它握住笔。")]
    ];

    private static readonly int[] SignatureItems=[0,0,2,0,0,4];
    // 次序与 RoomCatalog.Items 一一对应。没有安装的陈设不会出现在行程里。
    private static readonly Act[][] Fittings=[
        [new("rest","在四柱床边歇息","帷幔合上一半就够了。留一线灯给你。"),
         new("idle","挑选衣橱里的缎带","蓝色还是酒红？你倒是替我选一条。"),
         new("rest","在妆台前整理发饰","别动。镜子里能看见你。"),
         new("work","修订人台上的裙样","裙摆太长会卷进轮轴。再收短一点。"),
         new("rest","在贵妃榻旁歇脚","今日特许，你也可以偷一小会儿闲。"),
         new("read","在床柜旁夜读","这盏灯够亮，别再添灯油了。")],
        [new("work","在绘图桌前描齿形","看这两条弧线。相切的地方不能留一丝缝。"),
         new("idle","清点量具挂架","谁把千分尺挂到了圆规的位置？"),
         new("read","从卷轴柜翻查旧图","原来第一稿用的是双爪。怪不得会打滑。"),
         new("work","检查装配臂的行程","再往左半格，就能自己扣好腕关节了。"),
         new("read","核对铜版印样","这道墨痕留着，下一张才知道往哪边调。"),
         new("work","在沙盘上规划新轨道","给弯道多留一点地方。货车可不会侧身。")],
        [new("work","记录环炉温升","把这一小段温升圈出来，待会儿再做一次。"),
         new("idle","观察蒸馏台的滴速","第三十滴。嗯，这根冷凝管终于够长了。"),
         new("work","研究镜下的合金纹理","这道裂纹只有在镜下才看得清。"),
         new("work","测算蓄能塔放电曲线","人偶起步的那一瞬间，得再留一点余量。"),
         new("read","对照蒸汽仪表读数","两只表的指针相差一格。总有一只在说谎。"),
         new("work","给晶簇样品编号","别把这两块放在一起。它们会互相干扰。")],
        [new("music","在钢琴旁试拍","第三小节慢一点，让旋律追上来。"),
         new("music","为管风琴校拍","低音管要早半拍进气。听，这下齐了。"),
         new("read","从琴谱柜选一支舞曲","这首有点难。不过你可以从第一行开始。"),
         new("music","听竖琴弦的余振","这根弦还在响，先别急着碰下一根。"),
         new("rest","在沙发旁听曲","嘘，轮到我最喜欢的那一段了。"),
         new("music","跟着留声机打拍子","唱针走到这里总会轻颤一下。就留着吧。")],
        [new("tea","在瓷花茶席开茶会","我算过了，这壶正好够两杯。坐近一点。"),
         new("tea","挑选骨瓷茶杯","这只杯沿薄，留给你。小心烫。"),
         new("tea","试银壶新沏的茶","银壶刚停响，现在的温度正好。"),
         new("tea","在山茶花旁品茶","今天开了两朵。花的事，倒不必催。"),
         new("tea","在会客榻旁续茶","别急着走。第二杯才有回甘。"),
         new("tea","给茶会配点心","草莓蛋糕留一块。别装作没听见。")],
        [new("work","推算行星仪的轮比","只差一组减速齿轮，就能让星星慢下来。"),
         new("read","从书墙抽读旧藏","这本书的批注，比正文还要有趣。"),
         new("read","对读展柜里的原稿","看边上那行小字。作者后来也发现了。"),
         new("idle","调整观星镜的视野","别扶镜筒。扶这里，星点才不会晃。"),
         new("read","在读椅旁翻阅机械志","别出声。这一页讲的是人偶怎样学会写字。"),
         new("work","在抄书台誊写公式","最后这个符号单独抄一行。它决定了转向。")]
    ];

    // 同类工位共享工序，精修完成才开启最后一项。站台编码仍然指向各自的实体。
    private static readonly Act[][] Decks=[
        [new("work","调校动力炉压力","升降井启动前，先看这一笔压降。"),
         new("read","检查供能日志","夜班消耗的蒸汽，比预计少了两格。"),
         new("idle","听调压阀回弹","这一声很干净。下次检修可以晚一天。")],
        [new("walk","巡视转运站货道","箱子要沿白线摆。给下一辆车留条路。"),
         new("read","核对上下行货单","上行十二箱，下行十一箱。还有一箱在哪儿？"),
         new("work","优化吊具换向路线","把空吊钩的回程缩短一半，如何？")],
        [new("work","校正精密铸模","趁金属还没冷透，把这道边修平。"),
         new("read","比对铸件尺寸","把图上的尺寸念给我听。从孔距开始。"),
         new("idle","验收精磨齿面","很好。指尖摸上去，已经找不到毛刺了。")],
        [new("walk","查看公寓值班通道","轮班的人要休息。把脚步放轻些。"),
         new("read","核对工匠轮班表","这个名字连续出现了两次。让他回去休息。"),
         new("work","复核隔声装置","把管道振动消在墙外，才算修好了。")],
        [new("walk","为茶会挑选花枝","这一枝还没全开，明天摆在茶桌上正好。"),
         new("read","记录高空花期","高处的花比河岸晚开了两天。"),
         new("tea","在浮庭试饮花茶","风有些大。替我按住这张配方。")],
        [new("work","研究人偶关节传动","换一组齿轮试试。我要它连羽毛也能捡起来。"),
         new("read","审阅研究院实验报告","把第三次测量单列出来。这里藏着新线索。"),
         new("work","校准微型驱动仪","再小一号。我要把它装进指尖。")],
        [new("work","校准车站报时器","从这个站台发出的第一声，必须分秒不差。"),
         new("idle","听报时信号回响","前后两声几乎重合。还可以更准。"),
         new("read","核验各站时差","这一列全是零。值得把它装进镜框。")],
        [new("work","测算飞艇航向","把这颗星当作基准。北边的风要变了。"),
         new("read","查阅高空星历","按这张表，今晚可以少绕一段路。"),
         new("idle","观测天顶星位","看那一点亮光。领航员也在看同一颗星。")]
    ];
}
