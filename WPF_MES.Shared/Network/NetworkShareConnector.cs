using System.IO;
using System.Runtime.InteropServices;

namespace WPF_MES.Shared.Network;

/// <summary>
/// 访问需要凭据的 UNC 网络共享。
/// </summary>
public static class NetworkShareConnector
{
    private const int ResourceTypeDisk = 0x1;
    private const int ConnectTemporary = 0x00000004;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private sealed class NetResource
    {
        public int dwScope;
        public int dwType = ResourceTypeDisk;
        public int dwDisplayType;
        public int dwUsage;
        public string? lpLocalName;
        public string? lpRemoteName;
        public string? lpComment;
        public string? lpProvider;
    }

    [DllImport("mpr.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int WNetAddConnection2(
        ref NetResource netResource,
        string? password,
        string? username,
        int flags);

    [DllImport("mpr.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int WNetCancelConnection2(string name, int flags, bool force);

    public static (bool ok, string message) Connect(
        string uncRoot,
        string? user,
        string? password,
        bool temporary = false)
    {
        if (string.IsNullOrWhiteSpace(uncRoot)) return (false, "UNC 路径为空");

        try
        {
            if (Directory.Exists(uncRoot)) return (true, "已可直接访问");
        }
        catch { /* ignore */ }

        try
        {
            var resource = new NetResource { lpRemoteName = uncRoot.TrimEnd('\\') };
            var flags = temporary ? ConnectTemporary : 0;
            var result = WNetAddConnection2(ref resource, password ?? "", user ?? "", flags);

            if (result == 0) return (true, "连接成功");

            if (result == 1219)
            {
                WNetCancelConnection2(resource.lpRemoteName!, 0, true);
                result = WNetAddConnection2(ref resource, password ?? "", user ?? "", flags);
                if (result == 0) return (true, "连接成功（已替换原连接）");
            }

            return (false, TranslateError(result));
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    public static void Disconnect(string uncRoot)
    {
        try { WNetCancelConnection2(uncRoot.TrimEnd('\\'), 0, true); }
        catch { /* ignore */ }
    }

    private static string TranslateError(int code) => code switch
    {
        5 => "拒绝访问：用户名或密码错误",
        53 => "找不到网络路径",
        67 => "找不到网络名",
        85 => "本地设备名已在使用",
        1219 => "同名连接冲突（可能已用其他账号连接）",
        1326 => "登录失败：用户名或密码错误",
        1327 => "账号限制：空密码账号不能登录",
        1909 => "账号已被锁定",
        _ => $"未知错误（代码 {code}）"
    };
}
