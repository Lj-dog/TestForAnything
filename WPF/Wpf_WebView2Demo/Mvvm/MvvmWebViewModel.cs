using System.Text.Json;
using System.Windows.Input;
using Demo.Services;

namespace Demo.Mvvm;

/// <summary>
/// 纯 MVVM ViewModel 示例：注意顶部没有任何 Microsoft.Web.WebView2.Wpf 引用，
/// 所有通信均通过 IWebViewBridge 接口和 ICommand 完成。
/// </summary>
public sealed class MvvmWebViewModel : ViewModelBase
{
    private string _targetUrl = WebView2EnvironmentManager.GetVirtualAssetUrl("interop.html");
    private string _messageToSend = "来自纯粹 ViewModel 的绑定消息";
    private string _statusText = "正在初始化 WebView2...";
    private string _logText = string.Empty;

    public MvvmWebViewModel()
    {
        WebBridge = new WebViewBridgeProxy();
        WebBridge.ReadyChanged += ready =>
        {
            StatusText = ready ? "WebView2 已就绪（已通过 Behavior 挂载桥接）" : "未连接";
            SendMessageCommand?.RaiseCanExecuteChanged();
            QueryPageTitleCommand?.RaiseCanExecuteChanged();
        };

        NavigateInteropCommand = new RelayCommand(() =>
        {
            TargetUrl = WebView2EnvironmentManager.GetVirtualAssetUrl("interop.html");
            AppendLog($"[VM] 修改 TargetUrl -> {TargetUrl}");
        });

        NavigateSpaCommand = new RelayCommand(() =>
        {
            TargetUrl = WebView2EnvironmentManager.GetVirtualAssetUrl("basic-nav.html");
            AppendLog($"[VM] 修改 TargetUrl -> {TargetUrl}");
        });

        SendMessageCommand = new RelayCommand(() =>
        {
            var payload = JsonSerializer.Serialize(new
            {
                type = "mvvm-push",
                text = MessageToSend,
                time = DateTime.Now.ToString("HH:mm:ss")
            });
            WebBridge.PostMessageAsJson(payload);
            AppendLog($"[VM -> Web] {payload}");
        }, () => WebBridge.IsReady);

        QueryPageTitleCommand = new RelayCommand(async () =>
        {
            var raw = await WebBridge.ExecuteScriptAsync("document.title");
            var title = string.IsNullOrEmpty(raw) ? "(null)" : JsonSerializer.Deserialize<string>(raw);
            AppendLog($"[VM ExecuteScript] document.title = {title}");
        }, () => WebBridge.IsReady);

        WebMessageReceivedCommand = new RelayCommand(param =>
        {
            AppendLog($"[Web -> VM Command] 收到消息: {param}");
        });

        NavigationCompletedCommand = new RelayCommand(param =>
        {
            StatusText = $"导航完成: {param}";
            AppendLog($"[VM NavigationCompleted] {param}");
        });
    }

    public WebViewBridgeProxy WebBridge { get; }

    public string TargetUrl
    {
        get => _targetUrl;
        set => SetProperty(ref _targetUrl, value);
    }

    public string MessageToSend
    {
        get => _messageToSend;
        set => SetProperty(ref _messageToSend, value);
    }

    public string StatusText
    {
        get => _statusText;
        set => SetProperty(ref _statusText, value);
    }

    public string LogText
    {
        get => _logText;
        set => SetProperty(ref _logText, value);
    }

    public RelayCommand NavigateInteropCommand { get; }
    public RelayCommand NavigateSpaCommand { get; }
    public RelayCommand SendMessageCommand { get; }
    public RelayCommand QueryPageTitleCommand { get; }
    public ICommand WebMessageReceivedCommand { get; }
    public ICommand NavigationCompletedCommand { get; }

    private void AppendLog(string line)
    {
        LogText = $"[{DateTime.Now:HH:mm:ss}] {line}\n{LogText}";
    }
}
