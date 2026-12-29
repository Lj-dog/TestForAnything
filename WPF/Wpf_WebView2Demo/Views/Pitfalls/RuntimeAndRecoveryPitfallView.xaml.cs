using System.Windows;
using System.Windows.Controls;
using Demo.Services;
using Microsoft.Web.WebView2.Core;

namespace Demo.Views.Pitfalls;

public partial class RuntimeAndRecoveryPitfallView : UserControl, IDisposable
{
    private bool _disposed;
    private readonly string _homeUrl = WebView2EnvironmentManager.GetVirtualAssetUrl("runtime-recovery.html");

    public RuntimeAndRecoveryPitfallView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;

        var (ok, versionOrErr) = WebView2EnvironmentManager.CheckRuntimeStatus();
        TxtRuntimeStatus.Text = ok
            ? $"✔ 本机已安装 WebView2 Runtime: {versionOrErr}"
            : $"✘ {versionOrErr}";
        TxtRuntimeStatus.Foreground = (System.Windows.Media.Brush)FindResource(ok ? "SuccessBrush" : "DangerBrush");
        Log($"[Runtime 检测] Available={ok}, Info={versionOrErr}");

        if (!ok) return;

        try
        {
            var env = await WebView2EnvironmentManager.GetSharedEnvironmentAsync();
            await Browser.EnsureCoreWebView2Async(env);
            if (_disposed) return;

            var core = Browser.CoreWebView2;
            WebView2EnvironmentManager.MapVirtualHost(core);
            core.ProcessFailed += Core_ProcessFailed;
            core.Navigate(_homeUrl);
            Log("已挂载 CoreWebView2.ProcessFailed 守护监听。");
        }
        catch (Exception ex)
        {
            Log($"初始化异常: {ex.Message}");
        }
    }

    private async void Core_ProcessFailed(object? sender, CoreWebView2ProcessFailedEventArgs e)
    {
        var detail = $"Kind={e.ProcessFailedKind}, Reason={e.Reason}, ExitCode={e.ExitCode}";
        Log($"[ProcessFailed 触发] {detail}");

        if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.RenderProcessExited ||
            e.ProcessFailedKind == CoreWebView2ProcessFailedKind.RenderProcessUnresponsive)
        {
            TxtCrashDetail.Text = $"{detail}（{(ChkAutoRecover.IsChecked == true ? "1.5 秒后自动恢复..." : "已暂停自动恢复，请手动点击恢复")}）";
            // 隐藏标准 WebView2 避免空域挡住 WPF 崩溃提示遮罩
            Browser.Visibility = Visibility.Collapsed;
            CrashOverlay.Visibility = Visibility.Visible;

            if (ChkAutoRecover.IsChecked == true)
            {
                await Task.Delay(1500);
                if (_disposed) return;
                RecoverPage();
            }
        }
        else if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.BrowserProcessExited)
        {
            // Browser 主进程崩溃时当前 CoreWebView2 已失效，需释放并重建整个 WebView2 控件
            TxtCrashDetail.Text = $"{detail}（Browser 主进程退出，需重建 WebView2 控件实例）";
            Browser.Visibility = Visibility.Collapsed;
            CrashOverlay.Visibility = Visibility.Visible;
        }
    }

    private void RecoverPage()
    {
        CrashOverlay.Visibility = Visibility.Collapsed;
        Browser.Visibility = Visibility.Visible;
        Browser.CoreWebView2?.Navigate(_homeUrl);
        Log($"[自动恢复完成] 已重新导航至 {_homeUrl}");
    }

    private void BtnCrash_Click(object sender, RoutedEventArgs e)
    {
        if (Browser.CoreWebView2 == null) return;
        Log("正在导航至 edge://crash 主动触发渲染进程崩溃...");
        Browser.CoreWebView2.Navigate("edge://crash");
    }

    private void BtnManualRecover_Click(object sender, RoutedEventArgs e) => RecoverPage();

    private void Log(string msg)
    {
        TxtLog.Text = $"[{DateTime.Now:HH:mm:ss}] {msg}\n{TxtLog.Text}";
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (Browser.CoreWebView2 != null)
        {
            Browser.CoreWebView2.ProcessFailed -= Core_ProcessFailed;
        }
        Browser.Dispose();
    }
}
