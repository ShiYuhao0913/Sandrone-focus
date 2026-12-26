namespace Atelier;

internal enum AlertState { Waiting, Starting, Playing, Finished, Retrying, Failed, Cancelled, Expired }

/// <summary>一条提醒只有轮到它播放时才显示弹窗。状态更新都由界面线程驱动。</summary>
internal sealed class VoiceAlerts(Func<int,bool> play, Func<AlertState> output, Action stop)
{
    private sealed record Alert(int Clip, double Created, Func<bool> Relevant, Action Show, Action<AlertState> Report);
    private readonly Queue<Alert> pending=new();
    private Alert? active;
    private AlertState current;
    private int attempts;
    private double retryAt;
    public bool Busy=>active!=null || pending.Count>0;

    public void Enqueue(int clip,double now,Func<bool> relevant,Action show,Action<AlertState> report)
    {
        pending.Enqueue(new(clip,now,relevant,show,report));
        if(active!=null)report(AlertState.Waiting);
        Tick(now);
    }

    public void Tick(double now)
    {
        if(active is {} alert)
        {
            if(current==AlertState.Retrying)
            {
                if(!alert.Relevant()) Finish(AlertState.Expired);
                else if(now>=retryAt) Start(now);
            }
            else
            {
                var result=output();
                if(result==AlertState.Finished) Finish(result);
                else if(result==AlertState.Failed || now-alert.Created>18) Failed(now);
                else if(result==AlertState.Playing && current!=result) Report(result);
            }
        }
        while(active==null && pending.TryDequeue(out var next))
        {
            // 还未展示的旧场景可以作废，已开始的台词不因切窗而截断。
            if(!next.Relevant() || now-next.Created>8)
            {
                next.Report(AlertState.Expired);
                continue;
            }
            active=next;
            attempts=0;
            next.Show();
            Start(now);
        }
    }

    private void Start(double now)
    {
        attempts++;
        Report(AlertState.Starting);
        if(!play(active!.Clip))Failed(now);
    }
    private void Failed(double now)
    {
        stop();
        if(!active!.Relevant()){Finish(AlertState.Expired);return;}
        // 同一输出最多重试两次。限制重试时间，防止驱动恢复后播放积压的提醒。
        if(attempts>=3 || now-active.Created>=8){Finish(AlertState.Failed);return;}
        retryAt=now+attempts;
        Report(AlertState.Retrying);
    }
    private void Report(AlertState state)
    {
        current=state;
        active!.Report(state);
    }
    private void Finish(AlertState state)
    {
        var prior=active;
        active=null;
        prior?.Report(state);
    }
    public void Cancel()
    {
        if(active!=null)
        {
            bool ended=current!=AlertState.Retrying && output()==AlertState.Finished;
            stop();
            Finish(ended?AlertState.Finished:AlertState.Cancelled);
        }
        while(pending.TryDequeue(out var item))item.Report(AlertState.Cancelled);
    }
}
