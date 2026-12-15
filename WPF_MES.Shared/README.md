# WPF_MES.Shared

共享基础设施项目。主程序、模块和功能插件都引用它，用来统一主题、通用控件、弹窗、配置、日志和常用模型。

目标是避免各模块重复实现 UI 与基础设施，保证风格一致、行为一致。

## 1. 项目内容

| 目录 | 用途 |
| --- | --- |
| `Themes/` | 全局主题资源画刷、样式、模板、颜色定义、主题切换入口 |
| `Views/` | 共享 WPF 窗口：`InputDialog`、`TextDetailDialog`、`ConfirmDialog` |
| `Services/` | `Logger`、`JsonConfig<T>`、`JsonHelper`、`AppPaths`、`FileCache`、`ThemedMessageBox` 等 |
| `Mvvm/` | 通用转换器：`BoolToVisibility`、`InverseBool`、`Base64ToImage`、`ColorToHex` |
| `Models/` | 输入字段、下拉项、颜色分组等通用模型 |
| `MES/` 及顶层模型 | 条件管理、当前用户、网络聊天、共享文件等业务共享类型和帮助类 |

## 2. 引用方式

在其他项目中添加项目引用：

```xml
<ProjectReference Include="..\WPF_MES.Shared\WPF_MES.Shared.csproj" />
```

## 3. 使用主题资源

主程序 `App.xaml` 已经合并共享主题：

```xaml
<Application.Resources>
    <ResourceDictionary>
        <ResourceDictionary.MergedDictionaries>
            <ResourceDictionary Source="pack://application:,,,/WPF_MES.Shared;component/Themes/SharedStyles.xaml"/>
        </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
</Application.Resources>
```

模块或插件的局部 `ResourceDictionary` 也用同样的 pack URI：

```xaml
<UserControl.Resources>
    <ResourceDictionary>
        <ResourceDictionary.MergedDictionaries>
            <ResourceDictionary Source="pack://application:,,,/WPF_MES.Shared;component/Themes/SharedStyles.xaml"/>
        </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
</UserControl.Resources>
```

也支持代码合并：

```csharp
SharedThemeResources.ApplyToApplication();
// 或
SharedThemeResources.ApplyTo(resourceDictionary);
```

合并后即可使用：

```xaml
<Border Background="{StaticResource CardBackgroundBrush}"
        BorderBrush="{StaticResource CardBorderBrush}"
        BorderThickness="1"
        CornerRadius="4"/>

<Button Content="确定" Style="{StaticResource PrimaryButton}"/>
<Button Content="取消" Style="{StaticResource SecondaryButton}"/>
<Button Content="删除" Style="{StaticResource DangerButton}"/>

<DataGrid Style="{StaticResource DataGridStyle}"/>
<TabItem Style="{StaticResource FlatTabItem}"/>
```

常用样式键：

- 按钮：`PrimaryButton`、`SecondaryButton`、`DangerButton`、`SmallButtonStyle`
- 表格：`DataGridStyle`、`DataGridHeaderLabel`、`FlatTabItem`
- 文本：`CaptionLabel`、`ValueLabel`、`ValueLabelAccent`
- 卡片：`InfoCardHeaderStyle`、`SuccessCardHeaderStyle`、`SoftShadow`
- 区域边框：`CardBorderBrush`、`CardBorderThickness`（2px）、`CardCornerRadius`（8px）
- 转换器：`BoolToVisibility`、`InverseBool`、`Base64ToImage`、`ColorToHexConverter`

**约定**：不要在各模块重复定义同名样式覆盖共享样式；需要业务特化时使用新的样式键，并用 `BasedOn` 继承共享样式。

## 4. 切换明暗主题

颜色唯一来源是 `WPF_MES.Shared.Themes.ThemePalette.Current`。所有主题画刷都绑定到它，设置 `UseDark` 后 UI 自动刷新。

```csharp
using WPF_MES.Shared.Themes;

ThemeColors.UseDark = true;   // 暗色
ThemeColors.UseDark = false;  // 亮色
```

应用的主题偏好由主程序保存在 `config/settings.json`，在 `App.OnStartup` 中恢复，在 Shell 的主题按钮中切换并保存。

新增主题色时：

1. 在 `ThemeColors.cs` 添加属性和亮/暗颜色值
2. 把属性名加入 `ThemePropertyNames`
3. 在 `Colors.xaml` 添加对应 `SolidColorBrush`
4. XAML 中通过 `{StaticResource XxxBrush}` 使用

## 5. 主题化弹窗

不要直接使用系统 `MessageBox.Show`。统一使用：

```csharp
using WPF_MES.Shared;

var r = ThemedMessageBox.Show(
    "确定要删除吗？",
    "确认删除",
    MessageBoxButton.YesNo,
    MessageBoxImage.Question);

if (r != MessageBoxResult.Yes) return;
```

支持常用重载：

```csharp
ThemedMessageBox.Show("操作成功");
ThemedMessageBox.Show("操作成功", "提示");
ThemedMessageBox.Show("继续吗？", "确认", MessageBoxButton.OKCancel);
ThemedMessageBox.Show(message, caption, MessageBoxButton.YesNoCancel, MessageBoxImage.Warning);
```

弹窗使用 `ConfirmDialog`，自动应用当前主题、屏幕居中，不需要设置 Owner。

其他共享窗口也使用同一套主题资源：

### InputDialog

`InputDialog` 是单/多字段输入窗口：

- 卡片式背景、边框、阴影使用 `PageBackgroundBrush`、`CardBackgroundBrush`、`CardBorderBrush`、`SoftShadow`
- 字段标签使用 `TextPrimaryBrush`，提示语使用 `TextSecondaryBrush`
- 输入框沿用共享 `TextBox` 隐式样式
- “确定”使用 `PrimaryButton`，“取消”使用 `SecondaryButton`
- 支持单字段、多字段和只读字段；可设置统一提示语
- 确定后通过 `GetValues()` / `GetValue(key)` / `GetValueList()` 取值

```csharp
var fields = new[]
{
    new InputField("name", "名称", "默认值"),
    new InputField("desc", "描述", string.Empty),
};

var input = new InputDialog("编辑信息", "请填写以下内容：", fields)
{
    Owner = Application.Current.MainWindow,
};

if (input.ShowDialog() == true)
{
    string name = input.GetValue("name");
}
```

常用构造方式：

```csharp
new InputDialog("标题", "提示语", fields);
new InputDialog("标题", fields);
new InputDialog("标题", "名称", "默认值");   // 单字段快捷构造
```

### TextDetailDialog

`TextDetailDialog` 是只读文本详情窗口：

- 同样的主题卡片布局与阴影
- 内容区使用共享 `TextBox` 样式，只读、自动换行、带垂直滚动条
- “关闭”按钮使用 `SecondaryButton`
- 尺寸可调整

```csharp
var detail = new TextDetailDialog("详细内容", text)
{
    Owner = Application.Current.MainWindow,
};
detail.ShowDialog();
```

> 这两个窗口沿用 `WindowStartupLocation="CenterOwner"`。若调用方没有可靠的 Owner，可改为 `CenterScreen` 或不设置 Owner；不要再使用已关闭的 `LoginWindow` 作为 Owner。

## 6. 配置与路径

配置文件位于 EXE 目录下的 `config/`：

```csharp
var cfg = new JsonConfig<MySettings>("my.json");
cfg.Data.SomeValue = 123;
cfg.Save();
```

`JsonConfig<T>` 构造时自动加载，不存在时使用默认实例。常用路径：

```csharp
AppPaths.ConfigFile("settings.json");
AppPaths.LogFile("mes_20261215.log");
AppPaths.CacheFile("xxx.json");
```

## 7. 日志

```csharp
Logger.Init(args);   // 主程序启动时调用一次
Logger.Info("信息");
Logger.Warn("警告");
Logger.Error("错误");
Logger.Debug("调试");
Logger.Shutdown();   // 主程序退出时调用
```

默认写 `Logs/mes_<日期>.log`；带 `--console` 或 `-c` 启动时同时输出到控制台。

## 8. 其他共享能力

- `FileCache`：按文件和 key 缓存/读取/删除数据
- `CsvExporter`：CSV 导出
- `ConditionManager` / `ConditionItem`：通用查询条件管理
- `NetworkShareConnector`、`NetworkChatService`、`ShareFileService`：网络共享与聊天相关
- `CurrentUser`：当前用户状态

## 9. 修改约定

- 新增公共能力放在 Shared，而不是复制到各模块
- 主题颜色不要写死在 View 里，优先用主题画刷
- 弹窗统一走 `ThemedMessageBox`
- 修改主题资源后，检查亮色和暗色两种模式
- 发布包由主程序构建流程统一包含 Shared 的输出，不需要手工复制 DLL
