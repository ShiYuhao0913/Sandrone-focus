namespace Atelier;

/// <summary>Only a short-lived category crosses from the accessibility worker to the UI.
/// At most one call may be outstanding, even if an external accessibility provider stalls.</summary>
internal sealed class ChatReader
{
    private readonly Func<nint,string,string,CancellationToken,ChatHint> inspect;
    private Task<ChatHint>? pending;
    private CancellationTokenSource? token;
    private nint window;
    private string caption = "";
    private ChatHint last;
    private double requestedAt=double.NegativeInfinity;
    private double expires;
    public ChatReader(Func<nint,string,string,CancellationToken,ChatHint>? inspector=null) =>
        inspect=inspector??MessagePane.Inspect;

    public void Clear()
    {
        token?.Cancel();
        token?.Dispose();
        token=null;
        window=0;
        caption="";
        last=ChatHint.Unknown;
        requestedAt=double.NegativeInfinity;
        expires=0;
    }

    public ActivitySample? Annotate(ActivitySample? sample,nint hwnd,double now,Rules? rules,string goal,bool marked)
    {
        if(sample==null || hwnd==0 || rules is not {WatchChats:true,ReadChatText:true} || marked ||
           sample.IdleSeconds>=rules.IdleSeconds || !ChatRules.IsConversation(sample.Process,sample.Title))
        {
            Clear();
            return sample;
        }
        if(window!=hwnd||caption!=sample.Title)
        {
            Clear();
            window=hwnd;caption=sample.Title;
        }
        if (pending is {IsCompleted:true})
        {
            if(token!=null && now-requestedAt<3.5)
            {
                last=pending.IsCompletedSuccessfully?pending.Result:ChatHint.Unknown;
                expires=requestedAt+3.5;
            }
            token?.Dispose();
            token=null;
            pending=null;
        }
        if(now>=expires) last=ChatHint.Unknown;
        if(pending==null && now-requestedAt>=1.9)
        {
            token=new CancellationTokenSource();
            var ct=token.Token;
            var workTerms=rules.WorkTerms??"";
            requestedAt=now;
            pending=Task.Run(()=>
            {
                try
                {
                    if(ct.IsCancellationRequested)return ChatHint.Unknown;
                    using var deadline=CancellationTokenSource.CreateLinkedTokenSource(ct);
                    deadline.CancelAfter(1400);
                    var result=inspect(hwnd,goal,workTerms,deadline.Token);
                    return deadline.IsCancellationRequested ? ChatHint.Unknown : result;
                }
                catch(Exception){return ChatHint.Unknown;}
            });
        }
        return sample with {Chat=last};
    }
}
