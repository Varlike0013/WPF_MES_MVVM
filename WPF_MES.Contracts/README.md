# WPF_MES.Contracts 扩展契约

本程序集定义主程序与所有模块/功能插件之间的公共契约。其他项目只需引用本程序集，不需要引用主程序。

提供两种扩展方式：

| 方式 | 接口 | 目录 | DLL 命名 | 适用场景 |
| --- | --- | --- | --- | --- |
| 完整模块 | `IModule` | `Modules/` | `WPF_MES.Module.*.dll` | 自带登录逻辑和整套菜单 |
| 功能插件 | `IFeatureModule` | `Features/` 及其子目录 | `WPF_MES.Feature.*.dll` | 只挂一个页面到指定菜单路径 |

---

## 1. 功能插件（IFeatureModule）

### 1.1 什么是“合规 DLL”

同时满足以下四条才会被加载：

1. 插件清单 DLL（`WPF_MES.Feature.*.dll`）放在主程序 EXE 目录下的 `Features/` **顶层**，私有依赖放在同名子目录（例如 `Features/CodeMaker/`）；加载器只扫描顶层一层；
2. 文件名以 `WPF_MES.Feature.` 开头，例如 `WPF_MES.Feature.AAA.dll`；
3. 程序集内存在实现 `IFeatureModule` 的具体类型；
4. 该类型有公共无参构造函数。

不满足前缀的 DLL 会被直接忽略。一个 DLL 里可以放多个插件类型。

### 1.2 最小实现

```csharp
using System.Windows.Controls;
using WPF_MES.Contracts;

public class AaaFeature : IFeatureModule
{
    public string MenuPath => "P02报表管理/管理/AAA";

    public UserControl CreateView() => new AaaView();
}
```

项目要求：`net10.0-windows`、`UseWPF=true`，引用 `WPF_MES.Contracts`。

```xml
<PropertyGroup>
  <TargetFramework>net10.0-windows</TargetFramework>
  <UseWPF>true</UseWPF>
  <ImplicitUsings>enable</ImplicitUsings>
</PropertyGroup>
<ItemGroup>
  <ProjectReference Include="..\WPF_MES.Contracts\WPF_MES.Contracts.csproj" />
</ItemGroup>
```

### 1.3 MenuPath 规则

- 用 `/` 或 `\` 分隔，例如 `P02报表管理/管理/AAA`；
- 最后一段是叶子节点标题，前面的段落是分组；分组不存在时自动创建；
- 空段和首尾空格会被忽略；
- 路径示例：`P01系统基础信息/工作站/新页面`、`P02报表管理/管理/AAA`。

### 1.4 相同路径不覆盖

- 若目标路径下已存在同名节点（无论来自模块菜单还是另一个插件），新插件会被**跳过，不覆盖**；
- 插件之间按 DLL 文件名字母顺序加载，先到先得；
- 被跳过的插件会在主程序日志中记录：`[FEATURE] 跳过已存在或非法菜单路径：...`。

### 1.5 菜单合并顺序

1. `IModule.GetMenuItems()` 返回的模块菜单；
2. `GlobalMenuProvider.AttachTo()` 追加的主程序全局菜单；
3. `IFeatureModule` 按 `MenuPath` 逐个插入。

---

## 2. 完整模块（IModule）

```csharp
public class XxxModule : IModule
{
    public string ModuleKey => "XXX";
    public string DisplayName => "XXX 制造执行系统";
    public IAuthService CreateAuthService() => new XxxAuthService();
    public UserControl? CreateMainView(string userName) => null;
    public IEnumerable<ModuleMenuNode> GetMenuItems() => ...;
}
```

- `IAuthService` 由模块自行实现登录校验（可连自己的数据库）；
- 需要独立窗口而不是 Shell 菜单时，再实现 `IStandaloneWindowModule`；
- `ViewFactory` 为 `null` 的叶子节点点击后只提示“尚未实现”，不会打开页面；
- 模块 DLL 放在 `Modules/`，命名 `WPF_MES.Module.*.dll`，由主程序反射加载。

---

## 3. 注意事项

1. **叶子标题要唯一**：主程序按标题缓存已打开的页面和页签，不同路径下同名叶子会共用缓存。
2. **CreateView 返回新实例**：宿主会缓存结果，不要返回单例或共享控件。
3. **不要在构造函数里做耗时/阻塞操作**：插件在登录后的 UI 线程上实例化，卡顿会直接影响界面。
4. **依赖处理**：每个插件使用独立 `AssemblyLoadContext`，依赖依次从 `Features/` 顶层和 `Features/<插件短名>/` 子目录解析；宿主已加载的同名程序集（`WPF_MES.Contracts.dll`、`WPF_MES.Shared.dll` 等）优先使用宿主版本，避免类型身份冲突。不要把宿主程序集复制进插件目录。
5. **不要提交账号密码**：登录凭据、数据库密码不要写进 DLL 或随插件提交的配置文件。
6. **DLL 属于运行产物**：`Features/`、`Modules/` 下的 DLL/PDB 不提交 Git，由构建或部署流程提供。
7. **加载失败不中断主程序**：单个 DLL 加载异常只写日志并跳过，其他插件照常加载。
8. **.NET 版本对齐**：插件与目标主程序保持相同目标框架（`net10.0-windows`）。
