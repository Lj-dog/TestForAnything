using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Demo.Models;
using Demo.Services;
using Demo.Views.Classic;
using Demo.Views.Pitfalls;

namespace Demo;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer _statusTimer;
    private bool _isSwitchingNav;

    public MainWindow()
    {
        InitializeComponent();

        var classicItems = new List<DemoNavItem>
        {
            new()
            {
                Key = "basic",
                Group = "Classic",
                Title = "1. 基础导航与安全配置",
                Subtitle = "异步初始化、缩放、Settings 裁剪",
                Badge = "基础",
                BadgeColor = "#2563EB",
                ViewFactory = () => new BasicNavigationView()
            },
            new()
            {
                Key = "interop",
                Group = "Classic",
                Title = "2. JS ↔ C# 双向通信",
                Subtitle = "ExecuteScript / WebMessage / HostObject",
                Badge = "核心",
                BadgeColor = "#059669",
                ViewFactory = () => new JsInteropView()
            },
            new()
            {
                Key = "vhost",
                Group = "Classic",
                Title = "3. 虚拟主机与请求拦截",
                Subtitle = "离线 SPA、无端口 API 与 Header 注入",
                Badge = "离线",
                BadgeColor = "#7C3AED",
                ViewFactory = () => new VirtualHostAndInterceptView()
            },
            new()
            {
                Key = "window-pdf",
                Group = "Classic",
                Title = "4. 新窗口、下载与导出 PDF",
                Subtitle = "Deferral 托管、静默下载、截图与 PDF",
                Badge = "桌面",
                BadgeColor = "#0284C7",
                ViewFactory = () => new WindowDownloadPdfView()
            },
            new()
            {
                Key = "mvvm",
                Group = "Classic",
                Title = "5. MVVM 解耦封装模式",
                Subtitle = "Attached Behavior + IWebViewBridge",
                Badge = "架构",
                BadgeColor = "#4F46E5",
                ViewFactory = () => new MvvmPatternView()
            },
            new()
            {
                Key = "cookie",
                Group = "Classic",
                Title = "6. Cookie/SSO 与多 Profile",
                Subtitle = "登录态共享 + 同进程多账号隔离",
                Badge = "鉴权",
                BadgeColor = "#0D9488",
                ViewFactory = () => new CookieAndProfileView()
            }
        };

        var pitfallItems = new List<DemoNavItem>
        {
            new()
            {
                Key = "airspace",
                Group = "Pitfall",
                Title = "坑 1. WPF 空域问题",
                Subtitle = "Composition / 跟随 Popup / 截图占位",
                Badge = "必看",
                BadgeColor = "#DC2626",
                ViewFactory = () => new AirspacePitfallView()
            },
            new()
            {
                Key = "env-init",
                Group = "Pitfall",
                Title = "坑 2. 环境与初始化竞态",
                Subtitle = "Program Files 权限 / 参数冲突 / Source 竞态",
                Badge = "高频",
                BadgeColor = "#D97706",
                ViewFactory = () => new EnvironmentInitPitfallView()
            },
            new()
            {
                Key = "tab-lifecycle",
                Group = "Pitfall",
                Title = "坑 3. Tab 卸载与内存泄漏",
                Subtitle = "状态重置、TrySuspendAsync 与 Dispose",
                Badge = "状态",
                BadgeColor = "#EA580C",
                ViewFactory = () => new TabLifecyclePitfallView()
            },
            new()
            {
                Key = "ui-input",
                Group = "Pitfall",
                Title = "坑 4. 白屏、死锁与快捷键",
                Subtitle = "暗色防白屏、异步防死锁、PreviewKeyDown",
                Badge = "交互",
                BadgeColor = "#B45309",
                ViewFactory = () => new UiAndInputPitfallView()
            },
            new()
            {
                Key = "runtime-crash",
                Group = "Pitfall",
                Title = "坑 5. Runtime 检测与崩溃恢复",
                Subtitle = "版本自检、edge://crash 与 ProcessFailed",
                Badge = "容错",
                BadgeColor = "#BE123C",
                ViewFactory = () => new RuntimeAndRecoveryPitfallView()
            },
            new()
            {
                Key = "drag-drop",
                Group = "Pitfall",
                Title = "坑 6. 文件拖拽与真实路径",
                Subtitle = "防覆盖页面 + CoreWebView2File.Path",
                Badge = "文件",
                BadgeColor = "#9333EA",
                ViewFactory = () => new DragDropPitfallView()
            }
        };

        ClassicNavList.ItemsSource = classicItems;
        PitfallNavList.ItemsSource = pitfallItems;

        var (ok, ver) = WebView2EnvironmentManager.CheckRuntimeStatus();
        TxtRuntimeInfo.Text = ok ? $"Runtime: {ver}" : "Runtime: 未安装!";

        _statusTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _statusTimer.Tick += (_, _) => UpdateProcessStatus();
        _statusTimer.Start();
        UpdateProcessStatus();

        Closing += OnWindowClosing;

        // 默认选中第一项
        ClassicNavList.SelectedIndex = 0;
    }

    private void NavList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isSwitchingNav) return;
        if (sender is not ListBox listBox || listBox.SelectedItem is not DemoNavItem item) return;

        _isSwitchingNav = true;
        try
        {
            if (ReferenceEquals(listBox, ClassicNavList))
            {
                PitfallNavList.SelectedIndex = -1;
            }
            else
            {
                ClassicNavList.SelectedIndex = -1;
            }

            DisposeCurrentPage();
            PageHost.Content = item.ViewFactory();
        }
        finally
        {
            _isSwitchingNav = false;
        }
    }

    private void DisposeCurrentPage()
    {
        if (PageHost.Content is IDisposable disposable)
        {
            disposable.Dispose();
        }
        PageHost.Content = null;
    }

    private void UpdateProcessStatus()
    {
        TxtProcInfo.Text = $"msedgewebview2 进程数: {WebView2EnvironmentManager.GetWebView2ProcessCount()}";
    }

    private void OnWindowClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        _statusTimer.Stop();
        DisposeCurrentPage();
    }
}
