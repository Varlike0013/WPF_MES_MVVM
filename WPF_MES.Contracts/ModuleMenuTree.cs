using System.Windows.Controls;

namespace WPF_MES.Contracts;

/// <summary>
/// 菜单树路径工具：按 "分组/分组/叶子" 路径插入菜单节点。
/// 同名路径已存在时不覆盖，直接返回 false。
/// </summary>
public static class ModuleMenuTree
{
    /// <summary>
    /// 在菜单树中插入一个叶子节点。
    /// </summary>
    /// <param name="roots">菜单根节点集合</param>
    /// <param name="menuPath">菜单路径，例如 "P02报表管理/管理/AAA"</param>
    /// <param name="viewFactory">叶子节点的页面工厂</param>
    /// <returns>true = 已插入；false = 路径非法或已存在（未覆盖）</returns>
    public static bool TryAdd(
        IList<ModuleMenuNode> roots,
        string menuPath,
        Func<UserControl> viewFactory)
    {
        if (roots is null || string.IsNullOrWhiteSpace(menuPath) || viewFactory is null)
            return false;

        var segments = menuPath
            .Replace('\\', '/')
            .Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim())
            .Where(s => s.Length > 0)
            .ToArray();

        if (segments.Length == 0) return false;

        IList<ModuleMenuNode> current = roots;
        var prefix = string.Empty;

        for (var i = 0; i < segments.Length; i++)
        {
            var segment = segments[i];
            prefix = string.IsNullOrEmpty(prefix) ? segment : prefix + "/" + segment;
            var isLeaf = i == segments.Length - 1;

            var existing = FindChild(current, segment, prefix);
            if (existing is not null)
            {
                // 路径已存在：不覆盖；叶子也不能继续作为分组使用
                if (isLeaf || existing.ViewFactory is not null) return false;
                current = existing.Children;
                continue;
            }

            if (isLeaf)
            {
                current.Add(new ModuleMenuNode
                {
                    Title = segment,
                    Path = prefix,
                    ViewFactory = viewFactory
                });
                return true;
            }

            var group = new ModuleMenuNode { Title = segment, Path = prefix };
            current.Add(group);
            current = group.Children;
        }

        return false;
    }

    /// <summary>
    /// 按完整路径或标题查找直接子节点。
    /// 模块自身菜单没有 Path，按 Title 匹配；插件节点按 Path 精确匹配。
    /// </summary>
    private static ModuleMenuNode? FindChild(
        IEnumerable<ModuleMenuNode> nodes,
        string title,
        string path)
        => nodes.FirstOrDefault(n =>
            (!string.IsNullOrEmpty(n.Path) &&
             string.Equals(n.Path, path, StringComparison.OrdinalIgnoreCase)) ||
            string.Equals(n.Title, title, StringComparison.OrdinalIgnoreCase));
}
