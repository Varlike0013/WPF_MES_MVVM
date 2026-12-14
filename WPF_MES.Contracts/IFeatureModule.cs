using System.Windows.Controls;

namespace WPF_MES.Contracts;

/// <summary>
/// 功能插件契约：把单个功能页面挂载到主程序菜单的指定路径。
///
/// 合规 DLL 约定：
/// - 放在主程序 Features 目录下
/// - 文件名以 WPF_MES.Feature. 开头
/// - 包含实现本接口且有公共无参构造函数的类型
/// </summary>
public interface IFeatureModule
{
    /// <summary>
    /// 菜单路径，用 / 或 \ 分隔，例如 "P02报表管理/管理/AAA"。
    /// 最后一段是叶子节点标题，前面的段落是分组（不存在时自动创建）。
    /// </summary>
    string MenuPath { get; }

    /// <summary>
    /// 创建功能页面。每次调用应返回新的 UserControl 实例。
    /// </summary>
    UserControl CreateView();
}
