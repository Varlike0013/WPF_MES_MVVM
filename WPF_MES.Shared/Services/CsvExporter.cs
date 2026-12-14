using System.IO;
using System.Text;

namespace WPF_MES.Shared;

/// <summary>
/// CSV 导出工具，UTF-8 BOM，Excel 打开中文不乱码。
/// </summary>
public static class CsvExporter
{
    public static void Export<T>(
        string filePath,
        IReadOnlyList<string> headers,
        IEnumerable<T> rows,
        Func<T, IReadOnlyList<string>> rowSelector)
    {
        var dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(dir)) Directory.CreateDirectory(dir);

        using var writer = new StreamWriter(filePath, false, new UTF8Encoding(true));
        writer.WriteLine(string.Join(",", headers.Select(Escape)));
        foreach (var item in rows)
            writer.WriteLine(string.Join(",", rowSelector(item).Select(Escape)));
    }

    private static string Escape(string? field)
    {
        if (string.IsNullOrEmpty(field)) return string.Empty;

        var needQuote = field.Contains(',') || field.Contains('"') ||
                        field.Contains('\n') || field.Contains('\r');
        return needQuote ? "\"" + field.Replace("\"", "\"\"") + "\"" : field;
    }
}
