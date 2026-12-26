namespace Atelier;

internal static class ResidentFile
{
    private static string Pointer=>Path.Combine(Path.GetDirectoryName(PlannerHost.LocalFile)!,"workshop-model.txt");

    // 只认用户明确选择的本地 PMX，或项目目录附近指定名称的模型。配置文件只记路径。
    internal static bool Local(string path)=>Path.IsPathFullyQualified(path) && !path.StartsWith(@"\\")
        && Path.GetExtension(path).Equals(".pmx",StringComparison.OrdinalIgnoreCase) && File.Exists(path);
    internal static string? Find(bool useSettings)
    {
        try
        {
            if(useSettings && File.Exists(Pointer) && new FileInfo(Pointer).Length<8192)
            {
                var selected=File.ReadAllText(Pointer).Trim();
                if(Local(selected))return selected;
            }
            var dir=new DirectoryInfo(AppContext.BaseDirectory);
            for(int level=0;dir!=null && level<4;level++,dir=dir.Parent)
            {
                var asset=Path.Combine(dir.FullName,"Models","Sandrone","桑多涅.pmx");
                if(Local(asset))return asset;
                if(!dir.Name.Equals("桑多涅",StringComparison.Ordinal))continue;
                foreach(var folder in dir.EnumerateDirectories("【桑多涅】_by_原神_*"))
                {
                    var file=Path.Combine(folder.FullName,"桑多涅.pmx");
                    if(Local(file))return file;
                }
            }
        }
        catch(Exception error) when(error is IOException or UnauthorizedAccessException or ArgumentException) {}
        return null;
    }
    internal static bool Remember(string file)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Pointer)!);
            File.WriteAllText(Pointer,file);return true;
        }
        catch(Exception error) when(error is IOException or UnauthorizedAccessException){return false;}
    }
}
