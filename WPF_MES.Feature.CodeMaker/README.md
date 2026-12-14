# CodeMaker 条码生成功能插件

基于 C# / WPF / ZXing.NET 的条码与二维码生成功能，作为 MES 的**功能插件**运行，菜单路径为 `P13程序执行 / CodeMaker / 条码生成器`。

## 1. 项目结构

| 项目 | 类型 | 说明 |
| --- | --- | --- |
| `CodeMaker.Core` | DLL | 条码生成、图文合成、PNG/JPEG/BMP 保存、批量导出、统一数据源接口 |
| `CodeMaker.Data` | DLL | CSV 读取与编码识别、数据库配置/连接测试/查询取数、本机配置持久化 |
| `CodeMaker.Feature` | DLL | 插件入口 `IFeatureModule`、全部 ViewModel 与 XAML UI（使用 `WPF_MES.Shared` 共享主题） |

依赖方向：`CodeMaker.Feature` → `CodeMaker.Data` → `CodeMaker.Core`。

## 2. 编译

统一使用仓库根目录的全局构建脚本，本项目不再保留独立构建脚本：

```powershell
.\build.ps1                         # 编译整个解决方案（含 CodeMaker 三个项目）
.\build.ps1 CodeMaker.Feature       # 只编译插件（连同其依赖）
.\build.ps1 CodeMaker.Feature -Configuration Release
```

`CodeMaker.Feature` 的构建后目标会把插件及全部依赖 DLL 自动复制到
`WPF_MES_MVVM/bin/<配置>/net10.0-windows/Features/`：插件清单 `WPF_MES.Feature.CodeMaker.dll` 放顶层，私有依赖放 `Features/CodeMaker/`。加载器只扫描顶层一层目录，依赖优先从同名子目录解析。`WPF_MES.Contracts.dll` 由宿主提供，不会重复复制。

## 3. 界面使用流程

### 3.1 CSV 数据

1. 选择文件，设置分隔符（逗号/分号/Tab/竖线）、编码（可自动识别 UTF-8、GB18030、UTF-16）、是否含表头、跳过行数。
2. 点击“读取预览”，下方表格显示前若干行。
3. 选择“内容列”和“文本列”（也可输入从 0 开始的列序号）。
4. 点击“加载为条码数据”，自动切到“预览与导出”页。

### 3.2 数据库通用流程

1. 选择数据库类型并填写连接参数，连接字符串实时生成。
2. 点击“测试连接”，确认能连通。
3. 输入 `SELECT` 或 `WITH` 查询，点击“执行查询”。
4. 选择内容列和文本列，点击“生成条码预览”切到预览页。

查询限制：

- 只允许 `SELECT` 或 `WITH` 开头的语句，防止误修改数据。
- 一次只能执行一条语句（不能包含分号分隔的多条语句）。
- 最多读取 2000 行。
- 内容列不能为空；空值行会被跳过。

### 3.3 预览与导出

- 条码类型：QR、Code128、Code39、EAN-13、EAN-8、ITF、Code93、PDF417、DataMatrix。
- 可调参数：宽高、静区边距、二维码纠错级别、字体大小、每行字数、前景色、背景色。
- 预览区严格按“上方条码、下方内容文本”显示。
- “保存当前图片”按文件对话框选择路径；“批量保存全部”按模板批量输出，模板支持 `{index}`、`{value}`、`{text}`，非法文件名字符自动替换。

配置保存在 `%APPDATA%/CodeMaker/settings.json`。密码以明文保存在本机文件中，请勿在公共电脑上使用。

## 4. 每种数据库如何配置与打开

### 4.1 SQL Server

| 字段 | 填写内容 |
| --- | --- |
| 服务器 | 主机名、IP 或 `host\instance`，例如 `10.0.0.5` 或 `10.0.0.5\SQLEXPRESS` |
| 端口 | 默认 `1433`；使用命名实例时通常不用单独填端口 |
| 数据库名 | 要连接的数据库名 |
| 用户名 / 密码 | SQL 账号；留空用户名则使用 Windows 集成身份验证 |
| 超时 | 连接超时秒数 |
| 附加参数 | 追加到连接字符串末尾，例如 `TrustServerCertificate=True` |

```csharp
var settings = new DatabaseSettings
{
    Provider = DatabaseProvider.SqlServer,
    Server = "10.0.0.5",
    Database = "SAJET",
    UserId = "sa",
    Password = "你的密码",
    ConnectionTimeout = 10
};

var result = await new DatabaseService().TestConnectionAsync(settings);
// Server=10.0.0.5;Database=SAJET;User Id=sa;Password=...;TrustServerCertificate=True;Encrypt=False;Connect Timeout=10;
```

Windows 集成身份验证：把 `UserId` 和 `Password` 留空即可，程序会自动使用 `Integrated Security=True`。

### 4.2 MySQL / MariaDB

默认端口 `3306`，连接字符串使用 `MySqlConnector`，默认带 `CharSet=utf8mb4`。

```csharp
var settings = new DatabaseSettings
{
    Provider = DatabaseProvider.MySql,
    Server = "10.0.0.8",
    Port = 3306,
    Database = "sajet",
    UserId = "root",
    Password = "你的密码"
};
```

### 4.3 SQLite

```csharp
var settings = new DatabaseSettings
{
    Provider = DatabaseProvider.SQLite,
    SqliteFile = @"D:\data\sajet.db"
};
```

本地文件数据库，不需要服务器、端口和账号。

### 4.4 Oracle

使用 `Oracle.ManagedDataAccess.Core` 官方托管驱动，**不需要安装 Oracle 客户端，也不需要配置 TNS_ADMIN**。

DSN 支持三种写法：

```text
10.240.144.17:1521/SAJET                         # EZCONNECT：主机:端口/服务名
SAJET                                            # 本机 tnsnames.ora 中的别名
(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST=10.240.144.17)(PORT=1521))(CONNECT_DATA=(SERVICE_NAME=SAJET)))
```

```csharp
var settings = new DatabaseSettings
{
    Provider = DatabaseProvider.Oracle,
    UserId = "SAJET",
    Password = "你的密码",
    OracleDsn = "10.240.144.17:1521/SAJET",
    ConnectionTimeout = 10
};
// User Id=SAJET;Password=***;Data Source=10.240.144.17:1521/SAJET;Connection Timeout=10;Pooling=True;
```

PDB 数据库把 DSN 中的服务名换成 PDB 服务名即可。

### 4.5 ODBC

使用前需在 **Windows ODBC 数据源管理器** 中创建 DSN：64 位程序用 `C:\Windows\System32\odbcad32.exe`，32 位程序用 `C:\Windows\SysWOW64\odbcad32.exe`。

```csharp
var settings = new DatabaseSettings
{
    Provider = DatabaseProvider.Odbc,
    OdbcDsn = "MyDsn",
    UserId = "user",
    Password = "你的密码"
};
```

## 5. DLL 功能与 API 说明

引用方式：添加对 `CodeMaker.Core.dll`、`CodeMaker.Data.dll` 的项目引用或 DLL 引用。主要命名空间：

```csharp
using CodeMaker.Core;              // 生成、保存、批量服务
using CodeMaker.Core.Abstractions; // IBarcodeDataSource
using CodeMaker.Core.Models;       // 数据模型与枚举
using CodeMaker.Data.Csv;          // CSV 数据源
using CodeMaker.Data.Database;     // 数据库配置、连接、查询
using CodeMaker.Data.Configuration;// AppSettings / SettingsStore
```

### 5.1 CodeMaker.Core 类型速查

| 类型 | 作用 |
| --- | --- |
| `BarcodeGenerator` | 根据内容和参数生成条码像素矩阵 |
| `BarcodeOptions` | 条码类型、尺寸、颜色、文字、纠错级别等参数 |
| `BarcodeImageSaver` | 合成条码与下方文字并保存为 PNG/JPEG/BMP |
| `BarcodeBatchService` | 单条预览渲染与批量生成保存 |
| `BarcodeItem` | 一条待生成数据：`Value` 编码，`DisplayText` 显示 |
| `RasterImage` | BGRA32 像素数据 `Pixels`、`Width`、`Height` |
| `BarcodeKind` | 条码类型枚举 |
| `QrErrorCorrection` | 二维码纠错级别：`Low`、`Medium`、`Quartile`、`High` |
| `BarcodeOutputFormat` | 输出格式：`Png`、`Jpeg`、`Bmp` |
| `BarcodeSaveResult` | 批量保存结果：`Value`、`FilePath`、`Error`、`Success` |
| `IBarcodeDataSource` | 自定义数据源接口 |

### 5.2 BarcodeGenerator：生成条码

```csharp
var generator = new BarcodeGenerator();
var options = new BarcodeOptions
{
    Kind = BarcodeKind.QrCode,
    Width = 400,
    Height = 400,
    Margin = 12,
    ErrorCorrection = QrErrorCorrection.Medium,
    ForeColor = "#111111",
    BackColor = "#FFFFFF"
};

RasterImage barcode = generator.Generate("HELLO-001", options);
```

- `Generate` 返回 `RasterImage`，`Pixels` 为 BGRA32 字节数组，长度 `Width * Height * 4`。
- 二维码用 `Width` 和 `Height` 的较小值生成正方形。
- 一维码不适合中文；含中文请用 QR / PDF417 / DataMatrix。
- `BarcodeGenerator` 无状态，可复用，也可并行使用。

`BarcodeOptions` 属性：

| 属性 | 默认值 | 说明 |
| --- | --- | --- |
| `Kind` | `QrCode` | 条码类型 |
| `Width` / `Height` | 420 / 240 | 图像像素尺寸 |
| `Margin` | 12 | 静区边距（像素） |
| `ErrorCorrection` | `Medium` | 纠错级别，越高容量越小 |
| `ShowText` | `true` | 是否在下方绘制文字 |
| `FontFamily` | `Microsoft YaHei` | 文字字体 |
| `FontSize` | 20 | 文字字号（像素） |
| `MaxCharsPerLine` | 22 | 每行最大字符数，超过折行，最多 3 行 |
| `ForeColor` / `BackColor` | `#111111` / `#FFFFFF` | `#RRGGBB` 格式 |
| `Clone()` | — | 复制参数对象 |

### 5.3 BarcodeImageSaver：合成文字与保存

```csharp
var saver = new BarcodeImageSaver();
RasterImage image = saver.Compose(barcode, "产品编号 HELLO-001", options);
saver.Save(image, @"D:\out\hello.png", BarcodeOutputFormat.Png);
byte[] pngBytes = saver.ToBytes(image, BarcodeOutputFormat.Png);
```

目录不存在时会自动创建。

### 5.4 BarcodeBatchService：预览与批量导出

```csharp
var batch = new BarcodeBatchService();
RasterImage preview = batch.CreatePreview(
    new BarcodeItem("HELLO-001", "产品编号 HELLO-001"), options);

var progress = new Progress<(int Done, int Total, string Current)>(p =>
    Console.WriteLine($"{p.Done}/{p.Total}: {p.Current}"));

IReadOnlyList<BarcodeSaveResult> results = batch.SaveAll(
    items, options, @"D:\out",
    fileNameTemplate: "{index}_{value}",
    format: BarcodeOutputFormat.Png,
    progress: progress);
```

- 模板占位符：`{index}`（4 位序号）、`{value}`、`{text}`。
- 非法文件名字符替换为 `_`；重名自动追加 `_1`、`_2`。
- 单条失败不中断，错误信息在 `BarcodeSaveResult.Error`。
- 支持 `IProgress` 回调与 `CancellationToken`。

### 5.5 RasterImage 跨界面转换

转 WPF `BitmapSource`：

```csharp
using System.Windows.Media.Imaging;

var bitmap = BitmapSource.Create(
    raster.Width, raster.Height, 96, 96,
    PixelFormats.Bgra32, null,
    raster.Pixels, raster.Width * 4);
```

### 5.6 IBarcodeDataSource：自定义数据源

```csharp
public sealed class MySource : IBarcodeDataSource
{
    public string DisplayName => "我的数据源";

    public Task<IReadOnlyList<BarcodeItem>> GetItemsAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<BarcodeItem>>(new[]
        {
            new BarcodeItem("CODE-001", "产品一"),
            new BarcodeItem("CODE-002", "产品二")
        });
}
```

## 6. CodeMaker.Data API 说明

### 6.1 CSV：CsvSourceOptions / CsvDataSource

```csharp
var options = new CsvSourceOptions
{
    FilePath = @"D:\data.csv",
    Delimiter = ',',        // 也支持 ';'、'\t'、'|'
    HasHeader = true,
    EncodingName = "auto",  // auto / utf-8 / gb18030 / unicode
    SkipRows = 0,
    ValueColumn = "code",
    LabelColumn = "name"
};

CsvPreview preview = await CsvDataSource.ReadPreviewAsync(options, maxRows: 100);
IReadOnlyList<BarcodeItem> items = await new CsvDataSource(options).GetItemsAsync();
```

- `EncodingName = "auto"` 先识别 BOM，再尝试严格 UTF-8，失败回退 GBK/GB18030。
- 支持带引号字段、转义引号 `""` 和字段内换行。
- 列可写名称（不区分大小写）或 0 基列序号。
- `BarcodeItem.Fields` 保存整行数据。

### 6.2 数据库配置：DatabaseSettings

```csharp
var settings = new DatabaseSettings
{
    Provider = DatabaseProvider.Oracle,
    UserId = "SAJET",
    Password = "你的密码",
    OracleDsn = "10.240.144.17:1521/SAJET",
    ConnectionTimeout = 10,
    DefaultQuery = "SELECT code, name FROM products",
    ValueColumn = "CODE",
    LabelColumn = "NAME"
};

string connectionString = settings.BuildConnectionString();
```

| 属性 | 用途 |
| --- | --- |
| `Provider` | `SqlServer` / `MySql` / `SQLite` / `Oracle` / `Odbc` |
| `Server`、`Port`、`Database` | SQL Server、MySQL 使用 |
| `UserId`、`Password` | SQL Server、MySQL、Oracle、ODBC 使用 |
| `SqliteFile` | SQLite 文件路径 |
| `OracleDsn` | Oracle EZCONNECT / TNS 别名 / TNS 描述符 |
| `OdbcDsn` | Windows ODBC 数据源名称 |
| `ExtraParameters` | 追加到连接字符串末尾 |
| `ConnectionTimeout` | 连接超时秒数 |
| `DefaultQuery` | 默认查询语句 |
| `ValueColumn`、`LabelColumn` | 默认列映射 |

### 6.3 连接测试与查询：DatabaseService

```csharp
var db = new DatabaseService();
DatabaseConnectionTestResult test = await db.TestConnectionAsync(settings);
QueryResult result = await db.QueryAsync(
    settings, "SELECT code, name FROM products WHERE ROWNUM <= 100", maxRows: 2000);
```

- `TestConnectionAsync` 捕获异常返回结果，不直接抛出。
- `QueryAsync` 只执行只读查询，非法语句抛 `InvalidOperationException`。
- `QueryResult.Rows` 每行为 `object?[]`。
- `DatabaseService.CreateConnection(settings)` 返回标准 `DbConnection`。

### 6.4 结果映射：DatabaseDataSource

```csharp
var source = new DatabaseDataSource(
    settings, "SELECT code, name FROM products", valueColumn: "code", labelColumn: "name");
IReadOnlyList<BarcodeItem> items = await source.GetItemsAsync();
IReadOnlyList<BarcodeItem> mapped = DatabaseDataSource.Map(result, "code", "name");
```

列匹配顺序：列名不区分大小写 → 列序号 → 内容列留空取第一列、文本列留空取第二列。

### 6.5 配置持久化：AppSettings / SettingsStore

```csharp
var settings = SettingsStore.Load(); // %APPDATA%/CodeMaker/settings.json
settings.Barcode.Kind = BarcodeKind.Code128;
settings.OutputDirectory = @"D:\out";
SettingsStore.Save(settings);
```

包含 `Database`、`Csv`、`Barcode`、`OutputDirectory`、`FileNameTemplate`、`OutputFormat`；读取失败自动返回默认配置。

## 7. 完整示例：CSV → 生成并批量保存

```csharp
using CodeMaker.Core;
using CodeMaker.Core.Models;
using CodeMaker.Data.Csv;

var options = new BarcodeOptions { Kind = BarcodeKind.QrCode, Width = 400, Height = 400, ShowText = true };
var items = await new CsvDataSource(new CsvSourceOptions
{
    FilePath = @"D:\data.csv", ValueColumn = "code", LabelColumn = "name"
}).GetItemsAsync();

var results = new BarcodeBatchService().SaveAll(items, options, @"D:\out", "{index}_{value}");
Console.WriteLine($"成功 {results.Count(r => r.Success)} / {results.Count}");
```

## 8. 常见问题

- **一维条码生成中文失败**：改用 QR、PDF417 或 DataMatrix。
- **二维码扫不出来**：降低纠错级别或增大 `Width/Height`。
- **CSV 中文乱码**：显式设 `EncodingName` 为 `gb18030` 或 `utf-8`。
- **数据库查询被拒绝**：只允许 `SELECT`/`WITH`，且不能有多条语句。
- **Oracle 连接失败**：确认 DSN `host:port/service_name`、端口 `1521` 和服务名。
- **批量保存部分失败**：检查 `BarcodeSaveResult.Error`。

## 9. 插件注意事项

- 插件由主程序通过 `Assembly.LoadFrom` 加载，UI 直接使用共享主题资源（`PrimaryBrush`、`CardBackgroundBrush`、`PrimaryButton`、`DataGridStyle`、`BoolToVisibility` 等），不要再定义插件私有主题；`DataGrid` 需显式写 `AutoGenerateColumns="True"` 以覆盖共享样式的默认值。
- 插件会注入所有菜单式 Shell 模块；独立窗口模块不构建菜单，因此不会显示。
- `WPF_MES.Contracts.dll` 由宿主提供，不要复制到 `Features/`。
- 数据库驱动版本需与宿主兼容（本插件使用 `Oracle.ManagedDataAccess.Core 23.26.301`，与 AOI/GEDTA/SAJET 模块一致）。

## 10. 主要依赖

| 库 | 版本 | 用途 |
| --- | --- | --- |
| `ZXing.Net` | 0.16.10 | 条码/二维码编码 |
| `System.Drawing.Common` | 8.0.10 | 图文合成与图片保存 |
| `Microsoft.Data.SqlClient` | 5.2.2 | SQL Server 驱动 |
| `Microsoft.Data.Sqlite` | 8.0.10 | SQLite 驱动 |
| `MySqlConnector` | 2.3.5 | MySQL/MariaDB 驱动 |
| `Oracle.ManagedDataAccess.Core` | 23.26.301 | Oracle 托管驱动，无需客户端 |
| `System.Data.Odbc` | 8.0.1 | ODBC 数据源驱动 |
