using DesktopOrganizer.Core.Tray;

namespace DesktopOrganizer.Core.Tests.Tray;

public sealed class TrayControllerTests
{
    [Fact]
    public void CreateMenuDefinition_returns_expected_items_in_order_when_running()
    {
        var items = TrayController.CreateMenuDefinition(isPaused: false);

        Assert.Collection(
            items,
            item =>
            {
                Assert.Equal("Open Dashboard", item.Label);
                Assert.True(item.Enabled);
            },
            item =>
            {
                Assert.Equal("Pause Core", item.Label);
                Assert.True(item.Enabled);
            },
            item =>
            {
                Assert.Equal("Resume Core", item.Label);
                Assert.False(item.Enabled);
            },
            item =>
            {
                Assert.Equal("Exit", item.Label);
                Assert.True(item.Enabled);
            });
    }

    [Fact]
    public void CreateMenuDefinition_returns_pause_and_resume_states_for_paused_core()
    {
        var items = TrayController.CreateMenuDefinition(isPaused: true);

        Assert.Equal("Pause Core", items[1].Label);
        Assert.False(items[1].Enabled);
        Assert.Equal("Resume Core", items[2].Label);
        Assert.True(items[2].Enabled);
    }
}
