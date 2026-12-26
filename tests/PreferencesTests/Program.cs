using Atelier;
if(args is ["--probe"])
{
    if(OperatingSystem.IsWindows())Console.WriteLine("Test process integrity RID: "+TestToken.Integrity());
    string localData=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    string localLow=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"AppData","LocalLow");
    foreach(var (label,baseDir) in new[]{("Local",localData),("LocalLow",localLow),("Temp",Path.GetTempPath()),("Tests",AppContext.BaseDirectory)})
    {
        if(!Directory.Exists(baseDir)) {Console.WriteLine(label+" not available");continue;}
        var probe=Path.Combine(baseDir,"AtelierPreferenceProbe-"+Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(probe);
            try
            {
                string file=Path.Combine(probe,"preferences.json");
                var temp=Preferences.LoadFrom(file,"");
                temp.Volume=13;
                bool saved=temp.Save();
                Console.WriteLine($"{label} created, save={saved} read={saved&&Preferences.LoadFrom(file,"").Volume==13} error={temp.SaveError}");
                if(saved) File.Delete(file);
            }
            finally { Directory.Delete(probe); }
        }
        catch(Exception ex) { Console.WriteLine($"{label} folder: {ex.GetType().Name} {ex.HResult:X8}"); }
        try
        {
            using var stream=new FileStream(probe+".tmp",FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None,4096,FileOptions.DeleteOnClose);
            stream.WriteByte(42);
            stream.Flush(true);
            stream.Position=0;
            Console.WriteLine($"{label} file: {stream.ReadByte()==42}");
        }
        catch(Exception ex) { Console.WriteLine($"{label} file: {ex.GetType().Name} {ex.HResult:X8}"); }
    }
    string unique="AtelierPairProbe-"+Guid.NewGuid().ToString("N");
    string[] pair={Path.Combine(localData,unique,"preferences.json"),Path.Combine(localLow,unique,"preferences.json")};
    try
    {
        var pairPrefs=Preferences.LoadFrom(pair[0],pair[1]);
        pairPrefs.Volume=37;
        bool saved=pairPrefs.Save();
        var reloaded=Preferences.LoadFrom(pair[0],pair[1]);
        if(!saved || reloaded.Volume!=37 || reloaded.UsingFallback!=pairPrefs.UsingFallback)
            throw new InvalidOperationException("Pair probe did not round-trip. "+pairPrefs.SaveError);
        Console.WriteLine($"PASS actual preference path pair, fallback={pairPrefs.UsingFallback}, diagnostic={pairPrefs.SaveError}");
    }
    finally
    {
        foreach(string path in pair)
        {
            if(File.Exists(path))File.Delete(path);
            var dir=Path.GetDirectoryName(path)!;
            if(Directory.Exists(dir))Directory.Delete(dir);
        }
    }
    return;
}

// Only test-owned fixtures in the test output folder. Never use Preferences.Load().
var root=Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory,"prefs-fixture-"+Guid.NewGuid().ToString("N")));
int count=0;
void Check(bool ok,string label)
{
    if(!ok)throw new InvalidOperationException(label);
    count++;
}
var local=Path.Combine(root.FullName,"Local");
var backup=Path.Combine(root.FullName,"LocalLow");
var main=Path.Combine(local,"preferences.json");
var alt=Path.Combine(backup,"preferences.json");
var conflict=Path.Combine(root.FullName,"conflict");
var blocked=Path.Combine(conflict,"preferences.json");
try
{
    var first=Preferences.LoadFrom(main,alt);
    Check(first.Minutes==25 && first.SaveError=="","fresh install");
    Check(first.CloseAction==CloseBehavior.Exit,"首次运行关闭窗口默认直接退出");
    first.CloseAction=CloseBehavior.Ask;
    first.Minutes=17;
    first.Device="测试耳机";
    first.Rules.BlockedSites="blocked.example";
    Check(first.Save()&&!first.UsingFallback&&first.SaveError.Length==0,"primary save");
    var second=Preferences.LoadFrom(main,alt);
    Check(second.CloseAction==CloseBehavior.Ask,"重启后保留每次询问选项");
    Check(second.Minutes==17&&second.Device=="测试耳机"&&second.Rules.BlockedSites=="blocked.example","read back");
    var legacyTemp=main+".tmp";
    File.WriteAllText(legacyTemp,"OLD");
    using(var lockOld=new FileStream(legacyTemp,FileMode.Open,FileAccess.Read,FileShare.None))
    {
        second.Volume=43;
        Check(second.Save() && !second.UsingFallback,"ignore locked old temp file");
    }
    Check(File.ReadAllText(legacyTemp)=="OLD","leave foreign temp alone");
    Check(Preferences.LoadFrom(main,alt).Volume==43,"second save");
    File.WriteAllText(main,"{\"Minutes\":20,\"Rules\":{\"ChatSeconds\":7}}");
    var old=Preferences.LoadFrom(main,alt);
    Check(old.Minutes==20&&old.Rules.ChatSeconds==7&&!old.Rules.ReadChatText,"legacy settings");
    File.WriteAllText(conflict,"keep");
    var redirect=Preferences.LoadFrom(blocked,alt);
    redirect.Volume=70;
    Check(redirect.Save()&&redirect.UsingFallback&&redirect.SaveError.Length>0,"use private fallback");
    Check(!redirect.SaveError.Contains(root.FullName)&&!redirect.SaveError.Contains("conflict"),"redacted error");
    Check(Preferences.LoadFrom(blocked,alt) is {Volume:70,UsingFallback:true},"fallback readback");
    File.SetLastWriteTimeUtc(main,DateTime.UtcNow.AddMinutes(-2));
    var latest=Preferences.LoadFrom(main,alt);
    Check(latest.Volume==70&&latest.UsingFallback,"newest file wins");
    latest.Volume=20;
    Check(latest.Save()&&!latest.UsingFallback&&latest.SaveError=="","recover main");
    Check(Preferences.LoadFrom(main,alt).Volume==20,"read recovered main");
    File.WriteAllText(main,"{invalid");
    File.SetLastWriteTimeUtc(alt,DateTime.UtcNow.AddMinutes(-2));
    var corrupt=Preferences.LoadFrom(main,alt);
    Check(corrupt.Volume==75&&corrupt.SaveError.Length>0&&!corrupt.Rules.ReadChatText,"corrupt settings start safe");
    var bad=Preferences.LoadFrom(blocked,blocked);
    Check(!bad.Save() && bad.SaveError.Length>0&&!bad.UsingFallback,"surface write failure");
    Check(File.ReadAllText(conflict)=="keep","untouched conflict");
    Check(!File.ReadAllText(alt).Contains("SaveError")&&!File.ReadAllText(alt).Contains("UsingFallback")&&
        !File.ReadAllText(alt).Contains("StorageLabel"),"no diagnostics persisted");
    var empty=Preferences.LoadFrom("",alt);
    Check(empty.Save()&&empty.UsingFallback,"empty folder never writes to working directory");
    if(OperatingSystem.IsWindows())
    {
        var locked=Preferences.LoadFrom(main,alt);
        using(var hold=new FileStream(main,FileMode.Open,FileAccess.Read,FileShare.None))
        {
            locked.Volume=49;
            Check(locked.Save()&&locked.UsingFallback&&locked.SaveError.Contains("替换"),"locked destination");
        }
        Check(Directory.EnumerateFiles(local,"prefs-*.tmp").Count()==0,"clean up failed publish");
        Check(Preferences.LoadFrom(main,alt).Volume==49,"load after locked primary");
    }
    Console.WriteLine($"PASS {count} preference writes, fallback, read-back and privacy checks");
}
finally
{
    foreach(var path in new[] {main,main+".tmp",alt,conflict})File.Delete(path);
    if(Directory.Exists(local))Directory.Delete(local);
    if(Directory.Exists(backup))Directory.Delete(backup);
    root.Delete();
}

internal static class TestToken
{
    [System.Runtime.InteropServices.DllImport("advapi32.dll")]
    private static extern bool GetTokenInformation(nint token,int kind,nint buffer,int length,out int size);

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    public static string Integrity()
    {
        using var identity=System.Security.Principal.WindowsIdentity.GetCurrent();
        GetTokenInformation(identity.Token,25,0,0,out var length);
        if(length<=0)return "unavailable";
        var buffer=System.Runtime.InteropServices.Marshal.AllocHGlobal(length);
        try
        {
            if(!GetTokenInformation(identity.Token,25,buffer,length,out _))return "unavailable";
            var label=new System.Security.Principal.SecurityIdentifier(System.Runtime.InteropServices.Marshal.ReadIntPtr(buffer));
            return label.Value.Split('-')[^1];
        }
        finally {System.Runtime.InteropServices.Marshal.FreeHGlobal(buffer);}
    }
}
