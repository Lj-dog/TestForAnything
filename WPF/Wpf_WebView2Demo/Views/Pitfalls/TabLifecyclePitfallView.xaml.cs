using System.Windows;
using System.Windows.Controls;
using Demo.Services;
using Microsoft.Web.WebView2.Wpf;

namespace Demo.Views.Pitfalls;

public partial class TabLifecyclePitfallView : UserControl, IDisposable
{
    private bool _disposed;
    private WebView2? _naiveCurrentWebView;
    private bool _keepAliveInitialized;
    private int _activeKeepIndex = 1;

    public TabLifecyclePitfallView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        UpdateProcessCount();
        await LoadNaiveTabAsync(NaiveTabControl.SelectedItem as TabItem);
    }

    private async void NaiveTabControl_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || !ReferenceEquals(e.Source, NaiveTabControl)) return;
        await LoadNaiveTabAsync(NaiveTabControl.SelectedItem as TabItem);
    }

    private async Task LoadNaiveTabAsync(TabItem? tab)
    {
        if (tab == null || _disposed) return;

        // 模拟 WPF TabControl 使用 DataTemplate 时：切换 Tab 会把旧视觉树卸载，再重新实例化一个新 WebView2
        if (_naiveCurrentWebView != null)
        {
            _naiveCurrentWebView.Dispose();
            _naiveCurrentWebView = null;
        }

        var wv = new WebView2();
        _naiveCurrentWebView = wv;
        tab.Content = wv;

        try
        {
            var env = await WebView2EnvironmentManager.GetSharedEnvironmentAsync();
            await wv.EnsureCoreWebView2Async(env);
            if (_disposed || !ReferenceEquals(_naiveCurrentWebView, wv)) return;

            WebView2EnvironmentManager.MapVirtualHost(wv.CoreWebView2);
            var tabName = Uri.EscapeDataString(tab.Tag?.ToString() ?? "Tab");
            wv.CoreWebView2.Navigate(WebView2EnvironmentManager.GetVirtualAssetUrl($"tab-state.html?name={tabName}"));
            Log($"[坑复现 - 原生 TabControl] 切到 {tab.Tag} 时 WebView2 被卸载重建，计时器/草稿/滚动条全部归零！");
            UpdateProcessCount();
        }
        catch (Exception ex)
        {
            Log($"加载异常: {ex.Message}");
        }
    }

    private async void TabMode_Checked(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;

        if (RbNaiveTab.IsChecked == true)
        {
            NaiveTabPanel.Visibility = Visibility.Visible;
            KeepAlivePanel.Visibility = Visibility.Collapsed;
            Log("已切换至【坑复现】模式：在文本框打字后切去 Tab 2 再切回来，你会发现内容全部丢失。");
        }
        else
        {
            NaiveTabPanel.Visibility = Visibility.Collapsed;
            KeepAlivePanel.Visibility = Visibility.Visible;
            await EnsureKeepAliveTabsAsync();
            Log("已切换至【最佳实践】保活模式：在页签 1 输入草稿并滚动，再切去页签 2 后切回，状态完好无损！");
        }
    }

    private async Task EnsureKeepAliveTabsAsync()
    {
        if (_keepAliveInitialized || _disposed) return;
        try
        {
            var env = await WebView2EnvironmentManager.GetSharedEnvironmentAsync();
            await KeepWebView1.EnsureCoreWebView2Async(env);
            await KeepWebView2.EnsureCoreWebView2Async(env);
            if (_disposed) return;

            WebView2EnvironmentManager.MapVirtualHost(KeepWebView1.CoreWebView2);
            WebView2EnvironmentManager.MapVirtualHost(KeepWebView2.CoreWebView2);

            KeepWebView1.CoreWebView2.Navigate(WebView2EnvironmentManager.GetVirtualAssetUrl("tab-state.html?name=%E4%BF%9D%E6%B4%BB%E9%A1%B5%E7%AD%BE1"));
            KeepWebView2.CoreWebView2.Navigate(WebView2EnvironmentManager.GetVirtualAssetUrl("tab-state.html?name=%E4%BF%9D%E6%B4%BB%E9%A1%B5%E7%AD%BE2"));
            _keepAliveInitialized = true;
            UpdateProcessCount();
        }
        catch (Exception ex)
        {
            Log($"保活页签初始化异常: {ex.Message}");
        }
    }

    private async void BtnKeepTab1_Click(object sender, RoutedEventArgs e) => await SwitchKeepAliveTabAsync(1);
    private async void BtnKeepTab2_Click(object sender, RoutedEventArgs e) => await SwitchKeepAliveTabAsync(2);

    private async Task SwitchKeepAliveTabAsync(int targetIndex)
    {
        if (!_keepAliveInitialized || _activeKeepIndex == targetIndex) return;
        _activeKeepIndex = targetIndex;

        var activeWv = targetIndex == 1 ? KeepWebView1 : KeepWebView2;
        var hiddenWv = targetIndex == 1 ? KeepWebView2 : KeepWebView1;

        BtnKeepTab1.Style = (Style)FindResource(targetIndex == 1 ? "PrimaryButtonStyle" : "SecondaryButtonStyle");
        BtnKeepTab2.Style = (Style)FindResource(targetIndex == 2 ? "PrimaryButtonStyle" : "SecondaryButtonStyle");

        // 切回激活页签：若此前被挂起，先显示再自动唤醒
        activeWv.Visibility = Visibility.Visible;
        if (activeWv.CoreWebView2?.IsSuspended == true)
        {
            activeWv.CoreWebView2.Resume();
            Log($"[Resume] 页签 {targetIndex} 已从挂起态瞬间唤醒，DOM/草稿/滚动条全部保留！");
        }

        // 隐藏非激活页签，可选调用 TrySuspendAsync() 降低后台内存与 CPU 占用
        hiddenWv.Visibility = Visibility.Collapsed;
        if (ChkAutoSuspend.IsChecked == true && hiddenWv.CoreWebView2 != null)
        {
            var suspended = await hiddenWv.CoreWebView2.TrySuspendAsync();
            TxtSuspendState.Text = $"当前激活：页签 {targetIndex} | 后台页签挂起状态：IsSuspended={suspended}";
            Log($"[TrySuspendAsync] 后台页签已隐藏并挂起 -> IsSuspended={suspended}");
        }
        else
        {
            TxtSuspendState.Text = $"当前激活：页签 {targetIndex}（后台页签保持运行未挂起）";
        }
    }

    private async void BtnTestDispose_Click(object sender, RoutedEventArgs e)
    {
        var before = WebView2EnvironmentManager.GetWebView2ProcessCount();
        var temp = new WebView2();
        DisposeTempHost.Children.Add(temp);
        try
        {
            var env = await WebView2EnvironmentManager.GetSharedEnvironmentAsync();
            await temp.EnsureCoreWebView2Async(env);
            WebView2EnvironmentManager.MapVirtualHost(temp.CoreWebView2);
            temp.CoreWebView2.Navigate(WebView2EnvironmentManager.GetVirtualAssetUrl("tab-state.html?name=Temp"));
            await Task.Delay(500);
            var during = WebView2EnvironmentManager.GetWebView2ProcessCount();

            // 规范销毁：从视觉树移除 -> 解除事件订阅 -> 调用 Dispose()
            DisposeTempHost.Children.Remove(temp);
            temp.Dispose();
            await Task.Delay(800);
            var after = WebView2EnvironmentManager.GetWebView2ProcessCount();
            Log($"[Dispose 规范测试] 创建前进程={before}, 创建后={during}, Dispose 后={after}。提示：未调用 Dispose 时会泄漏渲染进程与句柄！");
            UpdateProcessCount();
        }
        catch (Exception ex)
        {
            DisposeTempHost.Children.Remove(temp);
            temp.Dispose();
            Log($"测试异常: {ex.Message}");
        }
    }

    private void UpdateProcessCount()
    {
        TxtProcCount.Text = $"msedgewebview2 进程数: {WebView2EnvironmentManager.GetWebView2ProcessCount()}";
    }

    private void Log(string msg)
    {
        TxtLog.Text = $"[{DateTime.Now:HH:mm:ss}] {msg}\n{TxtLog.Text}";
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _naiveCurrentWebView?.Dispose();
        KeepWebView1.Dispose();
        KeepWebView2.Dispose();
    }
}
