using System.Windows.Controls;
using Demo.Mvvm;

namespace Demo.Views.Classic;

/// <summary>
/// 演示纯 MVVM 视图：Code-Behind 仅负责挂载 DataContext 与销毁 WebView2，不含任何导航或消息业务逻辑。
/// </summary>
public partial class MvvmPatternView : UserControl, IDisposable
{
    private bool _disposed;

    public MvvmPatternView()
    {
        InitializeComponent();
        DataContext = new MvvmWebViewModel();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Browser.Dispose();
    }
}
