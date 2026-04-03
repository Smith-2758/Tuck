using DesktopOrganizer.Core.Overlay;
using System.Drawing;

namespace DesktopOrganizer.Core.Tests.Overlay;

public sealed class OverlaySceneLayoutTests
{
    [Fact]
    public void Normalize_keeps_all_bounds_non_negative_for_left_direction()
    {
        var anchor = new Rectangle(0, 0, 64, 64);
        var children = OverlayLayoutCalculator.Calculate(anchor, 3, 24, OverlayDirection.Left);

        var scene = OverlaySceneLayout.Normalize(anchor, children, 16);

        Assert.True(scene.AnchorBounds.Left >= 0);
        Assert.All(scene.ChildBounds, child => Assert.True(child.Left >= 0));
        Assert.True(scene.CanvasSize.Width > 0);
        Assert.True(scene.CanvasSize.Height > 0);
    }

    [Fact]
    public void Normalize_offsets_center_direction_without_changing_relative_spacing()
    {
        var anchor = new Rectangle(0, 0, 64, 64);
        var children = OverlayLayoutCalculator.Calculate(anchor, 3, 24, OverlayDirection.Center);

        var scene = OverlaySceneLayout.Normalize(anchor, children, 16);

        Assert.Equal(88, scene.ChildBounds[1].Left - scene.ChildBounds[0].Left);
        Assert.Equal(88, scene.ChildBounds[2].Left - scene.ChildBounds[1].Left);
    }
}
