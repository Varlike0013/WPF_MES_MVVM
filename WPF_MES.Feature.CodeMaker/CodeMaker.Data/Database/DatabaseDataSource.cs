using System.Globalization;
using CodeMaker.Core.Abstractions;
using CodeMaker.Core.Models;

namespace CodeMaker.Data.Database;

/// <summary>
/// 将数据库查询结果映射为条码数据。可通过列名或列序号指定内容列与文本列。
/// </summary>
public sealed class DatabaseDataSource : IBarcodeDataSource
{
    public DatabaseDataSource(DatabaseSettings settings, string query, string? valueColumn = null, string? labelColumn = null)
    {
        Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        Query = query;
        ValueColumn = valueColumn ?? settings.ValueColumn;
        LabelColumn = labelColumn ?? settings.LabelColumn;
    }

    public DatabaseSettings Settings { get; }

    public string Query { get; }

    public string? ValueColumn { get; }

    public string? LabelColumn { get; }

    public string DisplayName => "数据库查询";

    public async Task<IReadOnlyList<BarcodeItem>> GetItemsAsync(CancellationToken cancellationToken = default)
    {
        var result = await new DatabaseService().QueryAsync(Settings, Query, 2000, cancellationToken).ConfigureAwait(false);
        return Map(result, ValueColumn, LabelColumn);
    }

    public static IReadOnlyList<BarcodeItem> Map(QueryResult result, string? valueColumn, string? labelColumn)
    {
        ArgumentNullException.ThrowIfNull(result);
        var valueIndex = ResolveColumn(result.Columns, valueColumn, 0);
        var labelIndex = string.IsNullOrWhiteSpace(labelColumn)
            ? Math.Min(1, result.Columns.Length - 1)
            : ResolveColumn(result.Columns, labelColumn, valueIndex);

        var items = new List<BarcodeItem>(result.RowCount);
        foreach (var row in result.Rows)
        {
            var value = ToText(row, valueIndex);
            if (string.IsNullOrWhiteSpace(value)) continue;
            items.Add(new BarcodeItem(value, ToText(row, labelIndex), BuildFields(result.Columns, row)));
        }
        return items;
    }

    private static int ResolveColumn(string[] columns, string? configured, int fallback)
    {
        if (string.IsNullOrWhiteSpace(configured)) return Math.Clamp(fallback, 0, Math.Max(0, columns.Length - 1));

        for (var i = 0; i < columns.Length; i++)
            if (string.Equals(columns[i], configured, StringComparison.OrdinalIgnoreCase)) return i;

        if (int.TryParse(configured, out var index) && index >= 0 && index < columns.Length) return index;
        return Math.Clamp(fallback, 0, Math.Max(0, columns.Length - 1));
    }

    private static string ToText(object?[] row, int index)
        => index >= 0 && index < row.Length ? Convert.ToString(row[index], CultureInfo.InvariantCulture) ?? string.Empty : string.Empty;

    private static Dictionary<string, string> BuildFields(string[] columns, object?[] row)
    {
        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < columns.Length && i < row.Length; i++)
            fields[columns[i]] = ToText(row, i);
        return fields;
    }
}
