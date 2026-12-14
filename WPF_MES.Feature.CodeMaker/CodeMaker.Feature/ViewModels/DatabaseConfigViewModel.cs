using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data;
using System.Runtime.CompilerServices;
using CodeMaker.Data.Database;
using Microsoft.Win32;

namespace CodeMaker.Feature.ViewModels;

public sealed class DatabaseConfigViewModel : ViewModelBase
{
    private readonly MainViewModel _main;
    private readonly Action _navigateToPreview;
    private readonly DatabaseService _databaseService = new();
    private DatabaseProvider _provider;
    private string _server;
    private string _databaseName;
    private string _userId;
    private string _password;
    private string _portText;
    private string _sqliteFile;
    private string _odbcDsn;
    private string _oracleDsn;
    private string _extraParameters;
    private string _timeoutText;
    private string _queryText;
    private string _valueColumn;
    private string _labelColumn;
    private string _connectionString = string.Empty;
    private string _testResult = "尚未测试连接。";
    private bool _testFailed;
    private DataTable? _resultTable;
    private QueryResult? _lastResult;

    public DatabaseConfigViewModel(MainViewModel main, Action navigateToPreview)
    {
        _main = main;
        _navigateToPreview = navigateToPreview;
        var s = main.Settings.Database;
        _provider = s.Provider;
        _server = s.Server;
        _databaseName = s.Database;
        _userId = s.UserId;
        _password = s.Password;
        _portText = s.Port.ToString();
        _sqliteFile = s.SqliteFile;
        _odbcDsn = s.OdbcDsn;
        _oracleDsn = s.OracleDsn;
        _extraParameters = s.ExtraParameters;
        _timeoutText = s.ConnectionTimeout.ToString();
        _queryText = s.DefaultQuery;
        _valueColumn = s.ValueColumn;
        _labelColumn = s.LabelColumn;
        RefreshConnectionString();

        TestConnectionCommand = new AsyncRelayCommand(TestConnectionAsync);
        QueryCommand = new AsyncRelayCommand(QueryAsync, () => !string.IsNullOrWhiteSpace(QueryText));
        PreviewCommand = new RelayCommand(_ => CreatePreview(), _ => _lastResult is not null);
        BrowseSqliteCommand = new RelayCommand(_ => BrowseSqlite());
        SaveCommand = new RelayCommand(_ => _main.SaveSettings());
    }

    public Array Providers => Enum.GetValues<DatabaseProvider>();

    public DatabaseProvider Provider
    {
        get => _provider;
        set
        {
            if (!SetConn(ref _provider, value)) return;
            PortText = value == DatabaseProvider.MySql ? "3306" : "1433";
            OnPropertyChanged(nameof(IsServerVisible));
            OnPropertyChanged(nameof(IsSqliteVisible));
            OnPropertyChanged(nameof(IsOracleVisible));
            OnPropertyChanged(nameof(IsOdbcVisible));
        }
    }

    public bool IsServerVisible => Provider is DatabaseProvider.SqlServer or DatabaseProvider.MySql;

    public bool IsSqliteVisible => Provider == DatabaseProvider.SQLite;

    public bool IsOracleVisible => Provider == DatabaseProvider.Oracle;

    public bool IsOdbcVisible => Provider == DatabaseProvider.Odbc;

    public string Server { get => _server; set => SetConn(ref _server, value); }

    public string DatabaseName { get => _databaseName; set => SetConn(ref _databaseName, value); }

    public string UserId { get => _userId; set => SetConn(ref _userId, value); }

    public string Password { get => _password; set => SetConn(ref _password, value); }

    public string PortText { get => _portText; set => SetConn(ref _portText, value); }

    public string SqliteFile { get => _sqliteFile; set => SetConn(ref _sqliteFile, value); }

    public string OdbcDsn { get => _odbcDsn; set => SetConn(ref _odbcDsn, value); }

    public string OracleDsn { get => _oracleDsn; set => SetConn(ref _oracleDsn, value); }

    public string ExtraParameters { get => _extraParameters; set => SetConn(ref _extraParameters, value); }

    public string TimeoutText { get => _timeoutText; set => SetConn(ref _timeoutText, value); }

    public string QueryText
    {
        get => _queryText;
        set { if (SetProperty(ref _queryText, value)) QueryCommand.RaiseCanExecuteChanged(); }
    }

    public string ValueColumn { get => _valueColumn; set => SetProperty(ref _valueColumn, value); }

    public string LabelColumn { get => _labelColumn; set => SetProperty(ref _labelColumn, value); }

    public string ConnectionString
    {
        get => _connectionString;
        private set => SetProperty(ref _connectionString, value);
    }

    public string TestResult
    {
        get => _testResult;
        private set => SetProperty(ref _testResult, value);
    }

    public bool TestFailed
    {
        get => _testFailed;
        private set => SetProperty(ref _testFailed, value);
    }

    public DataTable? ResultTable
    {
        get => _resultTable;
        private set => SetProperty(ref _resultTable, value);
    }

    public ObservableCollection<string> ResultColumns { get; } = new();

    public AsyncRelayCommand TestConnectionCommand { get; }

    public AsyncRelayCommand QueryCommand { get; }

    public RelayCommand PreviewCommand { get; }

    public RelayCommand BrowseSqliteCommand { get; }

    public RelayCommand SaveCommand { get; }

    private bool SetConn<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (!SetProperty(ref field, value, name)) return false;
        RefreshConnectionString();
        return true;
    }

    private void RefreshConnectionString()
    {
        var settings = _main.Settings.Database;
        settings.Provider = Provider;
        settings.Server = Server;
        settings.Database = DatabaseName;
        settings.UserId = UserId;
        settings.Password = Password;
        settings.Port = int.TryParse(PortText, out var port) ? port : 1433;
        settings.SqliteFile = SqliteFile;
        settings.OdbcDsn = OdbcDsn;
        settings.OracleDsn = OracleDsn;
        settings.ExtraParameters = ExtraParameters;
        settings.ConnectionTimeout = int.TryParse(TimeoutText, out var timeout) ? Math.Clamp(timeout, 1, 300) : 10;
        settings.DefaultQuery = QueryText;
        settings.ValueColumn = ValueColumn.Trim();
        settings.LabelColumn = LabelColumn.Trim();
        ConnectionString = settings.BuildConnectionString();
    }

    private void BrowseSqlite()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "选择 SQLite 数据库文件",
            Filter = "数据库文件 (*.db;*.sqlite;*.sqlite3)|*.db;*.sqlite;*.sqlite3|所有文件 (*.*)|*.*"
        };
        if (dialog.ShowDialog() == true) SqliteFile = dialog.FileName;
    }

    private async Task TestConnectionAsync()
    {
        TestResult = "正在测试连接...";
        RefreshConnectionString();
        var result = await _databaseService.TestConnectionAsync(_main.Settings.Database).ConfigureAwait(true);
        TestFailed = !result.Success;
        TestResult = result.Success
            ? $"连接成功，耗时 {result.Elapsed.TotalMilliseconds:F0} ms{(string.IsNullOrEmpty(result.ServerVersion) ? "" : $"，版本 {result.ServerVersion}")}"
            : $"连接失败：{result.Message}";
        _main.StatusMessage = TestResult;
    }

    private async Task QueryAsync()
    {
        try
        {
            RefreshConnectionString();
            var sql = QueryText.Trim();
            var result = await _databaseService.QueryAsync(_main.Settings.Database, sql).ConfigureAwait(true);
            _lastResult = result;

            ResultColumns.Clear();
            foreach (var column in result.Columns) ResultColumns.Add(column);

            var table = new DataTable("QueryResult");
            foreach (var column in result.Columns) table.Columns.Add(column);
            foreach (var row in result.Rows) table.Rows.Add(row);
            ResultTable = table;

            if (!result.Columns.Contains(ValueColumn.Trim(), StringComparer.OrdinalIgnoreCase))
                ValueColumn = result.Columns.FirstOrDefault() ?? string.Empty;
            if (!result.Columns.Contains(LabelColumn.Trim(), StringComparer.OrdinalIgnoreCase))
                LabelColumn = result.Columns.Length > 1 ? result.Columns[1] : ValueColumn;

            PreviewCommand.RaiseCanExecuteChanged();
            _main.StatusMessage = $"查询完成，返回 {result.RowCount} 行。请选择内容列和文本列，然后点击“生成条码预览”。";
        }
        catch (Exception ex)
        {
            _lastResult = null;
            ResultColumns.Clear();
            ResultTable = null;
            PreviewCommand.RaiseCanExecuteChanged();
            _main.StatusMessage = "查询失败：" + ex.Message;
        }
    }

    private void CreatePreview()
    {
        if (_lastResult is null) return;
        try
        {
            var items = DatabaseDataSource.Map(_lastResult, ValueColumn.Trim(), LabelColumn.Trim());
            if (items.Count == 0)
            {
                _main.StatusMessage = "没有生成条码数据，请检查内容列映射。";
                return;
            }

            _main.SetItems(items, "数据库查询");
            _main.StatusMessage = $"已根据查询结果生成 {items.Count} 条条码数据。";
            _navigateToPreview();
        }
        catch (Exception ex)
        {
            _main.StatusMessage = "生成预览失败：" + ex.Message;
        }
    }
}
