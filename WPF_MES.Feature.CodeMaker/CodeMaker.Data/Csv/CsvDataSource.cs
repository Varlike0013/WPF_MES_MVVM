using System.Text;
using CodeMaker.Core.Abstractions;
using CodeMaker.Core.Models;

namespace CodeMaker.Data.Csv;

/// <summary>
/// CSV 数据源：字段映射支持列名或不带表头时的列序号。
/// </summary>
public sealed class CsvDataSource : IBarcodeDataSource
{
    static CsvDataSource()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public CsvDataSource(CsvSourceOptions options)
    {
        Options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public CsvSourceOptions Options { get; }

    public string DisplayName => "CSV 文件";

    public static async Task<CsvPreview> ReadPreviewAsync(CsvSourceOptions options, int maxRows = 8, CancellationToken cancellationToken = default)
    {
        var table = await ReadTableAsync(options, cancellationToken).ConfigureAwait(false);
        return new CsvPreview(table.Columns, table.Rows.Take(maxRows).ToArray());
    }

    public async Task<IReadOnlyList<BarcodeItem>> GetItemsAsync(CancellationToken cancellationToken = default)
    {
        var table = await ReadTableAsync(Options, cancellationToken).ConfigureAwait(false);
        var valueIndex = ResolveColumn(table.Columns, Options.ValueColumn, 0);
        var labelIndex = string.IsNullOrWhiteSpace(Options.LabelColumn)
            ? valueIndex
            : ResolveColumn(table.Columns, Options.LabelColumn, Math.Min(1, table.Columns.Length - 1));

        var items = new List<BarcodeItem>();
        foreach (var row in table.Rows)
        {
            var value = GetCell(row, valueIndex);
            if (string.IsNullOrWhiteSpace(value)) continue;
            items.Add(new BarcodeItem(value, GetCell(row, labelIndex), BuildFields(table.Columns, row)));
        }
        return items;
    }

    private static async Task<(string[] Columns, List<string[]> Rows)> ReadTableAsync(CsvSourceOptions options, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(options.FilePath) || !File.Exists(options.FilePath))
            throw new FileNotFoundException("CSV 文件不存在。", options.FilePath);

        var bytes = await File.ReadAllBytesAsync(options.FilePath, cancellationToken).ConfigureAwait(false);
        var encoding = ResolveEncoding(options.EncodingName, bytes);
        var text = encoding.GetString(bytes).TrimStart('\uFEFF');
        var rows = CsvTextParser.Parse(text, options.Delimiter);

        if (options.SkipRows > 0)
            rows = rows.Skip(options.SkipRows).ToList();
        if (rows.Count == 0)
            throw new InvalidDataException("CSV 文件中没有可读取的数据行。");

        string[] columns;
        List<string[]> data;
        if (options.HasHeader)
        {
            columns = rows[0].Select((c, i) => string.IsNullOrWhiteSpace(c) ? $"列{i + 1}" : c.Trim()).ToArray();
            data = rows.Skip(1).ToList();
        }
        else
        {
            var count = rows.Max(r => r.Length);
            columns = Enumerable.Range(0, count).Select(i => $"列{i + 1}").ToArray();
            data = rows;
        }

        var normalized = data
            .Where(r => r.Length > 1 || !string.IsNullOrWhiteSpace(r[0]))
            .Select(r =>
            {
                var padded = new string[columns.Length];
                for (var i = 0; i < columns.Length; i++) padded[i] = i < r.Length ? r[i].Trim() : string.Empty;
                return padded;
            })
            .ToList();

        return (columns, normalized);
    }

    private static int ResolveColumn(string[] columns, string configured, int fallback)
    {
        if (string.IsNullOrWhiteSpace(configured)) return Math.Clamp(fallback, 0, Math.Max(0, columns.Length - 1));

        for (var i = 0; i < columns.Length; i++)
            if (string.Equals(columns[i], configured, StringComparison.OrdinalIgnoreCase)) return i;

        if (int.TryParse(configured, out var index) && index >= 0 && index < columns.Length) return index;
        return Math.Clamp(fallback, 0, Math.Max(0, columns.Length - 1));
    }

    private static string GetCell(string[] row, int index) => index >= 0 && index < row.Length ? row[index] : string.Empty;

    private static Dictionary<string, string> BuildFields(string[] columns, string[] row)
    {
        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < columns.Length && i < row.Length; i++) fields[columns[i]] = row[i];
        return fields;
    }

    private static Encoding ResolveEncoding(string? name, byte[] bytes)
    {
        var key = (name ?? "auto").Trim().ToLowerInvariant();
        if (key is "auto" or "")
        {
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF) return new UTF8Encoding(true);
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE) return Encoding.Unicode;
            if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF) return Encoding.BigEndianUnicode;
            try
            {
                _ = new UTF8Encoding(false, true).GetString(bytes);
                return new UTF8Encoding(false);
            }
            catch (DecoderFallbackException)
            {
                return Encoding.GetEncoding(936);
            }
        }

        return key switch
        {
            "utf-8" or "utf8" => new UTF8Encoding(false),
            "gb18030" or "gbk" or "gb2312" or "936" => Encoding.GetEncoding(936),
            "unicode" or "utf-16" => Encoding.Unicode,
            "ascii" => Encoding.ASCII,
            _ => new UTF8Encoding(false)
        };
    }
}
