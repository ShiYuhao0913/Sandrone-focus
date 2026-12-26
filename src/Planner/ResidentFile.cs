namespace Atelier;

internal static class ResidentFile
{
    private static string Pointer=>Path.Combine(Path.GetDirectoryName(PlannerHost.LocalFile)!,"workshop-model.txt");
    private static string? project;

    // 桌面程序安装到当前用户目录后，仍能找到源码旁的本地角色模型。只接受本机项目目录。
    internal static void UseProjectRoot(string path)
    {
        try
        {
            if(Path.IsPathFullyQualified(path) && Path.GetPathRoot(path) is {Length:3} drive &&
               drive[1]==':' && new DriveInfo(drive).DriveType==DriveType.Fixed &&
               File.Exists(Path.Combine(path,"src","Atelier.csproj")))
                project=path;
        }
        catch(Exception error) when(error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            // 工程盘离线时仍允许进入自习室。
        }
    }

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
            return FindNear(AppContext.BaseDirectory) ?? (project==null?null:FindNear(project));
        }
        catch(Exception error) when(error is IOException or UnauthorizedAccessException or ArgumentException) {}
        return null;
    }
    private static string? FindNear(string start)
    {
        var dir=new DirectoryInfo(start);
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
