using DesktopOrganizer.Core.Overlay;
using System.Drawing;

namespace DesktopOrganizer.Core.Tests.Overlay;

public sealed class OverlayHitZonePolicyTests
{
    [Fact]
    public void Resolve_returns_transparent_zone_for_anchor_point_when_anchor_is_not_rendered()
    {
        var frame = new OverlayRenderFrame(
            new Rectangle(16, 16, 64, 64),
            [new OverlayRenderItem(new Rectangle(104, 16, 64, 64), "Word", null)],
            new Size(200, 96),
            1f,
            true,
            true);
        var policy = new OverlayHitZonePolicy();

        var result = policy.Resolve(frame, new Point(24, 24));

        Assert.Equal(OverlayInteractionZone.Transparent, result.Zone);
        Assert.Null(result.ChildIndex);
    }

    [Fact]
    public void Resolve_returns_child_zone_for_child_point()
    {
        var frame = new OverlayRenderFrame(
            new Rectangle(16, 16, 64, 64),
            [new OverlayRenderItem(new Rectangle(104, 16, 64, 64), "Word", null), new OverlayRenderItem(new Rectangle(192, 16, 64, 64), "Excel", null)],
            new Size(288, 96),
            1f,
            true,
            true);
        var policy = new OverlayHitZonePolicy();

        var result = policy.Resolve(frame, new Point(210, 40));

        Assert.Equal(OverlayInteractionZone.Child, result.Zone);
        Assert.Equal(1, result.ChildIndex);
    }

    [Fact]
    public void Resolve_returns_transparent_zone_for_point_outside_active_bounds()
    {
        var frame = new OverlayRenderFrame(
            new Rectangle(16, 16, 64, 64),
            [new OverlayRenderItem(new Rectangle(104, 16, 64, 64), "Word", null)],
            new Size(200, 96),
            1f,
            true,
            true);
        var policy = new OverlayHitZonePolicy();

        var result = policy.Resolve(frame, new Point(180, 90));

        Assert.Equal(OverlayInteractionZone.Transparent, result.Zone);
        Assert.Null(result.ChildIndex);
    }

    [Fact]
    public void Resolve_returns_transparent_zone_for_child_point_while_overlay_is_hiding()
    {
        var frame = new OverlayRenderFrame(
            new Rectangle(16, 16, 64, 64),
            [new OverlayRenderItem(new Rectangle(104, 16, 64, 64), "Word", null)],
            new Size(200, 96),
            0.5f,
            true,
            false);
        var policy = new OverlayHitZonePolicy();

        var result = policy.Resolve(frame, new Point(120, 40));

        Assert.Equal(OverlayInteractionZone.Transparent, result.Zone);
        Assert.Null(result.ChildIndex);
    }

    [Fact]
    public void Resolve_returns_transparent_zone_for_anchor_point_while_overlay_is_hiding()
    {
        var frame = new OverlayRenderFrame(
            new Rectangle(16, 16, 64, 64),
            [new OverlayRenderItem(new Rectangle(104, 16, 64, 64), "Word", null)],
            new Size(200, 96),
            0.5f,
            true,
            false);
        var policy = new OverlayHitZonePolicy();

        var result = policy.Resolve(frame, new Point(24, 24));

        Assert.Equal(OverlayInteractionZone.Transparent, result.Zone);
        Assert.Null(result.ChildIndex);
    }

    [Fact]
    public void ContainsVisiblePoint_returns_true_for_label_region_when_label_is_visible()
    {
        var frame = new OverlayRenderFrame(
            new Rectangle(16, 16, 64, 64),
            [new OverlayRenderItem(new Rectangle(104, 16, 64, 64), "Word", null, new Rectangle(96, 16, 80, 92))],
            new Size(220, 120),
            1f,
            true,
            true);
        var policy = new OverlayHitZonePolicy();

        var containsVisiblePoint = policy.ContainsVisiblePoint(frame, new Point(120, 96));

        Assert.True(containsVisiblePoint);
    }
}
