using DesktopOrganizer.Core.Overlay;
using System.Drawing;

namespace DesktopOrganizer.Core.Tests.Overlay;

public sealed class OverlayWindowControllerTests
{
    [Fact]
    public void Show_creates_window_once_and_marks_controller_visible()
    {
        var createdWindows = 0;
        var items = new[] { new OverlayDisplayItem("Word", null) };
        var controller = new OverlayWindowController((anchorCenter, direction, overlayItems) =>
        {
            createdWindows++;
            return new FakeOverlayWindow();
        });

        controller.Show(new Point(320, 240), OverlayDirection.Right, items);
        controller.Show(new Point(360, 240), OverlayDirection.Left, items);

        Assert.Equal(1, createdWindows);
        Assert.True(controller.IsVisible);
    }

    [Fact]
    public void Update_reuses_existing_window_and_updates_scene()
    {
        var fakeWindow = new FakeOverlayWindow();
        var items = new[] { new OverlayDisplayItem("Word", null) };
        var controller = new OverlayWindowController((anchorCenter, direction, overlayItems) => fakeWindow);

        controller.Show(new Point(320, 240), OverlayDirection.Right, items);
        controller.Update(new Point(400, 240), OverlayDirection.Left, items);

        Assert.Equal(new Point(400, 240), fakeWindow.LastAnchorCenter);
        Assert.NotNull(fakeWindow.LastScene);
    }

    [Fact]
    public void Hide_does_nothing_when_controller_is_not_visible()
    {
        var fakeWindow = new FakeOverlayWindow();
        var items = new[] { new OverlayDisplayItem("Word", null) };
        var controller = new OverlayWindowController((anchorCenter, direction, overlayItems) => fakeWindow);

        controller.Hide();

        Assert.Equal(0, fakeWindow.BeginCollapseCallCount);
        Assert.Equal(0, fakeWindow.CloseCallCount);
        Assert.False(controller.IsVisible);
    }

    [Fact]
    public void Hide_requests_collapse_and_keeps_controller_visible_until_window_closes()
    {
        var fakeWindow = new FakeOverlayWindow();
        var items = new[] { new OverlayDisplayItem("Word", null) };
        var controller = new OverlayWindowController((anchorCenter, direction, overlayItems) => fakeWindow);

        controller.Show(new Point(320, 240), OverlayDirection.Right, items);
        controller.Hide();

        Assert.Equal(1, fakeWindow.BeginCollapseCallCount);
        Assert.Equal(0, fakeWindow.CloseCallCount);
        Assert.True(controller.IsVisible);

        fakeWindow.Close();

        Assert.False(controller.IsVisible);
    }

    [Fact]
    public void Show_reuses_existing_window_and_cancels_collapse_in_progress()
    {
        var fakeWindow = new FakeOverlayWindow();
        var items = new[] { new OverlayDisplayItem("Word", null) };
        var controller = new OverlayWindowController((anchorCenter, direction, overlayItems) => fakeWindow);

        controller.Show(new Point(320, 240), OverlayDirection.Right, items);
        controller.Hide();
        controller.Show(new Point(400, 240), OverlayDirection.Left, items);

        Assert.Equal(1, fakeWindow.BeginCollapseCallCount);
        Assert.Equal(new Point(400, 240), fakeWindow.LastAnchorCenter);
        Assert.Equal(1, fakeWindow.SetItemsCallCount);
        Assert.True(controller.IsVisible);
    }

    [Fact]
    public void Close_event_is_relayed_when_window_closes()
    {
        var fakeWindow = new FakeOverlayWindow();
        var items = new[] { new OverlayDisplayItem("Word", null) };
        var controller = new OverlayWindowController((anchorCenter, direction, overlayItems) => fakeWindow);
        var closedRaised = false;
        controller.Closed += (_, _) => closedRaised = true;

        controller.Show(new Point(320, 240), OverlayDirection.Right, items);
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

        public int BeginCollapseCallCount { get; private set; }

        public int SetItemsCallCount { get; private set; }

        public Point? LastAnchorCenter { get; private set; }

        public OverlayScene? LastScene { get; private set; }

        public void Show()
        {
        }

        public void SetItems(IReadOnlyList<OverlayDisplayItem> items)
        {
            SetItemsCallCount++;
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

        public void BeginCollapse()
        {
            BeginCollapseCallCount++;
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
