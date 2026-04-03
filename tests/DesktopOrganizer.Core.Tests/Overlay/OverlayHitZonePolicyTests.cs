using DesktopOrganizer.Core.Overlay;
using System.Drawing;

namespace DesktopOrganizer.Core.Tests.Overlay;

public sealed class OverlayHitZonePolicyTests
{
    [Fact]
    public void Resolve_returns_anchor_zone_for_anchor_point()
    {
        var scene = new OverlayScene(
            new Rectangle(16, 16, 64, 64),
            [new Rectangle(104, 16, 64, 64)],
            new Size(200, 96),
            new Point(16, 16));
        var policy = new OverlayHitZonePolicy();

        var result = policy.Resolve(scene, new Point(24, 24));

        Assert.Equal(OverlayInteractionZone.Anchor, result.Zone);
        Assert.Null(result.ChildIndex);
    }

    [Fact]
    public void Resolve_returns_child_zone_for_child_point()
    {
        var scene = new OverlayScene(
            new Rectangle(16, 16, 64, 64),
            [new Rectangle(104, 16, 64, 64), new Rectangle(192, 16, 64, 64)],
            new Size(288, 96),
            new Point(16, 16));
        var policy = new OverlayHitZonePolicy();

        var result = policy.Resolve(scene, new Point(210, 40));

        Assert.Equal(OverlayInteractionZone.Child, result.Zone);
        Assert.Equal(1, result.ChildIndex);
    }

    [Fact]
    public void Resolve_returns_transparent_zone_for_point_outside_active_bounds()
    {
        var scene = new OverlayScene(
            new Rectangle(16, 16, 64, 64),
            [new Rectangle(104, 16, 64, 64)],
            new Size(200, 96),
            new Point(16, 16));
        var policy = new OverlayHitZonePolicy();

        var result = policy.Resolve(scene, new Point(180, 90));

        Assert.Equal(OverlayInteractionZone.Transparent, result.Zone);
        Assert.Null(result.ChildIndex);
    }
}
