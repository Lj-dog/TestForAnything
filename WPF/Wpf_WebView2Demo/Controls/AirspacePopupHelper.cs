using System.Windows;
using System.Windows.Controls.Primitives;

namespace Demo.Controls;

/// <summary>
/// 解决使用 Popup 覆盖 WebView2 空域时的常见二次坑：
/// 1. 宿主窗口拖动/缩放时 Popup 不跟随移动（停在屏幕原地“飘走”）
/// 2. 切到其他应用窗口时 Popup 因 Topmost 特性盖在别的软件上方
/// </summary>
public sealed class AirspacePopupHelper : IDisposable
{
    private readonly Popup _popup;
    private readonly FrameworkElement _placementTarget;
    private Window? _ownerWindow;
    private bool _shouldBeOpen;

    public AirspacePopupHelper(Popup popup, FrameworkElement placementTarget)
    {
        _popup = popup;
        _placementTarget = placementTarget;
        _placementTarget.SizeChanged += OnTargetLayoutChanged;
        _placementTarget.Loaded += OnTargetLoaded;
        _placementTarget.Unloaded += OnTargetUnloaded;
    }

    public void Open()
    {
        _shouldBeOpen = true;
        AttachOwnerWindow();
        SyncSizeAndPosition();
        _popup.IsOpen = true;
    }

    public void Close()
    {
        _shouldBeOpen = false;
        _popup.IsOpen = false;
    }

    private void OnTargetLoaded(object sender, RoutedEventArgs e)
    {
        AttachOwnerWindow();
    }

    private void OnTargetUnloaded(object sender, RoutedEventArgs e)
    {
        _popup.IsOpen = false;
        DetachOwnerWindow();
    }

    private void AttachOwnerWindow()
    {
        var window = Window.GetWindow(_placementTarget);
        if (window == null || ReferenceEquals(window, _ownerWindow))
        {
            return;
        }

        DetachOwnerWindow();
        _ownerWindow = window;
        _ownerWindow.LocationChanged += OnWindowMovedOrResized;
        _ownerWindow.SizeChanged += OnWindowMovedOrResized;
        _ownerWindow.StateChanged += OnWindowStateChanged;
        _ownerWindow.Deactivated += OnWindowDeactivated;
        _ownerWindow.Activated += OnWindowActivated;
    }

    private void DetachOwnerWindow()
    {
        if (_ownerWindow == null) return;
        _ownerWindow.LocationChanged -= OnWindowMovedOrResized;
        _ownerWindow.SizeChanged -= OnWindowMovedOrResized;
        _ownerWindow.StateChanged -= OnWindowStateChanged;
        _ownerWindow.Deactivated -= OnWindowDeactivated;
        _ownerWindow.Activated -= OnWindowActivated;
        _ownerWindow = null;
    }

    private void OnTargetLayoutChanged(object sender, SizeChangedEventArgs e) => SyncSizeAndPosition();

    private void OnWindowMovedOrResized(object? sender, EventArgs e) => SyncSizeAndPosition();

    private void OnWindowStateChanged(object? sender, EventArgs e)
    {
        if (_ownerWindow?.WindowState == WindowState.Minimized)
        {
            _popup.IsOpen = false;
        }
        else if (_shouldBeOpen)
        {
            SyncSizeAndPosition();
            _popup.IsOpen = true;
        }
    }

    private void OnWindowDeactivated(object? sender, EventArgs e)
    {
        // 避免切到其他软件时 Popup 仍然悬停在最顶层挡住别的窗口
        if (_popup.IsOpen)
        {
            _popup.IsOpen = false;
        }
    }

    private void OnWindowActivated(object? sender, EventArgs e)
    {
        if (_shouldBeOpen && _placementTarget.IsVisible)
        {
            SyncSizeAndPosition();
            _popup.IsOpen = true;
        }
    }

    public void SyncSizeAndPosition()
    {
        if (!_placementTarget.IsLoaded) return;

        if (_popup.Child is FrameworkElement child)
        {
            child.Width = _placementTarget.ActualWidth;
            child.Height = _placementTarget.ActualHeight;
        }

        if (_popup.IsOpen)
        {
            // 通过微调 HorizontalOffset 强制 WPF 重新计算 Popup 屏幕坐标
            var offset = _popup.HorizontalOffset;
            _popup.HorizontalOffset = offset + 0.1;
            _popup.HorizontalOffset = offset;
        }
    }

    public void Dispose()
    {
        _placementTarget.SizeChanged -= OnTargetLayoutChanged;
        _placementTarget.Loaded -= OnTargetLoaded;
        _placementTarget.Unloaded -= OnTargetUnloaded;
        DetachOwnerWindow();
        _popup.IsOpen = false;
    }
}
