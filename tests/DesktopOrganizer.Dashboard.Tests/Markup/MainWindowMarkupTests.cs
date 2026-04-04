using System.Text.RegularExpressions;

namespace DesktopOrganizer.Dashboard.Tests.Markup;

public sealed class MainWindowMarkupTests
{
    [Fact]
    public async Task MainWindow_config_path_binding_is_one_way_for_read_only_view_model_property()
    {
        var markupPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "DesktopOrganizer.Dashboard", "MainWindow.xaml"));
        var markup = await File.ReadAllTextAsync(markupPath, CancellationToken.None);

        var hasSafeBinding = Regex.IsMatch(
            markup,
            "Text=\"\\{Binding ConfigPath, Mode=OneWay\\}\"",
            RegexOptions.CultureInvariant);

        Assert.True(hasSafeBinding, "ConfigPath is read-only in the view model, so the XAML binding must opt into Mode=OneWay to avoid a startup crash.");
    }

    [Fact]
    public async Task MainWindow_items_list_enables_vertical_scrolling()
    {
        var markupPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "DesktopOrganizer.Dashboard", "MainWindow.xaml"));
        var markup = await File.ReadAllTextAsync(markupPath, CancellationToken.None);

        var hasVerticalScroll = Regex.IsMatch(
            markup,
            "ScrollViewer\\.VerticalScrollBarVisibility=\"Auto\"",
            RegexOptions.CultureInvariant);

        Assert.True(hasVerticalScroll, "The app list should allow mouse-wheel scrolling when a group has many items.");
    }

    [Fact]
    public async Task MainWindow_group_list_displays_anchor_icon_binding()
    {
        var markupPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "DesktopOrganizer.Dashboard", "MainWindow.xaml"));
        var markup = await File.ReadAllTextAsync(markupPath, CancellationToken.None);

        var hasAnchorIconBinding = Regex.IsMatch(
            markup,
            "Source=\"\\{Binding AnchorIcon\\}\"",
            RegexOptions.CultureInvariant);

        Assert.True(hasAnchorIconBinding, "The group list should show the current anchor icon for each group.");
    }
}
