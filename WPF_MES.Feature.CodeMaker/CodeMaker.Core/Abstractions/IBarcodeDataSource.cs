using CodeMaker.Core.Models;

namespace CodeMaker.Core.Abstractions;

/// <summary>
/// 数据源统一接口。CSV、数据库或自定义数据源实现此接口即可被生成流程使用。
/// </summary>
public interface IBarcodeDataSource
{
    string DisplayName { get; }

    Task<IReadOnlyList<BarcodeItem>> GetItemsAsync(CancellationToken cancellationToken = default);
}
