using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Demo.Models;
using Demo.Services;
using Microsoft.Web.WebView2.Core;

namespace Demo.Views.Classic;

public partial class JsInteropView : UserControl, IDisposable
{
    private bool _disposed;
    private HostBridgeObject? _bridgeObject;

    public JsInteropView()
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

            // 方式 2：订阅异步消息总线
            core.WebMessageReceived += Core_WebMessageReceived;

            // 方式 3：注入 COM 可见宿主对象到 window.chrome.webview.hostObjects.desktopBridge
            _bridgeObject = new HostBridgeObject(msg => Dispatcher.InvokeAsync(() => Log(msg)));
            core.AddHostObjectToScript("desktopBridge", _bridgeObject);

            core.Navigate(WebView2EnvironmentManager.GetVirtualAssetUrl("interop.html"));
            Log("已注入 desktopBridge 宿主对象并监听 WebMessageReceived。");
        }
        catch (Exception ex)
        {
            Log($"初始化异常: {ex.Message}");
        }
    }

    private void Core_WebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        // 注意：若前端传的是 JS 对象，应使用 WebMessageAsJson；若传纯字符串，可使用 TryGetWebMessageAsString()
        Log($"[Web -> WPF WebMessageReceived] {e.WebMessageAsJson}");
    }

    private async void BtnExecScript_Click(object sender, RoutedEventArgs e)
    {
        if (Browser.CoreWebView2 == null) return;
        var arg = JsonSerializer.Serialize(TxtPayload.Text);
        // ExecuteScriptAsync 永远返回 JSON 编码的字符串，即使是普通 string 也会带双引号，需要反序列化
        var rawJson = await Browser.CoreWebView2.ExecuteScriptAsync($"window.demoCalcFromWpf({arg}, 21)");
        Log($"[ExecuteScriptAsync 返回 JSON] {rawJson}");
    }

    private void BtnPostMessage_Click(object sender, RoutedEventArgs e)
    {
        if (Browser.CoreWebView2 == null) return;
        var json = JsonSerializer.Serialize(new
        {
            type = "wpf-notify",
            payload = TxtPayload.Text,
            serverTime = DateTime.Now.ToString("HH:mm:ss")
        });
        Browser.CoreWebView2.PostWebMessageAsJson(json);
        Log($"[WPF -> Web PostWebMessageAsJson] {json}");
    }

    private void BtnClearLog_Click(object sender, RoutedEventArgs e) => TxtLog.Clear();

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
            Browser.CoreWebView2.RemoveHostObjectFromScript("desktopBridge");
        }
        Browser.Dispose();
    }
}
