using DesktopOrganizer.Core.Overlay;
using System.Drawing;

namespace DesktopOrganizer.Core.Tests.Overlay;

public sealed class OverlayWindowControllerTests
{
    [Fact]
    public void Show_creates_window_once_and_marks_controller_visible()
    {
        var createdWindows = 0;
        var controller = new OverlayWindowController((anchorCenter, direction) =>
        {
            createdWindows++;
            return new FakeOverlayWindow();
        });

        controller.Show(new Point(320, 240), OverlayDirection.Right);
        controller.Show(new Point(360, 240), OverlayDirection.Left);

        Assert.Equal(1, createdWindows);
        Assert.True(controller.IsVisible);
    }

    [Fact]
    public void Update_reuses_existing_window_and_updates_scene()
    {
        var fakeWindow = new FakeOverlayWindow();
        var controller = new OverlayWindowController((anchorCenter, direction) => fakeWindow);

        controller.Show(new Point(320, 240), OverlayDirection.Right);
        controller.Update(new Point(400, 240), OverlayDirection.Left);

        Assert.Equal(new Point(400, 240), fakeWindow.LastAnchorCenter);
        Assert.NotNull(fakeWindow.LastScene);
    }

    [Fact]
    public void Hide_closes_window_and_marks_controller_not_visible()
    {
        var fakeWindow = new FakeOverlayWindow();
        var controller = new OverlayWindowController((anchorCenter, direction) => fakeWindow);

        controller.Show(new Point(320, 240), OverlayDirection.Right);
        controller.Hide();

        Assert.Equal(1, fakeWindow.CloseCallCount);
        Assert.False(controller.IsVisible);
    }

    [Fact]
    public void Close_event_is_relayed_when_window_closes()
    {
        var fakeWindow = new FakeOverlayWindow();
        var controller = new OverlayWindowController((anchorCenter, direction) => fakeWindow);
        var closedRaised = false;
        controller.Closed += (_, _) => closedRaised = true;

        controller.Show(new Point(320, 240), OverlayDirection.Right);
        fakeWindow.Close();

        Assert.True(closedRaised);
        Assert.False(controller.IsVisible);
    }

    private sealed class FakeOverlayWindow : IOverlayWindow
    {
        public event Action<int>? ChildInvoked;
        public event EventHandler? Closed;

        public bool IsDisposed { get; private set; }

        public int CloseCallCount { get; private set; }

        public Point? LastAnchorCenter { get; private set; }

        public OverlayScene? LastScene { get; private set; }

        public void Show()
        {
        }

        public void UpdateScene(Point anchorCenter, OverlayScene scene)
        {
            LastAnchorCenter = anchorCenter;
            LastScene = scene;
        }

        public void SavePreview(string outputPath)
        {
        }

        public void Close()
        {
            CloseCallCount++;
            IsDisposed = true;
            Closed?.Invoke(this, EventArgs.Empty);
        }

        public void Dispose()
        {
            IsDisposed = true;
        }

        public void RaiseChildInvoked(int childIndex)
        {
            ChildInvoked?.Invoke(childIndex);
        }
    }
}
