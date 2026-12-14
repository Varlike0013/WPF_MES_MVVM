namespace WPF_MES.Shared;

/// <summary>
/// 泛型 JSON 配置管理器：构造时加载，Save() 写回 EXE/config 目录。
/// </summary>
public class JsonConfig<T> where T : class, new()
{
    private readonly string _fileName;

    public JsonConfig(string fileName)
    {
        _fileName = fileName;
        FilePath = AppPaths.ConfigFile(fileName);
        Data = new T();
        Load();
    }

    public T Data { get; private set; }
    public string FilePath { get; }

    public void Load()
    {
        var loaded = JsonHelper.Load<T>(FilePath);
        if (loaded is null)
        {
            Data = new T();
            Logger.Warn($"[CONFIG] Load returned null, use default: {_fileName}");
            return;
        }

        Data = loaded;
        Logger.Info($"[CONFIG] Loaded: {_fileName}");
    }

    public void Save()
    {
        JsonHelper.Save(FilePath, Data);
        Logger.Info($"[CONFIG] Saved: {_fileName}");
    }
}
