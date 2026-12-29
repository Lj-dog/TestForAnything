using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Demo.Controls;
using Demo.Services;
using Microsoft.Web.WebView2.Core;

namespace Demo.Views.Pitfalls;

public partial class AirspacePitfallView : UserControl, IDisposable
{
    private bool _disposed;
    private bool _stdInitialized;
    private bool _compInitialized;
    private bool _modalOpen;
    private AirspacePopupHelper? _popupHelper;

    public AirspacePitfallView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        _popupHelper = new AirspacePopupHelper(AirspacePopup, StdHostGrid);
        await EnsureStandardWebViewAsync();
        Log("已进入模式 0【坑复现】：注意看上方红色 WPF 横幅的下半部分被标准 WebView2 切掉了；拖动透明度/旋转滑块对 HwndHost 同样无效！");
    }

    private async Task EnsureStandardWebViewAsync()
    {
        if (_stdInitialized || _disposed) return;
        try
        {
            var env = await WebView2EnvironmentManager.GetSharedEnvironmentAsync();
            await StdWebView.EnsureCoreWebView2Async(env);
            if (_disposed) return;

            WebView2EnvironmentManager.MapVirtualHost(StdWebView.CoreWebView2);
            StdWebView.CoreWebView2.Navigate(WebView2EnvironmentManager.GetVirtualAssetUrl("airspace-demo.html"));
            _stdInitialized = true;
        }
        catch (Exception ex)
        {
            Log($"标准 WebView2 初始化失败: {ex.Message}");
        }
    }

    private async Task EnsureCompositionWebViewAsync()
    {
        if (_compInitialized || _disposed) return;
        try
        {
            Log("正在初始化 WebView2CompositionControl（DirectComposition + D3DImage 合成模式）...");
            var env = await WebView2EnvironmentManager.GetSharedEnvironmentAsync();
            await CompWebView.EnsureCoreWebView2Async(env);
            if (_disposed) return;

            WebView2EnvironmentManager.MapVirtualHost(CompWebView.CoreWebView2);
            CompWebView.CoreWebView2.Navigate(WebView2EnvironmentManager.GetVirtualAssetUrl("airspace-demo.html"));
            _compInitialized = true;
            Log("WebView2CompositionControl 就绪！现在可完整叠加 WPF 横幅、圆角边框、透明度、旋转动画及半透明模态弹窗。");
        }
        catch (Exception ex)
        {
            Log($"WebView2CompositionControl 初始化失败（需 Win10 1809+ 与 net8.0-windows10.0.17763.0）: {ex.Message}");
        }
    }

    private async void ModeRadio_Checked(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        CloseAllModals();

        if (RbPitfall.IsChecked == true)
        {
            StdHostGrid.Visibility = Visibility.Visible;
            CompHostBorder.Visibility = Visibility.Collapsed;
            WpfFloatingBanner.Visibility = Visibility.Visible;
            TxtModeBadge.Text = "当前：坑复现模式（红色横幅与模态框都会被标准 WebView2 遮挡）";
            TxtModeBadge.Foreground = (System.Windows.Media.Brush)FindResource("DangerBrush");
            await EnsureStandardWebViewAsync();
            Log("[切换模式 0 - 坑复现] 标准 WebView2 (HwndHost) 会穿透盖住同窗口所有 WPF 浮层。");
        }
        else if (RbComposition.IsChecked == true)
        {
            StdHostGrid.Visibility = Visibility.Collapsed;
            CompHostBorder.Visibility = Visibility.Visible;
            WpfFloatingBanner.Visibility = Visibility.Visible;
            TxtModeBadge.Text = "当前：方案 A（WebView2CompositionControl 彻底根治空域，支持圆角/旋转/半透明）";
            TxtModeBadge.Foreground = (System.Windows.Media.Brush)FindResource("SuccessBrush");
            await EnsureCompositionWebViewAsync();
        }
        else if (RbPopup.IsChecked == true)
        {
            StdHostGrid.Visibility = Visibility.Visible;
            CompHostBorder.Visibility = Visibility.Collapsed;
            WpfFloatingBanner.Visibility = Visibility.Collapsed;
            TxtModeBadge.Text = "当前：方案 B（Popup 顶层 HWND 覆盖 + AirspacePopupHelper 跟随窗口移动）";
            TxtModeBadge.Foreground = (System.Windows.Media.Brush)FindResource("PrimaryBrush");
            await EnsureStandardWebViewAsync();
            Log("[切换模式 2 - 方案 B] 点击「打开模态遮罩弹窗」体验窗口跟随 Popup 浮层。");
        }
        else if (RbSnapshot.IsChecked == true)
        {
            StdHostGrid.Visibility = Visibility.Visible;
            CompHostBorder.Visibility = Visibility.Collapsed;
            WpfFloatingBanner.Visibility = Visibility.Collapsed;
            TxtModeBadge.Text = "当前：方案 C（弹窗前 CapturePreviewAsync 截图占位并隐藏 WebView2，兼容全平台）";
            TxtModeBadge.Foreground = (System.Windows.Media.Brush)FindResource("PrimaryBrush");
            await EnsureStandardWebViewAsync();
            Log("[切换模式 3 - 方案 C] 点击「打开模态遮罩弹窗」体验零闪烁截图占位模态遮罩。");
        }
    }

    private async void BtnToggleModal_Click(object sender, RoutedEventArgs e)
    {
        if (_modalOpen)
        {
            CloseAllModals();
            return;
        }

        _modalOpen = true;
        BtnToggleModal.Content = "关闭 WPF 模态遮罩弹窗";

        if (RbPitfall.IsChecked == true)
        {
            TxtModalTitle.Text = "【坑复现】我被标准 WebView2 遮住了！";
            TxtModalDesc.Text = "此时标准 WebView2 盖住了模态框中间区域，你只能看到 WebView2 外围一圈灰黑背景。";
            WpfModalOverlay.Visibility = Visibility.Visible;
            Log("[坑复现] 打开了同窗口 WPF 模态框，但被标准 WebView2 盖在下面（中间按钮点不到，请再点上方「关闭 WPF 模态遮罩弹窗」按钮收起）。");
        }
        else if (RbComposition.IsChecked == true)
        {
            TxtModalTitle.Text = "【方案 A 成功】WebView2CompositionControl 完美支持 WPF 模态框";
            TxtModalDesc.Text = "底层网页通过 DirectComposition 渲染为 WPF 视觉元素，半透明遮罩、毛玻璃、阴影与点击事件均 100% 正常。";
            WpfModalOverlay.Visibility = Visibility.Visible;
            Log("[方案 A] WPF 半透明模态框已完美叠加在 WebView2CompositionControl 之上。");
        }
        else if (RbPopup.IsChecked == true)
        {
            _popupHelper?.Open();
            Log("[方案 B] 已打开独立 HWND 的 Popup 浮层；试着拖动主窗口，观察它自动同步位置。");
        }
        else if (RbSnapshot.IsChecked == true)
        {
            if (StdWebView.CoreWebView2 != null)
            {
                using var ms = new MemoryStream();
                await StdWebView.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, ms);
                ms.Position = 0;

                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.StreamSource = ms;
                bmp.EndInit();
                bmp.Freeze();

                ImgSnapshot.Source = bmp;
                ImgSnapshot.Visibility = Visibility.Visible;
                StdWebView.Visibility = Visibility.Collapsed;
            }

            TxtModalTitle.Text = "【方案 C 成功】截图占位 + 隐藏 WebView2";
            TxtModalDesc.Text = "弹窗弹出前已将 WebView2 画面捕获到 Image 控件并临时 Collapsed 掉 WebView2。无需 Win10 WinRT，兼容所有旧版 WPF 项目！";
            WpfModalOverlay.Visibility = Visibility.Visible;
            Log("[方案 C] 已完成 CapturePreviewAsync 截图占位，并弹出原生 WPF 半透明遮罩。");
        }
    }

    private void CloseAllModals()
    {
        _modalOpen = false;
        BtnToggleModal.Content = "打开 / 关闭 WPF 模态遮罩弹窗";
        WpfModalOverlay.Visibility = Visibility.Collapsed;
        _popupHelper?.Close();

        if (ImgSnapshot.Visibility == Visibility.Visible)
        {
            ImgSnapshot.Visibility = Visibility.Collapsed;
            ImgSnapshot.Source = null;
            StdWebView.Visibility = Visibility.Visible;
            Log("[方案 C] 已关闭弹窗并恢复真实 WebView2 控件。");
        }
    }

    private void BtnCloseModal_Click(object sender, RoutedEventArgs e) => CloseAllModals();

    private void BtnModalPing_Click(object sender, RoutedEventArgs e)
    {
        Log($"[WPF 浮层交互成功] 点击事件已正常触发（{DateTime.Now:HH:mm:ss}）。");
    }

    private void TransformSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!IsLoaded) return;
        StdHostGrid.Opacity = SldOpacity.Value;
        StdRotate.Angle = SldAngle.Value;

        CompHostBorder.Opacity = SldOpacity.Value;
        CompRotate.Angle = SldAngle.Value;
    }

    private void CompWebView_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (e.NewSize.Width <= 0 || e.NewSize.Height <= 0) return;
        CompWebView.Clip = new RectangleGeometry(new Rect(0, 0, e.NewSize.Width, e.NewSize.Height), 15, 15);
    }

    private void Log(string msg)
    {
        TxtLog.Text = $"[{DateTime.Now:HH:mm:ss}] {msg}\n{TxtLog.Text}";
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _popupHelper?.Dispose();
        StdWebView.Dispose();
        CompWebView.Dispose();
    }
}
