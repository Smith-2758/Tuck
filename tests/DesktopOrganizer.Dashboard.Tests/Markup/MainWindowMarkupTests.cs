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
}
