using Atelier;

// Only synthetic providers. No actual browser, desktop data or user input.
int passed=0;
void Check(bool ok)
{
    if(!ok) throw new InvalidOperationException("BrowserReader test "+(passed+1));
    passed++;
}

foreach(var (input,host) in new (string,string)[]
{
    ("https://WWW.BILIBILI.COM/video/abc?token=x#title","www.bilibili.com"),
    ("m.bilibili.com?abc","m.bilibili.com"),
    ("HTTP://docs.unity3d.com.:8443/page","docs.unity3d.com"),
    ("developer.mozilla.org#section","developer.mozilla.org"),
    ("example.org/path with spaces","example.org"),
    ("https://例子.测试/课程","xn--fsqu00a.xn--0zwm56d"),
    ("http://localhost:5500","localhost"),
    ("http://127.0.0.1:5500/index","127.0.0.1"),
    ("http://127.1:5500/index",""),
    ("127.0.0.01",""),
    ("123",""),
    ("https://[::1]:1234","::1"),
    ("bilibili.com.bad.example/path","bilibili.com.bad.example"),
    ("https://www.example.org/?redirect=bilibili.com","www.example.org"),
    ("http://www.example.org/bilibili.com","www.example.org"),
    ("https://user:secret@www.example.org",""),
    ("https://bilibili.com@www.example.org",""),
    ("file:///C:/folder/page.html",""),
    ("chrome://newtab/",""),
    ("edge://settings",""),
    ("about:blank",""),
    ("javascript:window.open('bilibili.com')",""),
    ("The Internet",""),
    ("unity manual",""),
    ("unity",""),
    ("https://abc .com",""),
    ("not_a_domain.com",""),
    ("..com",""),
    ("bilibili.com\\evil.example",""),
    ("","")
}) Check(BrowserReader.HostOnly(input)==host);

Check(BrowserReader.Client(" Chrome.EXE ")=="chrome");
Check(BrowserReader.Client("msedgewebview2")=="");
Check(BrowserReader.Client("Codex")=="");
Check(BrowserReader.Client("chrome-helper.exe")=="");
Check(BrowserReader.IsAddress("msedge","addressEditBox",""));
Check(BrowserReader.IsAddress("chrome","","OmniboxViewViews"));
Check(BrowserReader.IsAddress("firefox","urlbar-input",""));
Check(!BrowserReader.IsAddress("chrome","urlbar-input",""));
Check(!BrowserReader.IsAddress("chrome","search","TextBox"));
Check(!BrowserReader.IsAddress("unknown","addressEditBox","OmniboxViewViews"));

int calls=0;
using var begun=new ManualResetEventSlim();
using var cancelled=new ManualResetEventSlim();
using var release=new ManualResetEventSlim();
var reader=new BrowserReader((hwnd,name,ct)=>
{
    if(Interlocked.Increment(ref calls)==1)
    {
        begun.Set();
        if(ct.WaitHandle.WaitOne(2000)) cancelled.Set();
        release.Wait(2000);
        return "old.example";
    }
    return hwnd==2 ? "second.example" : "first.example";
});
Check(reader.Read(0,"chrome","",0)=="");
Check(reader.Read(1,"unknown","",0)=="");
Check(reader.Read(1,"msedgewebview2","title",0)=="");
Check(calls==0);
Check(reader.Read(1,"chrome","A",0)=="");
Check(begun.Wait(2000));
Check(reader.Read(1,"chrome","B",.25)=="");
Check(cancelled.Wait(2000));
Check(reader.Read(2,"chrome","C",.5)=="" && calls==1);
release.Set();
Check(SpinWait.SpinUntil(()=>reader.Read(2,"chrome","C",.75)=="second.example",2000));
Check(calls==2);
Check(reader.Read(2,"chrome","D",.80)=="");
Check(SpinWait.SpinUntil(()=>reader.Read(2,"chrome","D",.90)=="second.example",2000));
Check(reader.Read(1,"chrome","D",.95)=="");
Check(SpinWait.SpinUntil(()=>reader.Read(1,"chrome","D",1.0)=="first.example",2000));
Check(reader.Read(1,"msedge","D",1.1)=="");
Check(SpinWait.SpinUntil(()=>reader.Read(1,"msedge","D",1.2)=="first.example",2000));
Check(reader.Read(1,"msedge","D",3.0)=="");
reader.Clear();
Check(reader.Read(1,"msedge","D",3.1)=="");
reader.Clear();
Console.WriteLine($"PASS {passed} browser host, selector and stale-window checks");
