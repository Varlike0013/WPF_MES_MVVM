using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace WPF_MES.Shared;

/// <summary>
/// UTF-8 JSON 文件读写工具，中文不转义，加载失败返回 null。
/// </summary>
public static class JsonHelper
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static void Save<T>(string filePath, T value)
    {
        var dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(dir)) Directory.CreateDirectory(dir);

        var json = JsonSerializer.Serialize(value, Options);
        File.WriteAllText(filePath, json, Encoding.UTF8);
    }

    public static T? Load<T>(string filePath) where T : class
    {
        if (!File.Exists(filePath)) return null;

        try
        {
            var json = File.ReadAllText(filePath, Encoding.UTF8);
            return string.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<T>(json, Options);
        }
        catch
        {
            return null;
        }
    }
}
