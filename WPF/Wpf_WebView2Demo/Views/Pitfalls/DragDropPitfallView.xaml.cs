using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Demo.Services;
using Microsoft.Web.WebView2.Core;

namespace Demo.Views.Pitfalls;

public partial class DragDropPitfallView : UserControl, IDisposable
{
    private bool _disposed;
    private readonly string _dragUrl = WebView2EnvironmentManager.GetVirtualAssetUrl("drag-drop.html");

    public DragDropPitfallView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        try
        {
            var env = await WebView2EnvironmentManager.GetSharedEnvironmentAsync();
            await Browser.EnsureCoreWebView2Async(env);
            if (_disposed) return;

            var core = Browser.CoreWebView2;
            WebView2EnvironmentManager.MapVirtualHost(core);
            core.WebMessageReceived += Core_WebMessageReceived;
            core.NavigationCompleted += Core_NavigationCompleted;

            Browser.AllowExternalDrop = true;
            core.Navigate(_dragUrl);
            Log("已就绪：点击「生成示例文件并打开目录」，将任意文件拖入上方蓝色区域测试。");
        }
        catch (Exception ex)
        {
            Log($"初始化异常: {ex.Message}");
        }
    }

    private async void Core_NavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
    {
        await SyncFrontendModeAsync();
    }

    private async void DropMode_Checked(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || Browser.CoreWebView2 == null) return;
        await SyncFrontendModeAsync();
    }

    private async Task SyncFrontendModeAsync()
    {
        if (Browser.CoreWebView2 == null) return;

        if (RbDisableDrop.IsChecked == true)
        {
            Browser.AllowExternalDrop = false;
            await Browser.CoreWebView2.ExecuteScriptAsync("window.setDragInterceptMode && window.setDragInterceptMode('disable')");
            Log("[解法 A] 已设置 Browser.AllowExternalDrop = false，现在外部文件无法拖入 WebView2。");
            return;
        }

        Browser.AllowExternalDrop = true;
        var mode = RbSmartDrop.IsChecked == true ? "smart" : "pitfall";
        await Browser.CoreWebView2.ExecuteScriptAsync($"window.setDragInterceptMode && window.setDragInterceptMode('{mode}')");
        Log(mode == "smart"
            ? "[推荐解法] 前端 preventDefault + postMessageWithAdditionalObjects -> C# 直接读取 CoreWebView2File.Path！"
            : "[坑复现] 前端未拦截 drop 默认行为！现在拖入 TXT/图片会直接导航打开文件并覆盖本页（可点右上角「回到拖拽测试页」恢复）。");
    }

    private void Core_WebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        Log($"[C# 收到拖拽消息] Json={e.WebMessageAsJson}, AdditionalObjects 数量={e.AdditionalObjects?.Count ?? 0}");

        if (e.AdditionalObjects == null || e.AdditionalObjects.Count == 0) return;

        foreach (var obj in e.AdditionalObjects)
        {
            if (obj is CoreWebView2File file)
            {
                var info = File.Exists(file.Path) ? new FileInfo(file.Path) : null;
                var sizeText = info != null ? $"{info.Length:N0} bytes" : "目录或不可读取";
                Log($"  ✔ [突破浏览器沙箱拿到真实路径] Path = {file.Path} ({sizeText})");
            }
        }
    }

    private void BtnCreateSampleFile_Click(object sender, RoutedEventArgs e)
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "WebView2Demo_WPF",
            "DragSamples");
        Directory.CreateDirectory(dir);
        var samplePath = Path.Combine(dir, "drag-test-sample.txt");
        File.WriteAllText(samplePath, $"WebView2 拖拽测试文件\r\n生成时间：{DateTime.Now:yyyy-MM-dd HH:mm:ss}\r\n把它拖进 WebView2 窗口试试！");
        Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{samplePath}\"") { UseShellExecute = true });
        Log($"已生成示例文件并打开资源管理器: {samplePath}");
    }

    private void BtnResetPage_Click(object sender, RoutedEventArgs e)
    {
        Browser.CoreWebView2?.Navigate(_dragUrl);
    }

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
            Browser.CoreWebView2.WebMessageReceived -= Core_WebMessageReceived;
            Browser.CoreWebView2.NavigationCompleted -= Core_NavigationCompleted;
        }
        Browser.Dispose();
    }
}
