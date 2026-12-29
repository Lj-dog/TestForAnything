using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Demo.Services;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace Demo.Views.Classic;

public partial class WindowDownloadPdfView : UserControl, IDisposable
{
    private bool _disposed;
    private readonly string _outputFolder;

    public WindowDownloadPdfView()
    {
        InitializeComponent();
        _outputFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "WebView2Demo_WPF",
            "Exports");
        Directory.CreateDirectory(_outputFolder);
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

            core.NewWindowRequested += Core_NewWindowRequested;
            core.DownloadStarting += Core_DownloadStarting;

            core.Navigate(WebView2EnvironmentManager.GetVirtualAssetUrl("window-download.html"));
            Log($"导出/下载演示目录: {_outputFolder}");
        }
        catch (Exception ex)
        {
            Log($"初始化失败: {ex.Message}");
        }
    }

    private async void Core_NewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
    {
        var policy = CmbNewWindowPolicy.SelectedIndex;
        Log($"[NewWindowRequested] Uri={e.Uri}, 策略={policy + 1}");

        if (policy == 0)
        {
            // 策略 1：阻止新窗口，在当前 WebView2 内直接跳转
            e.Handled = true;
            Browser.CoreWebView2?.Navigate(e.Uri);
        }
        else if (policy == 1)
        {
            // 策略 2：使用 GetDeferral() 在应用内新建受控 WPF 窗口并传递 e.NewWindow，完整保留 window.opener
            var deferral = e.GetDeferral();
            try
            {
                var childWebView = new WebView2();
                var popupWindow = new Window
                {
                    Title = $"应用内受控子窗口 - {e.Uri}",
                    Width = 860,
                    Height = 580,
                    Owner = Window.GetWindow(this),
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    Content = childWebView
                };
                popupWindow.Closed += (_, _) => childWebView.Dispose();
                popupWindow.Show();

                var env = await WebView2EnvironmentManager.GetSharedEnvironmentAsync();
                await childWebView.EnsureCoreWebView2Async(env);
                WebView2EnvironmentManager.MapVirtualHost(childWebView.CoreWebView2);

                e.NewWindow = childWebView.CoreWebView2;
                e.Handled = true;
                Log("已通过 GetDeferral() 在受控 WPF 子窗口打开目标页面。");
            }
            catch (Exception ex)
            {
                Log($"打开受控子窗口失败: {ex.Message}");
            }
            finally
            {
                deferral.Complete();
            }
        }
        else
        {
            // 策略 3：交给操作系统默认浏览器打开（外链常见做法）
            e.Handled = true;
            if (e.Uri.Contains(WebView2EnvironmentManager.VirtualHostName, StringComparison.OrdinalIgnoreCase))
            {
                Log("提示：https://appassets.example 仅在当前应用内虚拟映射有效，外部浏览器无法解析；请点击网页中的紫色「外部链接」按钮测试策略 3。");
                return;
            }
            try
            {
                Process.Start(new ProcessStartInfo(e.Uri) { UseShellExecute = true });
                Log("已调用系统默认浏览器打开该链接。");
            }
            catch (Exception ex)
            {
                Log($"调用默认浏览器失败: {ex.Message}");
            }
        }
    }

    private void Core_DownloadStarting(object? sender, CoreWebView2DownloadStartingEventArgs e)
    {
        var fileName = Path.GetFileName(e.ResultFilePath);
        if (string.IsNullOrWhiteSpace(fileName)) fileName = $"download-{DateTime.Now:HHmmss}.dat";

        if (ChkSilentDownload.IsChecked == true)
        {
            var customPath = Path.Combine(_outputFolder, $"{DateTime.Now:HHmmss}_{fileName}");
            e.ResultFilePath = customPath;
            e.Handled = true; // 隐藏浏览器默认下载气泡弹窗
            Log($"[DownloadStarting] 已静默重定向至: {customPath}");
        }
        else
        {
            Log($"[DownloadStarting] 使用浏览器默认下载 UI -> {e.ResultFilePath}");
        }

        var op = e.DownloadOperation;
        op.StateChanged += (_, _) =>
        {
            Dispatcher.InvokeAsync(() =>
                Log($"[Download StateChanged] State={op.State}, Bytes={op.BytesReceived}/{op.TotalBytesToReceive}, Path={op.ResultFilePath}"));
        };
    }

    private async void BtnCapture_Click(object sender, RoutedEventArgs e)
    {
        if (Browser.CoreWebView2 == null) return;
        try
        {
            using var ms = new MemoryStream();
            await Browser.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, ms);
            ms.Position = 0;

            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.StreamSource = ms;
            bmp.EndInit();
            bmp.Freeze();

            ImgPreview.Source = bmp;
            TxtPreviewHint.Visibility = Visibility.Collapsed;
            Log($"[CapturePreviewAsync] 截图成功，分辨率 {bmp.PixelWidth}x{bmp.PixelHeight}。");
        }
        catch (Exception ex)
        {
            Log($"截图失败: {ex.Message}");
        }
    }

    private async void BtnExportPdf_Click(object sender, RoutedEventArgs e)
    {
        if (Browser.CoreWebView2 == null) return;
        try
        {
            var pdfPath = Path.Combine(_outputFolder, $"report_{DateTime.Now:yyyyMMdd_HHmmss}.pdf");
            var printSettings = Browser.CoreWebView2.Environment.CreatePrintSettings();
            printSettings.ShouldPrintBackgrounds = true;
            var ok = await Browser.CoreWebView2.PrintToPdfAsync(pdfPath, printSettings);
            Log(ok ? $"[PrintToPdfAsync] 导出 PDF 成功: {pdfPath}" : "[PrintToPdfAsync] 导出失败。");
        }
        catch (Exception ex)
        {
            Log($"导出 PDF 异常: {ex.Message}");
        }
    }

    private void BtnOpenOutput_Click(object sender, RoutedEventArgs e)
    {
        Process.Start(new ProcessStartInfo("explorer.exe", _outputFolder) { UseShellExecute = true });
    }

    private void BtnResetPage_Click(object sender, RoutedEventArgs e)
    {
        Browser.CoreWebView2?.Navigate(WebView2EnvironmentManager.GetVirtualAssetUrl("window-download.html"));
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
            Browser.CoreWebView2.NewWindowRequested -= Core_NewWindowRequested;
            Browser.CoreWebView2.DownloadStarting -= Core_DownloadStarting;
        }
        Browser.Dispose();
    }
}
