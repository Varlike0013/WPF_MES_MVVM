using System.IO;

namespace WPF_MES.Shared;

/// <summary>
/// 统一的应用运行时路径。所有可写文件默认放在 EXE 目录下。
/// </summary>
public static class AppPaths
{
    public static string BaseDir => AppContext.BaseDirectory;
    public static string ConfigDir => Path.Combine(BaseDir, "config");
    public static string LogDir => Path.Combine(BaseDir, "logs");
    public static string CacheDir => Path.Combine(BaseDir, "cache");

    public static string ConfigFile(string fileName)
    {
        Directory.CreateDirectory(ConfigDir);
        return Path.Combine(ConfigDir, fileName);
    }

    public static string LogFile(string fileName)
    {
        Directory.CreateDirectory(LogDir);
        return Path.Combine(LogDir, fileName);
    }

    public static string CacheFile(string fileName)
    {
        Directory.CreateDirectory(CacheDir);
        return Path.Combine(CacheDir, fileName);
    }
}
