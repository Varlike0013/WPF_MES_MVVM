using System.Collections.ObjectModel;
using System.Data;
using CodeMaker.Data.Csv;
using Microsoft.Win32;

namespace CodeMaker.Feature.ViewModels;

public sealed class CsvImportViewModel : ViewModelBase
{
    private readonly MainViewModel _main;
    private readonly Action _navigateToPreview;
    private string _filePath;
    private string _delimiter = ",";
    private bool _hasHeader = true;
    private string _encodingName = "auto";
    private string _skipRows = "0";
    private string _valueColumn = string.Empty;
    private string _labelColumn = string.Empty;
    private DataTable? _previewTable;

    public CsvImportViewModel(MainViewModel main, Action navigateToPreview)
    {
        _main = main;
        _navigateToPreview = navigateToPreview;
        _filePath = main.Settings.Csv.FilePath;
        _delimiter = NormalizeDelimiter(main.Settings.Csv.Delimiter);
        _hasHeader = main.Settings.Csv.HasHeader;
        _encodingName = main.Settings.Csv.EncodingName;
        _skipRows = main.Settings.Csv.SkipRows.ToString();
        _valueColumn = main.Settings.Csv.ValueColumn;
        _labelColumn = main.Settings.Csv.LabelColumn;

        BrowseCommand = new RelayCommand(_ => Browse());
        RefreshPreviewCommand = new AsyncRelayCommand(RefreshPreviewAsync, () => !string.IsNullOrWhiteSpace(FilePath));
        LoadDataCommand = new AsyncRelayCommand(LoadDataAsync, () => !string.IsNullOrWhiteSpace(FilePath));
    }

    public List<KeyValuePair<string, string>> DelimiterOptions { get; } = new()
    {
        new("逗号 (,)", ","),
        new("分号 (;)", ";"),
        new("制表符 (Tab)", "\t"),
        new("竖线 (|)", "|")
    };

    public List<KeyValuePair<string, string>> EncodingOptions { get; } = new()
    {
        new("自动识别", "auto"),
        new("UTF-8", "utf-8"),
        new("GB18030 / GBK", "gb18030"),
        new("UTF-16", "unicode")
    };

    public ObservableCollection<string> Columns { get; } = new();

    public string FilePath
    {
        get => _filePath;
        set { if (SetProperty(ref _filePath, value)) { RefreshPreviewCommand.RaiseCanExecuteChanged(); LoadDataCommand.RaiseCanExecuteChanged(); } }
    }

    public string Delimiter
    {
        get => _delimiter;
        set => SetProperty(ref _delimiter, value);
    }

    public bool HasHeader
    {
        get => _hasHeader;
        set => SetProperty(ref _hasHeader, value);
    }

    public string EncodingName
    {
        get => _encodingName;
        set => SetProperty(ref _encodingName, value);
    }

    public string SkipRows
    {
        get => _skipRows;
        set => SetProperty(ref _skipRows, value);
    }

    public string ValueColumn
    {
        get => _valueColumn;
        set => SetProperty(ref _valueColumn, value);
    }

    public string LabelColumn
    {
        get => _labelColumn;
        set => SetProperty(ref _labelColumn, value);
    }

    public DataTable? PreviewTable
    {
        get => _previewTable;
        set => SetProperty(ref _previewTable, value);
    }

    public RelayCommand BrowseCommand { get; }

    public AsyncRelayCommand RefreshPreviewCommand { get; }

    public AsyncRelayCommand LoadDataCommand { get; }

    private void Browse()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "选择 CSV 文件",
            Filter = "CSV 文件 (*.csv;*.txt)|*.csv;*.txt|所有文件 (*.*)|*.*",
            FileName = FilePath
        };
        if (dialog.ShowDialog() != true) return;

        FilePath = dialog.FileName;
        _ = RefreshPreviewAsync();
    }

    private CsvSourceOptions BuildOptions()
    {
        var options = new CsvSourceOptions
        {
            FilePath = FilePath.Trim(),
            Delimiter = NormalizeDelimiter(Delimiter).FirstOrDefault(),
            HasHeader = HasHeader,
            EncodingName = EncodingName,
            SkipRows = int.TryParse(SkipRows, out var skip) ? Math.Max(0, skip) : 0,
            ValueColumn = ValueColumn.Trim(),
            LabelColumn = LabelColumn.Trim()
        };
        _main.Settings.Csv = options;
        return options;
    }

    private async Task RefreshPreviewAsync()
    {
        try
        {
            var options = BuildOptions();
            var preview = await CsvDataSource.ReadPreviewAsync(options, 100).ConfigureAwait(true);
            Columns.Clear();
            foreach (var column in preview.Columns) Columns.Add(column);

            if (string.IsNullOrWhiteSpace(ValueColumn) && preview.Columns.Length > 0) ValueColumn = preview.Columns[0];
            if (string.IsNullOrWhiteSpace(LabelColumn) && preview.Columns.Length > 1) LabelColumn = preview.Columns[1];

            var table = new DataTable("CsvPreview");
            foreach (var column in preview.Columns) table.Columns.Add(column);
            foreach (var row in preview.Rows) table.Rows.Add(row);
            PreviewTable = table;
            _main.StatusMessage = $"已读取预览：{preview.Rows.Count} 行，{preview.Columns.Length} 列。";
        }
        catch (Exception ex)
        {
            _main.StatusMessage = "读取 CSV 失败：" + ex.Message;
        }
    }

    private async Task LoadDataAsync()
    {
        try
        {
            var options = BuildOptions();
            var source = new CsvDataSource(options);
            var items = await source.GetItemsAsync().ConfigureAwait(true);
            if (items.Count == 0)
            {
                _main.StatusMessage = "没有读取到有效数据，请检查内容列设置。";
                return;
            }
            _main.SetItems(items, "CSV");
            _navigateToPreview();
        }
        catch (Exception ex)
        {
            _main.StatusMessage = "加载 CSV 失败：" + ex.Message;
        }
    }

    private static string NormalizeDelimiter(char delimiter) => delimiter switch
    {
        '\t' => "\\t",
        _ => delimiter.ToString()
    };

    private static string NormalizeDelimiter(string delimiter) => delimiter switch
    {
        "\\t" or "tab" or "Tab" => "\t",
        _ => delimiter
    };
}
