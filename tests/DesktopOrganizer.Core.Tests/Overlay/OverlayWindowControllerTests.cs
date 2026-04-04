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
        var controller = new OverlayWindowController((anchorCenter, direction, overlayItems, anchorBounds) =>
        {
            createdWindows++;
            return new FakeOverlayWindow();
        });

        controller.Show(new Point(320, 240), new Rectangle(0, 0, 64, 64), OverlayDirection.Right, items);
        controller.Show(new Point(360, 240), new Rectangle(0, 0, 64, 64), OverlayDirection.Left, items);

        Assert.Equal(1, createdWindows);
        Assert.True(controller.IsVisible);
    }

    [Fact]
    public void Update_reuses_existing_window_and_updates_scene()
    {
        var fakeWindow = new FakeOverlayWindow();
        var items = new[] { new OverlayDisplayItem("Word", null) };
        var controller = new OverlayWindowController((anchorCenter, direction, overlayItems, anchorBounds) => fakeWindow);

        controller.Show(new Point(320, 240), new Rectangle(0, 0, 64, 64), OverlayDirection.Right, items);
        controller.Update(new Point(400, 240), new Rectangle(0, 0, 64, 64), OverlayDirection.Left, items);

        Assert.Equal(new Point(400, 240), fakeWindow.LastAnchorCenter);
        Assert.NotNull(fakeWindow.LastScene);
    }

    [Fact]
    public void Update_uses_supplied_anchor_bounds_for_scene_size_and_child_spacing()
    {
        var fakeWindow = new FakeOverlayWindow();
        var items = new[] { new OverlayDisplayItem("Word", null), new OverlayDisplayItem("Excel", null) };
        var controller = new OverlayWindowController((anchorCenter, direction, overlayItems, anchorBounds) => fakeWindow);

        controller.Show(new Point(320, 240), new Rectangle(0, 0, 72, 80), OverlayDirection.Right, items);
        controller.Update(new Point(400, 240), new Rectangle(0, 0, 72, 80), OverlayDirection.Right, items);

        Assert.NotNull(fakeWindow.LastScene);
        Assert.Equal(72, fakeWindow.LastScene!.AnchorBounds.Width);
        Assert.Equal(80, fakeWindow.LastScene.AnchorBounds.Height);
        Assert.Equal(fakeWindow.LastScene.AnchorBounds.Right + 24, fakeWindow.LastScene.ChildBounds[0].Left);
        Assert.Equal(fakeWindow.LastScene.AnchorBounds.Width, fakeWindow.LastScene.ChildBounds[0].Width);
        Assert.Equal(fakeWindow.LastScene.AnchorBounds.Height, fakeWindow.LastScene.ChildBounds[0].Height);
    }

    [Fact]
    public void Hide_does_nothing_when_controller_is_not_visible()
    {
        var fakeWindow = new FakeOverlayWindow();
        var items = new[] { new OverlayDisplayItem("Word", null) };
        var controller = new OverlayWindowController((anchorCenter, direction, overlayItems, anchorBounds) => fakeWindow);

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
        var controller = new OverlayWindowController((anchorCenter, direction, overlayItems, anchorBounds) => fakeWindow);

        controller.Show(new Point(320, 240), new Rectangle(0, 0, 64, 64), OverlayDirection.Right, items);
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
        var controller = new OverlayWindowController((anchorCenter, direction, overlayItems, anchorBounds) => fakeWindow);

        controller.Show(new Point(320, 240), new Rectangle(0, 0, 64, 64), OverlayDirection.Right, items);
        controller.Hide();
        controller.Show(new Point(400, 240), new Rectangle(0, 0, 64, 64), OverlayDirection.Left, items);

        Assert.Equal(1, fakeWindow.BeginCollapseCallCount);
        Assert.Equal(new Point(400, 240), fakeWindow.LastAnchorCenter);
        Assert.Equal(1, fakeWindow.SetItemsCallCount);
        Assert.True(controller.IsVisible);
    }

    [Fact]
    public void Update_with_same_anchor_and_items_avoids_restarting_scene_update()
    {
        var fakeWindow = new FakeOverlayWindow();
        var items = new[] { new OverlayDisplayItem("Word", null) };
        var controller = new OverlayWindowController((anchorCenter, direction, overlayItems, anchorBounds) => fakeWindow);

        controller.Show(new Point(320, 240), new Rectangle(0, 0, 64, 64), OverlayDirection.Right, items);
        controller.Update(new Point(320, 240), new Rectangle(0, 0, 64, 64), OverlayDirection.Right, items);

        Assert.Equal(0, fakeWindow.UpdateSceneCallCount);
    }

    [Fact]
    public void ContainsScreenPoint_delegates_to_visible_window()
    {
        var fakeWindow = new FakeOverlayWindow { ContainsScreenPointResult = true };
        var items = new[] { new OverlayDisplayItem("Word", null) };
        var controller = new OverlayWindowController((anchorCenter, direction, overlayItems, anchorBounds) => fakeWindow);

        controller.Show(new Point(320, 240), new Rectangle(0, 0, 64, 64), OverlayDirection.Right, items);

        Assert.True(controller.ContainsScreenPoint(new Point(400, 240)));
    }

    [Fact]
    public void Close_event_is_relayed_when_window_closes()
    {
        var fakeWindow = new FakeOverlayWindow();
        var items = new[] { new OverlayDisplayItem("Word", null) };
        var controller = new OverlayWindowController((anchorCenter, direction, overlayItems, anchorBounds) => fakeWindow);
        var closedRaised = false;
        controller.Closed += (_, _) => closedRaised = true;

        controller.Show(new Point(320, 240), new Rectangle(0, 0, 64, 64), OverlayDirection.Right, items);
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

        public int UpdateSceneCallCount { get; private set; }

        public bool ContainsScreenPointResult { get; set; }

        public void Show()
        {
        }

        public void SetItems(IReadOnlyList<OverlayDisplayItem> items)
        {
            SetItemsCallCount++;
        }

        public void UpdateScene(Point anchorCenter, OverlayScene scene)
        {
            UpdateSceneCallCount++;
            LastAnchorCenter = anchorCenter;
            LastScene = scene;
        }

        public bool ContainsScreenPoint(Point screenPoint)
        {
            return ContainsScreenPointResult;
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
