using CodeMaker.Feature.Views;
using WPF_MES.Contracts;

namespace CodeMaker.Feature;

/// <summary>
/// CodeMaker 功能插件。
/// 挂载位置：P13程序执行 / CodeMaker.
/// 不限制模块，所有菜单式 Shell 模块都会显示该入口。
/// </summary>
public sealed class CodeMakerFeature : IFeatureModule
{
    public string MenuPath => "P13程序执行/CodeMaker";

    public System.Windows.Controls.UserControl CreateView() => new CodeMakerFeatureView();
}
