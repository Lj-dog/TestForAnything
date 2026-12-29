using System.Diagnostics;
using System.IO;
using Microsoft.Web.WebView2.Core;

namespace Demo.Services;

/// <summary>
/// 统一管理 WebView2 环境（UserDataFolder、全局单例 CoreWebView2Environment、虚拟主机路径及 Runtime 检测）。
/// 生产环境建议始终通过此方式统一创建与复用 Environment，避免权限冲突与环境参数不一致异常。
/// </summary>
public static class WebView2EnvironmentManager
{
    public const string VirtualHostName = "appassets.example";

    public static string UserDataFolder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "WebView2Demo_WPF",
        "UserData");

    private static readonly Lazy<Task<CoreWebView2Environment>> SharedEnvironmentLazy =
        new(CreateSharedEnvironmentAsync, LazyThreadSafetyMode.ExecutionAndPublication);

    private static Task<CoreWebView2Environment> CreateSharedEnvironmentAsync()
    {
        Directory.CreateDirectory(UserDataFolder);
        var options = new CoreWebView2EnvironmentOptions
        {
            Language = "zh-CN"
        };
        return CoreWebView2Environment.CreateAsync(
            browserExecutableFolder: null,
            userDataFolder: UserDataFolder,
            options: options);
    }

    public static Task<CoreWebView2Environment> GetSharedEnvironmentAsync() => SharedEnvironmentLazy.Value;

    public static string GetWebAssetsFolder()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "WebAssets");
        Directory.CreateDirectory(path);
        return path;
    }

    public static string GetVirtualAssetUrl(string relativePath)
    {
        return $"https://{VirtualHostName}/{relativePath.TrimStart('/')}";
    }

    public static void MapVirtualHost(CoreWebView2 coreWebView2)
    {
        coreWebView2.SetVirtualHostNameToFolderMapping(
            VirtualHostName,
            GetWebAssetsFolder(),
            CoreWebView2HostResourceAccessKind.Allow);
    }

    public static (bool IsAvailable, string VersionOrError) CheckRuntimeStatus()
    {
        try
        {
            var version = CoreWebView2Environment.GetAvailableBrowserVersionString();
            return (!string.IsNullOrWhiteSpace(version), version ?? "未知版本");
        }
        catch (WebView2RuntimeNotFoundException ex)
        {
            return (false, $"未检测到 WebView2 Runtime: {ex.Message}");
        }
        catch (Exception ex)
        {
            return (false, $"检测失败: {ex.Message}");
        }
    }

    public static int GetWebView2ProcessCount()
    {
        try
        {
            return Process.GetProcessesByName("msedgewebview2").Length;
        }
        catch
        {
            return 0;
        }
    }
}
