using System.IO;
using System.Windows;
using System.Windows.Controls;
using Demo.Services;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace Demo.Views.Pitfalls;

public partial class EnvironmentInitPitfallView : UserControl, IDisposable
{
    private bool _disposed;
    private WebView2? _goodWebView;

    public EnvironmentInitPitfallView()
    {
        InitializeComponent();
        Log($"当前应用规范 UserDataFolder = {WebView2EnvironmentManager.UserDataFolder}");
    }

    private async void BtnPitfallPermission_Click(object sender, RoutedEventArgs e)
    {
        var readOnlyPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "WebView2Demo_ReadOnlyTest_NotWritable");

        Log($"[复现坑 A] 尝试将 UserDataFolder 指向受保护目录: {readOnlyPath}");
        try
        {
            var env = await CoreWebView2Environment.CreateAsync(null, readOnlyPath);
            // 仅在以管理员身份运行本程序时才会走到这里
            Log($"提示：当前进程疑似以管理员权限运行，因此允许写入 Program Files（BrowserVersion={env.BrowserVersionString}）。普通用户安装到 Program Files 后必定抛出 UnauthorizedAccessException！");
        }
        catch (Exception ex)
        {
            Log($"[成功复现坑 A] 捕获异常: {ex.GetType().Name} (HResult=0x{ex.HResult:X8})\n  详情: {ex.Message}\n  解法: 始终把 UserDataFolder 显式指向 %LocalAppData%\\<AppName>\\WebView2Data！");
        }
    }

    private async void BtnPitfallEnvMismatch_Click(object sender, RoutedEventArgs e)
    {
        Log("[复现坑 B] 先确保全局单例 Environment(Language=zh-CN) 运行，再用同一 UserDataFolder + 不同参数(Language=en-US) 创建第二个实例...");
        WebView2? tempWv = null;
        try
        {
            // 先确保共享环境已初始化
            await EnsureGoodWebViewAsync();

            var conflictingOptions = new CoreWebView2EnvironmentOptions
            {
                Language = "en-US",
                AdditionalBrowserArguments = "--disable-features=msWebOOUI"
            };
            var conflictingEnv = await CoreWebView2Environment.CreateAsync(
                null,
                WebView2EnvironmentManager.UserDataFolder,
                conflictingOptions);

            tempWv = new WebView2();
            DemoHost.Children.Add(tempWv);
            await tempWv.EnsureCoreWebView2Async(conflictingEnv);
            Log("未触发异常（可能此前尚未启动任何同目录实例）。");
        }
        catch (Exception ex)
        {
            Log($"[成功复现坑 B] 捕获异常: {ex.GetType().Name} (HResult=0x{ex.HResult:X8})\n  详情: {ex.Message}\n  解法: 全进程通过 Lazy<Task<CoreWebView2Environment>> 共享唯一 Environment，或为不同参数分配不同的 UserDataFolder。");
        }
        finally
        {
            if (tempWv != null)
            {
                DemoHost.Children.Remove(tempWv);
                tempWv.Dispose();
            }
        }
    }

    private async void BtnPitfallSourceRace_Click(object sender, RoutedEventArgs e)
    {
        Log("[复现坑 C] 模拟在 XAML 设置 Source 后，又在代码里调用 EnsureCoreWebView2Async(customEnv)...");
        WebView2? tempWv = null;
        try
        {
            var sharedEnv = await WebView2EnvironmentManager.GetSharedEnvironmentAsync();
            tempWv = new WebView2();
            DemoHost.Children.Add(tempWv);

            // 坑：直接给 Source 赋值会立即使用“默认环境”启动隐式初始化！
            tempWv.Source = new Uri("about:blank");

            // 紧接着又传入自定义 sharedEnv -> 必抛 InvalidOperationException！
            await tempWv.EnsureCoreWebView2Async(sharedEnv);
            Log("意外通过。");
        }
        catch (Exception ex)
        {
            Log($"[成功复现坑 C] 捕获异常: {ex.GetType().Name}\n  详情: {ex.Message}\n  解法: 严禁在 XAML 直接写 Source；应先 await EnsureCoreWebView2Async(sharedEnv)，完成后再调 CoreWebView2.Navigate(...)！");
        }
        finally
        {
            if (tempWv != null)
            {
                DemoHost.Children.Remove(tempWv);
                tempWv.Dispose();
            }
        }
    }

    private async void BtnBestPractice_Click(object sender, RoutedEventArgs e)
    {
        await EnsureGoodWebViewAsync();
    }

    private async Task EnsureGoodWebViewAsync()
    {
        if (_disposed) return;
        if (_goodWebView != null)
        {
            _goodWebView.CoreWebView2?.Reload();
            Log("[最佳实践] 已有复用共享 Environment 的实例，已刷新页面。");
            return;
        }

        var env = await WebView2EnvironmentManager.GetSharedEnvironmentAsync();
        _goodWebView = new WebView2();
        TxtHostHint.Visibility = Visibility.Collapsed;
        DemoHost.Children.Add(_goodWebView);

        await _goodWebView.EnsureCoreWebView2Async(env);
        if (_disposed) return;

        WebView2EnvironmentManager.MapVirtualHost(_goodWebView.CoreWebView2);
        _goodWebView.CoreWebView2.NavigateToString($"""
            <!DOCTYPE html><html lang='zh-CN'><body style='font-family:Segoe UI,Microsoft YaHei UI;padding:18px;background:#ecfdf5;color:#065f46;'>
            <h3 style='margin-top:0;'>✔ 规范初始化成功</h3>
            <p>BrowserProcessId: <b>{_goodWebView.CoreWebView2.BrowserProcessId}</b></p>
            <p>UserDataFolder: <code>{WebView2EnvironmentManager.UserDataFolder}</code></p>
            <p>所有页面共享同一份 <code>CoreWebView2Environment</code>，零权限报错、零参数冲突、零竞态异常。</p>
            </body></html>
            """);
        Log($"[最佳实践] 成功复用全局共享 Environment (BrowserProcessId={_goodWebView.CoreWebView2.BrowserProcessId})。");
    }

    private void BtnClear_Click(object sender, RoutedEventArgs e) => TxtLog.Clear();

    private void Log(string msg)
    {
        TxtLog.Text = $"[{DateTime.Now:HH:mm:ss}] {msg}\n{TxtLog.Text}";
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _goodWebView?.Dispose();
    }
}
