using System.IO;
using System.Reflection;
using System.Runtime.Loader;

namespace WPF_MES.Contracts;

/// <summary>
/// 加载主程序 Features 目录下的功能插件。
/// 顶层只放插件清单 DLL（WPF_MES.Feature.*.dll），私有依赖放在同名子目录。
/// </summary>
public static class FeatureModuleLoader
{
    /// <summary>插件根目录名（相对主程序 EXE 目录），可在加载前修改</summary>
    public static string FolderName { get; set; } = "Features";

    /// <summary>插件 DLL 文件名前缀</summary>
    public const string FilePrefix = "WPF_MES.Feature.";

    /// <summary>插件根目录的完整路径</summary>
    public static string FolderPath => Path.Combine(AppContext.BaseDirectory, FolderName);

    /// <summary>
    /// 加载顶层所有合规插件。只扫描一层目录，不递归。
    /// 没有插件目录不算错误。
    /// </summary>
    public static IReadOnlyList<IFeatureModule> LoadAll(out List<string> errors)
    {
        errors = new List<string>();
        var features = new List<IFeatureModule>();

        var dir = FolderPath;
        if (!Directory.Exists(dir)) return features;

        foreach (var dll in Directory.GetFiles(dir, FilePrefix + "*.dll"))
        {
            try
            {
                var simpleName = Path.GetFileNameWithoutExtension(dll);
                var shortName = simpleName.StartsWith(FilePrefix, StringComparison.OrdinalIgnoreCase)
                    ? simpleName[FilePrefix.Length..]
                    : simpleName;

                // 插件 DLL 在顶层，私有依赖在 Features/<短名>/ 子目录
                var payloadDir = Path.Combine(dir, shortName);
                var context = new PluginLoadContext(
                    new[] { dir, payloadDir },
                    $"Feature-{simpleName}");

                var asm = context.LoadFromAssemblyPath(dll);
                var types = asm.GetTypes()
                    .Where(t => typeof(IFeatureModule).IsAssignableFrom(t)
                                && !t.IsInterface
                                && !t.IsAbstract);

                foreach (var type in types)
                {
                    if (Activator.CreateInstance(type) is IFeatureModule feature)
                        features.Add(feature);
                }
            }
            catch (ReflectionTypeLoadException ex)
            {
                var detail = string.Join("; ", ex.LoaderExceptions
                    .Where(e => e is not null)
                    .Select(e => e!.Message));
                errors.Add($"{Path.GetFileName(dll)} 加载失败：{detail}");
            }
            catch (Exception ex)
            {
                errors.Add($"{Path.GetFileName(dll)} 加载失败：{ex.Message}");
            }
        }

        return features;
    }

    /// <summary>
    /// 每个插件一个加载上下文：
    /// - 宿主已加载的程序集（Contracts / Shared 等）直接用宿主版本，保证类型身份一致；
    /// - 其余依赖依次从插件根目录、同名子目录解析，插件之间互不干扰。
    /// </summary>
    private sealed class PluginLoadContext : AssemblyLoadContext
    {
        private readonly string[] _probeDirs;

        public PluginLoadContext(string[] probeDirs, string name) : base(name, isCollectible: false)
        {
            _probeDirs = probeDirs;
        }

        protected override Assembly? Load(AssemblyName assemblyName)
        {
            if (string.IsNullOrWhiteSpace(assemblyName.Name)) return null;

            var existing = Default.Assemblies.FirstOrDefault(a =>
                string.Equals(a.GetName().Name, assemblyName.Name, StringComparison.OrdinalIgnoreCase));
            if (existing is not null) return existing;

            foreach (var dir in _probeDirs)
            {
                var path = Path.Combine(dir, assemblyName.Name + ".dll");
                if (File.Exists(path)) return LoadFromAssemblyPath(path);
            }

            return null;
        }
    }
}
