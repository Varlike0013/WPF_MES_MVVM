using CodeMaker.Core.Models;

namespace CodeMaker.Core;

public sealed record BarcodeSaveResult(string Value, string? FilePath, string? Error)
{
    public bool Success => FilePath is not null;
}

/// <summary>
/// 批量生成服务：UI 预览和批量保存共用同一套逻辑，保证所见即所得。
/// </summary>
public sealed class BarcodeBatchService
{
    private readonly BarcodeGenerator _generator = new();
    private readonly BarcodeImageSaver _saver = new();

    public RasterImage CreatePreview(BarcodeItem item, BarcodeOptions options)
        => _saver.Compose(_generator.Generate(item.Value, options), item.DisplayText, options);

    public IReadOnlyList<BarcodeSaveResult> SaveAll(
        IEnumerable<BarcodeItem> items,
        BarcodeOptions options,
        string outputDirectory,
        string fileNameTemplate = "{index}_{value}",
        BarcodeOutputFormat format = BarcodeOutputFormat.Png,
        IProgress<(int Done, int Total, string Current)>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (string.IsNullOrWhiteSpace(outputDirectory)) throw new ArgumentException("输出目录不能为空。", nameof(outputDirectory));

        Directory.CreateDirectory(outputDirectory);
        var list = items.ToList();
        var results = new List<BarcodeSaveResult>(list.Count);
        var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var extension = format switch
        {
            BarcodeOutputFormat.Jpeg => ".jpg",
            BarcodeOutputFormat.Bmp => ".bmp",
            _ => ".png"
        };

        for (var i = 0; i < list.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var item = list[i];
            progress?.Report((i, list.Count, item.DisplayText));

            try
            {
                var image = _generator.Generate(item.Value, options);
                var composed = _saver.Compose(image, item.DisplayText, options);
                var fileName = BuildFileName(fileNameTemplate, i + 1, item, extension, usedNames);
                var path = Path.Combine(outputDirectory, fileName);
                _saver.Save(composed, path, format);
                results.Add(new BarcodeSaveResult(item.Value, path, null));
            }
            catch (Exception ex)
            {
                results.Add(new BarcodeSaveResult(item.Value, null, ex.Message));
            }
        }

        progress?.Report((list.Count, list.Count, "完成"));
        return results;
    }

    private static string BuildFileName(string template, int index, BarcodeItem item, string extension, HashSet<string> usedNames)
    {
        var name = template
            .Replace("{index}", index.ToString("D4"), StringComparison.OrdinalIgnoreCase)
            .Replace("{value}", item.Value, StringComparison.OrdinalIgnoreCase)
            .Replace("{text}", item.DisplayText, StringComparison.OrdinalIgnoreCase);

        var invalid = Path.GetInvalidFileNameChars();
        name = new string(name.Select(ch => invalid.Contains(ch) ? '_' : ch).ToArray());
        name = string.Join("_", name.Split(new[] { '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries));
        if (name.Length > 80) name = name[..80];
        if (string.IsNullOrWhiteSpace(name)) name = $"barcode_{index:D4}";

        var candidate = name.EndsWith(extension, StringComparison.OrdinalIgnoreCase) ? name : name + extension;
        var suffix = 1;
        while (!usedNames.Add(candidate))
        {
            candidate = $"{name}_{suffix++}{extension}";
        }
        return candidate;
    }
}
