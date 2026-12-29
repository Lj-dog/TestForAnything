using System.Windows;
using System.Windows.Input;
using Demo.Services;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace Demo.Mvvm;

/// <summary>
/// WPF Attached Behavior：负责在 View 层初始化 WebView2、桥接导航与消息命令，
/// 让 ViewModel 只需绑定普通属性和 ICommand。
/// </summary>
public static class WebView2MvvmBehavior
{
    public static readonly DependencyProperty BridgeProperty = DependencyProperty.RegisterAttached(
        "Bridge",
        typeof(WebViewBridgeProxy),
        typeof(WebView2MvvmBehavior),
        new PropertyMetadata(null, OnBridgeChanged));

    public static readonly DependencyProperty TargetUrlProperty = DependencyProperty.RegisterAttached(
        "TargetUrl",
        typeof(string),
        typeof(WebView2MvvmBehavior),
        new PropertyMetadata(null, OnTargetUrlChanged));

    public static readonly DependencyProperty WebMessageCommandProperty = DependencyProperty.RegisterAttached(
        "WebMessageCommand",
        typeof(ICommand),
        typeof(WebView2MvvmBehavior),
        new PropertyMetadata(null));

    public static readonly DependencyProperty NavigationCompletedCommandProperty = DependencyProperty.RegisterAttached(
        "NavigationCompletedCommand",
        typeof(ICommand),
        typeof(WebView2MvvmBehavior),
        new PropertyMetadata(null));

    public static WebViewBridgeProxy? GetBridge(DependencyObject obj) => (WebViewBridgeProxy?)obj.GetValue(BridgeProperty);
    public static void SetBridge(DependencyObject obj, WebViewBridgeProxy? value) => obj.SetValue(BridgeProperty, value);

    public static string? GetTargetUrl(DependencyObject obj) => (string?)obj.GetValue(TargetUrlProperty);
    public static void SetTargetUrl(DependencyObject obj, string? value) => obj.SetValue(TargetUrlProperty, value);

    public static ICommand? GetWebMessageCommand(DependencyObject obj) => (ICommand?)obj.GetValue(WebMessageCommandProperty);
    public static void SetWebMessageCommand(DependencyObject obj, ICommand? value) => obj.SetValue(WebMessageCommandProperty, value);

    public static ICommand? GetNavigationCompletedCommand(DependencyObject obj) => (ICommand?)obj.GetValue(NavigationCompletedCommandProperty);
    public static void SetNavigationCompletedCommand(DependencyObject obj, ICommand? value) => obj.SetValue(NavigationCompletedCommandProperty, value);

    private static void OnBridgeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not WebView2 webView) return;

        if (e.OldValue is WebViewBridgeProxy oldProxy)
        {
            oldProxy.Detach();
        }

        if (e.NewValue is WebViewBridgeProxy newProxy)
        {
            webView.Loaded -= OnWebViewLoaded;
            webView.Unloaded -= OnWebViewUnloaded;
            webView.Loaded += OnWebViewLoaded;
            webView.Unloaded += OnWebViewUnloaded;

            if (webView.IsLoaded)
            {
                _ = InitializeAsync(webView, newProxy);
            }
        }
    }

    private static async void OnWebViewLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is WebView2 webView && GetBridge(webView) is WebViewBridgeProxy proxy)
        {
            await InitializeAsync(webView, proxy);
        }
    }

    private static void OnWebViewUnloaded(object sender, RoutedEventArgs e)
    {
        if (sender is WebView2 webView)
        {
            webView.WebMessageReceived -= OnWebMessageReceived;
            webView.NavigationCompleted -= OnNavigationCompleted;
            GetBridge(webView)?.Detach();
        }
    }

    private static async Task InitializeAsync(WebView2 webView, WebViewBridgeProxy proxy)
    {
        try
        {
            if (webView.CoreWebView2 == null)
            {
                var env = await WebView2EnvironmentManager.GetSharedEnvironmentAsync();
                await webView.EnsureCoreWebView2Async(env);
            }

            var core = webView.CoreWebView2;
            if (core == null) return;
            WebView2EnvironmentManager.MapVirtualHost(core);

            webView.WebMessageReceived -= OnWebMessageReceived;
            webView.NavigationCompleted -= OnNavigationCompleted;
            webView.WebMessageReceived += OnWebMessageReceived;
            webView.NavigationCompleted += OnNavigationCompleted;

            proxy.Attach(
                isReadyGetter: () => webView.CoreWebView2 != null,
                navigateAction: url =>
                {
                    if (!string.IsNullOrWhiteSpace(url) && webView.CoreWebView2 != null)
                    {
                        webView.CoreWebView2.Navigate(url);
                    }
                },
                postJsonAction: json => webView.CoreWebView2?.PostWebMessageAsJson(json),
                executeScriptFunc: async script =>
                    webView.CoreWebView2 != null ? await webView.CoreWebView2.ExecuteScriptAsync(script) : null);

            proxy.NotifyReady();

            var initialUrl = GetTargetUrl(webView);
            if (!string.IsNullOrWhiteSpace(initialUrl))
            {
                core.Navigate(initialUrl);
            }
        }
        catch (ObjectDisposedException)
        {
            // 视图快速切换释放时忽略
        }
    }

    private static void OnTargetUrlChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is WebView2 webView && webView.CoreWebView2 != null && e.NewValue is string url && !string.IsNullOrWhiteSpace(url))
        {
            webView.CoreWebView2.Navigate(url);
        }
    }

    private static void OnWebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (sender is not WebView2 webView) return;
        var cmd = GetWebMessageCommand(webView);
        var payload = e.WebMessageAsJson;
        if (cmd?.CanExecute(payload) == true)
        {
            cmd.Execute(payload);
        }
    }

    private static void OnNavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
    {
        if (sender is not WebView2 webView) return;
        var cmd = GetNavigationCompletedCommand(webView);
        var info = $"{webView.Source} (Success={e.IsSuccess})";
        if (cmd?.CanExecute(info) == true)
        {
            cmd.Execute(info);
        }
    }
}
