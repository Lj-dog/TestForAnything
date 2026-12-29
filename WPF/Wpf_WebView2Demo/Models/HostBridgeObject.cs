using System.Runtime.InteropServices;

namespace Demo.Models;

/// <summary>
/// 供 AddHostObjectToScript 注入前端 window.chrome.webview.hostObjects.desktopBridge 的桥接对象。
/// 注意：必须同时标记 [ComVisible(true)] 和 [ClassInterface(ClassInterfaceType.AutoDual)]，否则 JS 端无法发现方法与属性。
/// </summary>
[ClassInterface(ClassInterfaceType.AutoDual)]
[ComVisible(true)]
public class HostBridgeObject
{
    private readonly Action<string> _log;

    public HostBridgeObject(Action<string> log)
    {
        _log = log;
    }

    public string AppName { get; set; } = "WPF WebView2 Demo";

    public string GetMachineSummary()
    {
        var summary = $"主机={Environment.MachineName} | OS={Environment.OSVersion.Version} | .NET={Environment.Version} | 时间={DateTime.Now:HH:mm:ss}";
        _log($"[HostObject] JS 调用了 GetMachineSummary() -> {summary}");
        return summary;
    }

    public int AddNumbers(int a, int b)
    {
        var result = a + b;
        _log($"[HostObject] JS 调用了 AddNumbers({a}, {b}) -> {result}");
        return result;
    }

    public string SaveDraft(string title, string content)
    {
        _log($"[HostObject] JS 调用了 SaveDraft(title='{title}', length={content?.Length ?? 0})");
        return $"已接收草稿《{title}》（共 {content?.Length ?? 0} 字），保存时间 {DateTime.Now:HH:mm:ss}";
    }
}
