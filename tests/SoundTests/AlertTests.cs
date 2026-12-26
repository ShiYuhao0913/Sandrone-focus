using Atelier;

internal static class AlertTests
{
    // 使用同一段静音 PCM 串行播放两次，验证真实设备上首句不会被第二句打断。
    public static void RunEndpoint(VoicePlayer player,byte[] silence,string device,Action<bool,string> check)
    {
        var clock=System.Diagnostics.Stopwatch.StartNew();
        var completed=new List<int>();
        var shown=new List<int>();
        var queue=new VoiceAlerts(_=>player.Play(silence,device,30),
            ()=>player.IsPlaying?(player.Started?AlertState.Playing:AlertState.Starting):
                player.Started&&!player.Failed?AlertState.Finished:AlertState.Failed,player.Stop);
        foreach(int id in new[]{22,33})
            queue.Enqueue(id,clock.Elapsed.TotalSeconds,()=>true,()=>shown.Add(id),
                state=>{if(state==AlertState.Finished)completed.Add(id);});
        while(queue.Busy && clock.Elapsed.TotalSeconds<10)
        {
            queue.Tick(clock.Elapsed.TotalSeconds);
            Application.DoEvents();
            Thread.Sleep(10);
        }
        check(!queue.Busy && completed.SequenceEqual([22,33]) && shown.SequenceEqual(completed) &&
            clock.ElapsedMilliseconds>=800,"真实设备按顺序完整播放两条静音测试提醒");
    }

    public static void Run(Action<bool,string> check)
    {
        var sound=AlertState.Starting;
        var plays=new List<int>();
        var cards=new List<int>();
        var reports=new Dictionary<int,AlertState>();
        var expired=new HashSet<int>();
        bool device=true;
        int stops=0;
        var queue=new VoiceAlerts(clip=>
        {
            plays.Add(clip);
            sound=AlertState.Starting;
            return device;
        },()=>sound,()=>stops++);
        void Offer(int clip,double now)=>queue.Enqueue(clip,now,()=>!expired.Contains(clip),
            ()=>cards.Add(clip),state=>reports[clip]=state);

        Offer(21,0);
        check(reports[21]==AlertState.Starting && plays.SequenceEqual([21]) && cards.SequenceEqual(plays),"出现提醒时发起播放，不提前宣称播放成功");
        sound=AlertState.Playing;
        Offer(22,2);
        check(reports[21]==AlertState.Playing && reports[22]==AlertState.Waiting && plays.Count==1 && cards.Count==1,"连续提醒串行，不打断上一条");
        expired.Add(21);
        queue.Tick(2.5);
        check(stops==0 && queue.Busy && plays.Count==1,"播放过程中切到工作页仍完整播放");
        sound=AlertState.Finished;
        queue.Tick(4.5);
        check(reports[21]==AlertState.Finished && reports[22]==AlertState.Starting && cards.SequenceEqual([21,22]) && cards.SequenceEqual(plays),"上一条实际播完再显示下一张卡片");
        Offer(23,5);
        expired.Add(23);
        Offer(33,7);
        sound=AlertState.Finished;
        queue.Tick(8);
        check(reports[23]==AlertState.Expired && !cards.Contains(23) && plays[^1]==33 && cards.SequenceEqual(plays),"未展示的过期提醒作废，鼓励保留");
        sound=AlertState.Finished;
        queue.Tick(11);
        check(!queue.Busy && reports[33]==AlertState.Finished,"回归鼓励正常结束");

        plays.Clear();
        cards.Clear();
        device=false;
        Offer(43,12);
        queue.Tick(12.75);
        check(reports[43]==AlertState.Retrying && plays.Count==1 && cards.Count==1,"设备不可用会重试且不重复弹卡");
        device=true;
        queue.Tick(13);
        check(plays.SequenceEqual([43,43]) && reports[43]==AlertState.Starting,"设备恢复后重试原句");
        sound=AlertState.Failed;
        queue.Tick(14);
        queue.Tick(15);
        check(reports[43]==AlertState.Retrying && plays.Count==2,"驱动异步报错后退避");
        queue.Tick(16);
        sound=AlertState.Failed;
        queue.Tick(17);
        check(reports[43]==AlertState.Failed && plays.Count==3 && cards.Count==1 && !queue.Busy,"两次重试后明确失败，可再手动请求");
        Offer(43,18);
        sound=AlertState.Finished;
        queue.Tick(20);
        check(reports[43]==AlertState.Finished && plays.Count==4,"手动重试可恢复");
        device=false;
        Offer(44,21);
        expired.Add(44);
        queue.Tick(22);
        check(reports[44]==AlertState.Expired && plays.Count==5 && !queue.Busy,"故障时离开场景不会积压重试");
        device=true;
        Offer(45,23);
        Offer(46,24);
        queue.Cancel();
        queue.Tick(26);
        check(!queue.Busy && reports[45]==AlertState.Cancelled && reports[46]==AlertState.Cancelled && plays[^1]==45,"明确停止或锁屏会清空队列");
        Offer(47,27);
        Offer(11,28);
        queue.Tick(47);
        check(!queue.Busy && reports[47]==AlertState.Failed && reports[11]==AlertState.Expired,"驱动卡死有时限，不补播过时提示");
        Offer(10,48);
        sound=AlertState.Finished;
        queue.Cancel();
        check(reports[10]==AlertState.Finished,"真实播完后立即关闭不会误报中断");
    }
}
