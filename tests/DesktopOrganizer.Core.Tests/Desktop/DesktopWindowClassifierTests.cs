using DesktopOrganizer.Core.Desktop;

namespace DesktopOrganizer.Core.Tests.Desktop;

public sealed class DesktopWindowClassifierTests
{
    [Theory]
    [InlineData("SysListView32")]
    [InlineData("SHELLDLL_DefView")]
    [InlineData("Progman")]
    [InlineData("WorkerW")]
    public void IsDesktopClassName_returns_true_for_known_desktop_shell_classes(string className)
    {
        Assert.True(DesktopWindowClassifier.IsDesktopClassName(className));
    }

    [Theory]
    [InlineData("Chrome_WidgetWin_1")]
    [InlineData("CabinetWClass")]
    [InlineData("Notepad")]
    [InlineData("")]
    public void IsDesktopClassName_returns_false_for_non_desktop_classes(string className)
    {
        Assert.False(DesktopWindowClassifier.IsDesktopClassName(className));
    }
}
