using System.Diagnostics;
using System.Text;

namespace Atelier;

internal static class FaultLog
{
    internal static string FileName=>Path.Combine(Path.GetDirectoryName(PlannerHost.LocalFile)!,"diagnostics.log");
    private static readonly object gate=new();
    private static WeakReference<Exception>? last;
    internal const int MaxBytes=64*1024;

    // 不写异常消息、完整堆栈文本、文件路径或程序正在处理的内容。
    internal static string Describe(string source,Exception error)
    {
        var cause=error.GetBaseException();
        var version=typeof(Program).Assembly.GetName().Version;
        var line=new StringBuilder($"{DateTimeOffset.Now:O}  {version}  {source}  {cause.GetType().FullName}  0x{cause.HResult:X8}");
        var trace=new StackTrace(cause,false);
        for(int i=0;i<Math.Min(16,trace.FrameCount);i++)
        {
            var method=trace.GetFrame(i)?.GetMethod();
            if(method?.DeclaringType is {} type)line.Append("  ").Append(type.Name).Append('.').Append(method.Name);
        }
        return line.ToString()+Environment.NewLine;
    }

    internal static bool Record(string source,Exception error)
    {
        try
        {
            lock(gate)
            {
                var cause=error.GetBaseException();
                if(last!=null && last.TryGetTarget(out var prior) && ReferenceEquals(prior,cause))return true;
                Write(FileName,Describe(source,error));
                last=new(cause);
                return true;
            }
        }
        catch(Exception){return false;} // 记录失败不得覆盖原异常。
    }

    internal static void Write(string file,string line)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        if(File.Exists(file) && new FileInfo(file).Length+Encoding.UTF8.GetByteCount(line)>MaxBytes)
            File.Move(file,file+".previous",true);
        File.AppendAllText(file,line);
    }
}
