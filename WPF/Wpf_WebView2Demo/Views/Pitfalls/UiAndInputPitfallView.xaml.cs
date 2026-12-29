using System.Drawing;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Demo.Services;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace Demo.Views.Pitfalls;

public partial class UiAndInputPitfallView : UserControl, IDisposable
{
    private bool _disposed;
    private WebView2? _browser;

    public UiAndInputPitfallView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        await RecreateWebViewAsync();
    }

    private async void BtnRecreate_Click(object sender, RoutedEventArgs e)
    {
        await RecreateWebViewAsync();
    }

    private async Task RecreateWebViewAsync()
    {
        if (_disposed) return;

        DisposeCurrentBrowser();

        var useDarkFix = ChkDarkBg.IsChecked == true;
        var wv = new WebView2
        {
            // 核心修复：未设置时默认为白色，深色界面下初始化必闪刺眼白框
            DefaultBackgroundColor = useDarkFix ? Color.FromArgb(255, 15, 23, 42) : Color.White
        };
        wv.PreviewKeyDown += WebView_PreviewKeyDown;

        _browser = wv;
        DarkHostGrid.Children.Add(wv);

        Log(useDarkFix
            ? "[防白屏开启] DefaultBackgroundColor = #0F172A，观察重建过程平滑无白屏。"
            : "[坑复现] DefaultBackgroundColor = White，深色容器内初始化瞬间出现刺眼白屏！");

        try
        {
            var env = await WebView2EnvironmentManager.GetSharedEnvironmentAsync();
            await wv.EnsureCoreWebView2Async(env);
            if (_disposed || !ReferenceEquals(_browser, wv)) return;

            WebView2EnvironmentManager.MapVirtualHost(wv.CoreWebView2);
            wv.CoreWebView2.WebMessageReceived += Core_WebMessageReceived;
            wv.CoreWebView2.Navigate(WebView2EnvironmentManager.GetVirtualAssetUrl("dark-ui.html"));
        }
        catch (Exception ex)
        {
            Log($"初始化异常: {ex.Message}");
        }
    }

    private void Core_WebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        Log($"[收到前端消息] {e.WebMessageAsJson}");

        // 正确姿势：绝不在事件回调里同步 .Result / .Wait()，改用 Dispatcher.InvokeAsync 异步往返
        _ = Dispatcher.InvokeAsync(async () =>
        {
            if (_disposed || _browser?.CoreWebView2 == null) return;
            await Task.Delay(150);
            var reply = JsonSerializer.Serialize($"WPF 异步回传成功 @ {DateTime.Now:HH:mm:ss.fff}");
            var ack = await _browser.CoreWebView2.ExecuteScriptAsync($"window.onWpfAsyncReply({reply})");
            Log($"[异步往返完成] UI 线程全程响应流畅，JS 返回: {ack}");
        });
    }

    private void WebView_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (ChkInterceptShortcuts.IsChecked != true) return;

        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        var ctrl = (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control;

        if (ctrl && key == Key.K)
        {
            e.Handled = true;
            TxtKeyBanner.Text = $"✔ WPF 已拦截 Ctrl+K（{DateTime.Now:HH:mm:ss}）";
            Log("[PreviewKeyDown 接管] 已拦截 Ctrl+K（可用于呼出 WPF 全局命令搜索面板）。");
        }
        else if (key == Key.Escape)
        {
            e.Handled = true;
            TxtKeyBanner.Text = $"✔ WPF 已拦截 Esc（{DateTime.Now:HH:mm:ss}）";
            Log("[PreviewKeyDown 接管] 已拦截 Esc（可用于关闭当前 WPF 抽屉/弹窗）。");
        }
        else if (key == Key.F5)
        {
            e.Handled = true;
            TxtKeyBanner.Text = $"✔ WPF 已阻止 F5 默认刷新（{DateTime.Now:HH:mm:ss}）";
            Log("[PreviewKeyDown 接管] 已拦截 F5，阻止浏览器默认刷新页面。");
        }
    }

    private void DisposeCurrentBrowser()
    {
        if (_browser == null) return;
        _browser.PreviewKeyDown -= WebView_PreviewKeyDown;
        if (_browser.CoreWebView2 != null)
        {
            _browser.CoreWebView2.WebMessageReceived -= Core_WebMessageReceived;
        }
        DarkHostGrid.Children.Remove(_browser);
        _browser.Dispose();
        _browser = null;
    }

    private void Log(string msg)
    {
        TxtLog.Text = $"[{DateTime.Now:HH:mm:ss}] {msg}\n{TxtLog.Text}";
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        DisposeCurrentBrowser();
    }
}
