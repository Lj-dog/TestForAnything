using System.Windows.Controls;

namespace Demo.Models;

public sealed class DemoNavItem
{
    public required string Key { get; init; }
    public required string Title { get; init; }
    public required string Subtitle { get; init; }
    public required string Badge { get; init; }
    public required string BadgeColor { get; init; }
    public required string Group { get; init; }
    public required Func<UserControl> ViewFactory { get; init; }
}
