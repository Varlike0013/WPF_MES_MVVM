using CodeMaker.Core;
using CodeMaker.Core.Models;
using CodeMaker.Data.Csv;
using CodeMaker.Data.Database;

namespace CodeMaker.Data.Configuration;

public sealed class AppSettings
{
    public DatabaseSettings Database { get; set; } = new();

    public CsvSourceOptions Csv { get; set; } = new();

    public BarcodeOptions Barcode { get; set; } = new();

    public string OutputDirectory { get; set; } = string.Empty;

    public string FileNameTemplate { get; set; } = "{index}_{value}";

    public BarcodeOutputFormat OutputFormat { get; set; } = BarcodeOutputFormat.Png;
}
