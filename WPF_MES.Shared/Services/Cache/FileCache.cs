using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Encodings.Web;

namespace WPF_MES.Shared.Cache;

/// <summary>
/// 通用文件缓存：cache/{fileName}.json，内部按 key 保存列表、更新时间与数量。
/// </summary>
public static class FileCache
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static readonly Dictionary<string, object> FileLocks = new();
    private static readonly object LockGuard = new();

    private sealed class CacheEntry
    {
        public DateTime UpdateTime { get; set; }
        public int Count { get; set; }
        public JsonElement? Items { get; set; }
    }

    private sealed class CacheFile
    {
        public Dictionary<string, CacheEntry> Keys { get; set; } = new();
    }

    public static List<T>? Load<T>(string fileName, string key)
    {
        var path = GetFilePath(fileName);
        lock (GetFileLock(path))
        {
            var file = ReadFile(path);
            if (!file.Keys.TryGetValue(key, out var entry) || entry.Items is null) return null;

            try
            {
                return entry.Items.Value.Deserialize<List<T>>(Options);
            }
            catch (Exception ex)
            {
                Logger.Warn($"[CACHE] Deserialize failed: {fileName}/{key}, {ex.Message}");
                return null;
            }
        }
    }

    public static void Save<T>(string fileName, string key, List<T> items)
    {
        var path = GetFilePath(fileName);
        lock (GetFileLock(path))
        {
            var file = ReadFile(path);
            file.Keys[key] = new CacheEntry
            {
                UpdateTime = DateTime.Now,
                Count = items.Count,
                Items = JsonSerializer.SerializeToElement(items, Options)
            };
            WriteFile(path, file);
        }
    }

    public static bool Exists(string fileName, string key)
    {
        var path = GetFilePath(fileName);
        if (!File.Exists(path)) return false;
        lock (GetFileLock(path))
            return ReadFile(path).Keys.ContainsKey(key);
    }

    public static DateTime? GetUpdateTime(string fileName, string key)
    {
        var path = GetFilePath(fileName);
        if (!File.Exists(path)) return null;
        lock (GetFileLock(path))
            return ReadFile(path).Keys.TryGetValue(key, out var entry) ? entry.UpdateTime : null;
    }

    public static void Remove(string fileName, string key)
    {
        var path = GetFilePath(fileName);
        lock (GetFileLock(path))
        {
            var file = ReadFile(path);
            if (file.Keys.Remove(key)) WriteFile(path, file);
        }
    }

    public static void RemoveFile(string fileName)
    {
        var path = GetFilePath(fileName);
        lock (GetFileLock(path))
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    public static List<T> GetOrLoad<T>(
        string fileName,
        string key,
        Func<List<T>> loader,
        bool forceRefresh = false,
        TimeSpan? ttl = null)
    {
        if (!forceRefresh)
        {
            var cached = Load<T>(fileName, key);
            if (cached is not null && !IsExpired(fileName, key, ttl)) return cached;
        }

        var data = loader() ?? new List<T>();
        if (data.Count > 0) Save(fileName, key, data);
        return data;
    }

    private static bool IsExpired(string fileName, string key, TimeSpan? ttl)
    {
        if (ttl is null) return false;
        var update = GetUpdateTime(fileName, key);
        return update is null || DateTime.Now - update.Value > ttl.Value;
    }

    private static string GetFilePath(string fileName)
    {
        var safe = fileName.Replace('/', '_').Replace('\\', '_').Trim();
        if (safe.Length == 0) throw new ArgumentException("缓存文件名不能为空", nameof(fileName));
        if (!safe.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) safe += ".json";
        return Path.Combine(AppPaths.CacheDir, safe);
    }

    private static object GetFileLock(string path)
    {
        lock (LockGuard)
        {
            if (!FileLocks.TryGetValue(path, out var fileLock))
            {
                fileLock = new object();
                FileLocks[path] = fileLock;
            }
            return fileLock;
        }
    }

    private static CacheFile ReadFile(string path)
    {
        if (!File.Exists(path)) return new CacheFile();
        try
        {
            var json = File.ReadAllText(path, Encoding.UTF8);
            return string.IsNullOrWhiteSpace(json)
                ? new CacheFile()
                : JsonSerializer.Deserialize<CacheFile>(json, Options) ?? new CacheFile();
        }
        catch (Exception ex)
        {
            Logger.Warn($"[CACHE] Read failed: {path}, {ex.Message}");
            return new CacheFile();
        }
    }

    private static void WriteFile(string path, CacheFile file)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(file, Options), Encoding.UTF8);
    }
}
