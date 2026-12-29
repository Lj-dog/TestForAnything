using System.Net;
using System.Windows;
using System.Windows.Controls;
using Demo.Services;
using Microsoft.Web.WebView2.Wpf;

namespace Demo.Views.Classic;

public partial class CookieAndProfileView : UserControl, IDisposable
{
    private bool _disposed;
    private readonly string _cookieDomain = WebView2EnvironmentManager.VirtualHostName;

    public CookieAndProfileView()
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

            // 同一 UserDataFolder 下通过不同 ProfileName 隔离 Cookie / LocalStorage / IndexedDB
            var optionsA = env.CreateCoreWebView2ControllerOptions();
            optionsA.ProfileName = "AccountA";
            optionsA.IsInPrivateModeEnabled = false;

            var optionsB = env.CreateCoreWebView2ControllerOptions();
            optionsB.ProfileName = "AccountB";
            optionsB.IsInPrivateModeEnabled = true;

            await BrowserA.EnsureCoreWebView2Async(env, optionsA);
            await BrowserB.EnsureCoreWebView2Async(env, optionsB);
            if (_disposed) return;

            WebView2EnvironmentManager.MapVirtualHost(BrowserA.CoreWebView2);
            WebView2EnvironmentManager.MapVirtualHost(BrowserB.CoreWebView2);

            BrowserA.CoreWebView2.Navigate(WebView2EnvironmentManager.GetVirtualAssetUrl("cookie-profile.html?profile=AccountA"));
            BrowserB.CoreWebView2.Navigate(WebView2EnvironmentManager.GetVirtualAssetUrl("cookie-profile.html?profile=AccountB_InPrivate"));

            Log("已初始化两个独立 Profile（共享同一 Environment 与 Browser 进程树，但存储完全隔离）。");
        }
        catch (Exception ex)
        {
            Log($"初始化失败: {ex.Message}");
        }
    }

    private async Task InjectSsoCookieAsync(WebView2 target, string profileLabel)
    {
        if (target.CoreWebView2 == null) return;
        // 演示将 HttpClient/System.Net.Cookie 转换为 WebView2 Cookie，实现原生登录态免密注入
        var netCookie = new Cookie("wpf_sso_token", TxtSsoToken.Text.Trim(), "/", _cookieDomain)
        {
            Secure = true,
            Expires = DateTime.Now.AddHours(2)
        };
        var wvCookie = target.CoreWebView2.CookieManager.CreateCookieWithSystemNetCookie(netCookie);
        target.CoreWebView2.CookieManager.AddOrUpdateCookie(wvCookie);

        await target.CoreWebView2.ExecuteScriptAsync("window.refreshState && window.refreshState()");
        Log($"[SSO 注入] 已将 Cookie wpf_sso_token={netCookie.Value} 注入到 {profileLabel}（另一侧完全不受影响）。");
    }

    private async void BtnInjectA_Click(object sender, RoutedEventArgs e) => await InjectSsoCookieAsync(BrowserA, "Profile A");

    private async void BtnInjectB_Click(object sender, RoutedEventArgs e) => await InjectSsoCookieAsync(BrowserB, "Profile B (无痕)");

    private async void BtnReadBoth_Click(object sender, RoutedEventArgs e)
    {
        if (BrowserA.CoreWebView2 == null || BrowserB.CoreWebView2 == null) return;
        var uri = $"https://{_cookieDomain}/";
        var cookiesA = await BrowserA.CoreWebView2.CookieManager.GetCookiesAsync(uri);
        var cookiesB = await BrowserB.CoreWebView2.CookieManager.GetCookiesAsync(uri);

        var strA = cookiesA.Count == 0 ? "(空)" : string.Join("; ", cookiesA.Select(c => $"{c.Name}={c.Value}"));
        var strB = cookiesB.Count == 0 ? "(空)" : string.Join("; ", cookiesB.Select(c => $"{c.Name}={c.Value}"));
        Log($"[CookieManager 对比]\n  Profile A: {strA}\n  Profile B: {strB}");
    }

    private async void BtnClearA_Click(object sender, RoutedEventArgs e)
    {
        if (BrowserA.CoreWebView2 == null) return;
        BrowserA.CoreWebView2.CookieManager.DeleteCookiesWithDomainAndPath("wpf_sso_token", _cookieDomain, "/");
        BrowserA.CoreWebView2.CookieManager.DeleteCookiesWithDomainAndPath("web_user", _cookieDomain, "/");
        await BrowserA.CoreWebView2.ExecuteScriptAsync("window.refreshState && window.refreshState()");
        Log("已清空 Profile A 的演示 Cookie。");
    }

    private void Log(string msg)
    {
        TxtLog.Text = $"[{DateTime.Now:HH:mm:ss}] {msg}\n{TxtLog.Text}";
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        BrowserA.Dispose();
        BrowserB.Dispose();
    }
}
