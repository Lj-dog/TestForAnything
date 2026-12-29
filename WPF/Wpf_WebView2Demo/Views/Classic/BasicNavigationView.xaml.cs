using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Demo.Services;
using Microsoft.Web.WebView2.Core;

namespace Demo.Views.Classic;

public partial class BasicNavigationView : UserControl, IDisposable
{
    private bool _disposed;

    public BasicNavigationView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        await InitializeWebViewAsync();
    }

    private async Task InitializeWebViewAsync()
    {
        try
        {
            Log("开始获取全局共享 CoreWebView2Environment...");
            var env = await WebView2EnvironmentManager.GetSharedEnvironmentAsync();
            await Browser.EnsureCoreWebView2Async(env);
            if (_disposed) return;

            var core = Browser.CoreWebView2;
            WebView2EnvironmentManager.MapVirtualHost(core);

            core.NavigationStarting += Core_NavigationStarting;
            core.NavigationCompleted += Core_NavigationCompleted;
            core.DocumentTitleChanged += Core_DocumentTitleChanged;
            core.HistoryChanged += Core_HistoryChanged;

            ApplySettings();
            LoadingMask.Visibility = Visibility.Collapsed;

            var initialUrl = WebView2EnvironmentManager.GetVirtualAssetUrl("basic-nav.html");
            TxtUrl.Text = initialUrl;
            core.Navigate(initialUrl);
            Log($"初始化完成 (BrowserProcessId={core.BrowserProcessId})，已导航到 {initialUrl}");
        }
        catch (Exception ex)
        {
            Log($"初始化失败: {ex.Message}");
        }
    }

    private void Core_NavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
    {
        Log($"[NavigationStarting] Uri={e.Uri}");
    }

    private void Core_NavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
    {
        TxtUrl.Text = Browser.Source?.ToString() ?? string.Empty;
        Log($"[NavigationCompleted] IsSuccess={e.IsSuccess}, Status={e.WebErrorStatus}");
        UpdateNavButtons();
    }

    private void Core_DocumentTitleChanged(object? sender, object e)
    {
        Log($"[DocumentTitleChanged] 标题变更为: {Browser.CoreWebView2?.DocumentTitle}");
    }

    private void Core_HistoryChanged(object? sender, object e) => UpdateNavButtons();

    private void UpdateNavButtons()
    {
        BtnBack.IsEnabled = Browser.CanGoBack;
        BtnForward.IsEnabled = Browser.CanGoForward;
    }

    private void ApplySettings()
    {
        if (Browser.CoreWebView2 == null) return;
        var s = Browser.CoreWebView2.Settings;
        s.AreDevToolsEnabled = ChkDevTools.IsChecked == true;
        s.AreDefaultContextMenusEnabled = ChkContextMenu.IsChecked == true;
        s.IsZoomControlEnabled = ChkZoom.IsChecked == true;
        s.IsStatusBarEnabled = ChkStatusBar.IsChecked == true;
        s.AreBrowserAcceleratorKeysEnabled = ChkKeys.IsChecked == true;
    }

    private void SettingCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        ApplySettings();
        Log($"已更新 Settings -> DevTools={ChkDevTools.IsChecked == true}, ContextMenu={ChkContextMenu.IsChecked == true}, Zoom={ChkZoom.IsChecked == true}, StatusBar={ChkStatusBar.IsChecked == true}, BrowserKeys={ChkKeys.IsChecked == true}");
    }

    private void NavigateCurrentUrl()
    {
        if (Browser.CoreWebView2 == null) return;
        var url = TxtUrl.Text.Trim();
        if (string.IsNullOrEmpty(url)) return;
        if (!url.Contains("://", StringComparison.Ordinal))
        {
            url = "https://" + url;
            TxtUrl.Text = url;
        }
        Browser.CoreWebView2.Navigate(url);
    }

    private void BtnGo_Click(object sender, RoutedEventArgs e) => NavigateCurrentUrl();

    private void TxtUrl_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) NavigateCurrentUrl();
    }

    private void BtnBack_Click(object sender, RoutedEventArgs e)
    {
        if (Browser.CanGoBack) Browser.GoBack();
    }

    private void BtnForward_Click(object sender, RoutedEventArgs e)
    {
        if (Browser.CanGoForward) Browser.GoForward();
    }

    private void BtnReload_Click(object sender, RoutedEventArgs e) => Browser.Reload();

    private void BtnLoadHtml_Click(object sender, RoutedEventArgs e)
    {
        if (Browser.CoreWebView2 == null) return;
        var html = $"""
            <!DOCTYPE html><html lang='zh-CN'><body style='font-family:Segoe UI,Microsoft YaHei UI;padding:24px;background:#f8fafc;'>
            <h2 style='color:#1d4ed8;'>NavigateToString 动态 HTML 渲染示例</h2>
            <p>生成时间：{DateTime.Now:yyyy-MM-dd HH:mm:ss}</p>
            <p>适合用于快速预览 Markdown 转换结果、邮件正文、简单本地报告（注意内容上限约 2MB，大页面请改用虚拟主机映射）。</p>
            <p><a href='https://appassets.example/basic-nav.html'>点击返回基础导航测试页</a></p>
            </body></html>
            """;
        Browser.NavigateToString(html);
        Log("已调用 NavigateToString 渲染内存中的 HTML 字符串。");
    }

    private void ZoomSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (TxtZoom == null || Browser == null) return;
        TxtZoom.Text = $"{Math.Round(e.NewValue * 100)}%";
        if (Browser.CoreWebView2 != null)
        {
            Browser.ZoomFactor = e.NewValue;
        }
    }

    private void Log(string message)
    {
        TxtLog.Text = $"[{DateTime.Now:HH:mm:ss}] {message}\n{TxtLog.Text}";
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (Browser.CoreWebView2 != null)
        {
            Browser.CoreWebView2.NavigationStarting -= Core_NavigationStarting;
            Browser.CoreWebView2.NavigationCompleted -= Core_NavigationCompleted;
            Browser.CoreWebView2.DocumentTitleChanged -= Core_DocumentTitleChanged;
            Browser.CoreWebView2.HistoryChanged -= Core_HistoryChanged;
        }
        Browser.Dispose();
    }
}
