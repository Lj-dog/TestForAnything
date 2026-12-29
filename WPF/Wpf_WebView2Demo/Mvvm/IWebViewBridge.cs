namespace Demo.Mvvm;

/// <summary>
/// 纯接口抽象（可放进 .NET Standard 2.0 类库中），让 ViewModel 完全不依赖 Microsoft.Web.WebView2.Wpf，
/// 既方便单元测试，又避免 ViewModel 直接持有 UI 控件造成内存泄漏。
/// </summary>
public interface IWebViewBridge
{
    bool IsReady { get; }
    event Action<bool>? ReadyChanged;
    void Navigate(string url);
    void PostMessageAsJson(string json);
    Task<string?> ExecuteScriptAsync(string script);
}

public sealed class WebViewBridgeProxy : IWebViewBridge
{
    private Func<bool>? _isReadyGetter;
    private Action<string>? _navigateAction;
    private Action<string>? _postJsonAction;
    private Func<string, Task<string?>>? _executeScriptFunc;

    public bool IsReady => _isReadyGetter?.Invoke() ?? false;

    public event Action<bool>? ReadyChanged;

    internal void Attach(
        Func<bool> isReadyGetter,
        Action<string> navigateAction,
        Action<string> postJsonAction,
        Func<string, Task<string?>> executeScriptFunc)
    {
        _isReadyGetter = isReadyGetter;
        _navigateAction = navigateAction;
        _postJsonAction = postJsonAction;
        _executeScriptFunc = executeScriptFunc;
        ReadyChanged?.Invoke(IsReady);
    }

    internal void Detach()
    {
        _isReadyGetter = null;
        _navigateAction = null;
        _postJsonAction = null;
        _executeScriptFunc = null;
        ReadyChanged?.Invoke(false);
    }

    internal void NotifyReady() => ReadyChanged?.Invoke(IsReady);

    public void Navigate(string url) => _navigateAction?.Invoke(url);

    public void PostMessageAsJson(string json) => _postJsonAction?.Invoke(json);

    public Task<string?> ExecuteScriptAsync(string script)
    {
        return _executeScriptFunc != null
            ? _executeScriptFunc(script)
            : Task.FromResult<string?>(null);
    }
}
