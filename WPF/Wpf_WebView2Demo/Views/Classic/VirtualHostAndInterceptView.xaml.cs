using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Demo.Services;
using Microsoft.Web.WebView2.Core;

namespace Demo.Views.Classic;

public partial class VirtualHostAndInterceptView : UserControl, IDisposable
{
    private bool _disposed;
    private CoreWebView2Environment? _env;

    public VirtualHostAndInterceptView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        try
        {
            _env = await WebView2EnvironmentManager.GetSharedEnvironmentAsync();
            await Browser.EnsureCoreWebView2Async(_env);
            if (_disposed) return;

            var core = Browser.CoreWebView2;

            // 核心 1：把本地 WebAssets 目录映射到 https://appassets.example/
            WebView2EnvironmentManager.MapVirtualHost(core);

            // 核心 2：精确声明需要拦截的 URL 过滤规则（范围越小性能越好，避免对所有图片/字体加不必要的同步回调）
            core.AddWebResourceRequestedFilter("https://appassets.example/*", CoreWebView2WebResourceContext.All);
            core.WebResourceRequested += Core_WebResourceRequested;

            var url = WebView2EnvironmentManager.GetVirtualAssetUrl("spa-app.html");
            core.Navigate(url);
            Log($"已映射虚拟主机 https://{WebView2EnvironmentManager.VirtualHostName}/ -> {WebView2EnvironmentManager.GetWebAssetsFolder()}");
        }
        catch (Exception ex)
        {
            Log($"初始化异常: {ex.Message}");
        }
    }

    private void Core_WebResourceRequested(object? sender, CoreWebView2WebResourceRequestedEventArgs e)
    {
        if (_env == null) return;
        var uri = e.Request.Uri;

        if (ChkInjectHeader.IsChecked == true)
        {
            e.Request.Headers.SetHeader("X-WPF-Client", "WebView2Demo/1.0");
        }

        // 1. 虚拟 API 响应（无需启动 Kestrel/HttpListener 占用本机端口）
        if (ChkInterceptApi.IsChecked == true && uri.Contains("/api/system-info", StringComparison.OrdinalIgnoreCase))
        {
            var fromFrontend = e.Request.Headers.Contains("X-From-Frontend")
                ? e.Request.Headers.GetHeader("X-From-Frontend")
                : "(none)";
            var injected = e.Request.Headers.Contains("X-WPF-Client")
                ? e.Request.Headers.GetHeader("X-WPF-Client")
                : "(none)";

            var payload = JsonSerializer.Serialize(new
            {
                source = "C# WebResourceRequested 内存响应",
                machine = Environment.MachineName,
                processId = Environment.ProcessId,
                workingSetMb = Math.Round(Environment.WorkingSet / 1024d / 1024d, 1),
                receivedFrontendHeader = fromFrontend,
                injectedWpfHeader = injected,
                serverTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
            }, new JsonSerializerOptions { WriteIndented = true });

            var stream = new MemoryStream(Encoding.UTF8.GetBytes(payload));
            e.Response = _env.CreateWebResourceResponse(
                stream,
                200,
                "OK",
                "Content-Type: application/json; charset=utf-8\r\nX-Handled-By: WPF-CSharp-Interceptor");

            Log($"[拦截并返回 200 JSON] {uri}");
            return;
        }

        // 2. 拦截受保护路径
        if (ChkBlockSecret.IsChecked == true && uri.Contains("/blocked/", StringComparison.OrdinalIgnoreCase))
        {
            var body = Encoding.UTF8.GetBytes("{\"error\":\"Access denied by WPF WebResourceRequested policy\"}");
            e.Response = _env.CreateWebResourceResponse(
                new MemoryStream(body),
                403,
                "Forbidden",
                "Content-Type: application/json; charset=utf-8");

            Log($"[策略拦截 403] {uri}");
            return;
        }

        Log($"[放行资源] {e.Request.Method} {uri}");
    }

    private void BtnReload_Click(object sender, RoutedEventArgs e) => Browser.Reload();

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
            Browser.CoreWebView2.WebResourceRequested -= Core_WebResourceRequested;
        }
        Browser.Dispose();
    }
}
