using DesktopOrganizer.Core.Overlay;
using System.Drawing;

namespace DesktopOrganizer.Core.Tests.Overlay;

public sealed class OverlayAnimatedLayoutTests
{
    [Fact]
    public void Build_hides_children_when_overlay_is_collapsed()
    {
        var scene = OverlaySceneFactory.Create(new Rectangle(0, 0, 64, 64), childCount: 2, spacing: 24, padding: 16, direction: OverlayDirection.Right);
        var frame = OverlayAnimatedLayout.Build(scene, [new OverlayDisplayItem("Word", null), new OverlayDisplayItem("Excel", null)], progress: 0f, isExpanded: false);

        Assert.False(frame.ShowChildren);
        Assert.All(frame.Children, child => Assert.Equal(scene.AnchorBounds, child.Bounds));
    }

    [Fact]
    public void Build_keeps_children_hidden_until_expand_animation_advances()
    {
        var scene = OverlaySceneFactory.Create(new Rectangle(0, 0, 64, 64), childCount: 2, spacing: 24, padding: 16, direction: OverlayDirection.Right);
        var frame = OverlayAnimatedLayout.Build(scene, [new OverlayDisplayItem("Word", null), new OverlayDisplayItem("Excel", null)], progress: 0f, isExpanded: true);

        Assert.False(frame.ShowChildren);
        Assert.False(frame.AllowChildInteraction);
        Assert.All(frame.Children, child => Assert.Equal(scene.AnchorBounds, child.Bounds));
    }

    [Fact]
    public void Build_interpolates_children_from_anchor_to_final_positions()
    {
        var scene = OverlaySceneFactory.Create(new Rectangle(0, 0, 64, 64), childCount: 2, spacing: 24, padding: 16, direction: OverlayDirection.Right);
        var frame = OverlayAnimatedLayout.Build(scene, [new OverlayDisplayItem("Word", null), new OverlayDisplayItem("Excel", null)], progress: 0.5f, isExpanded: true);

        Assert.True(frame.ShowChildren);
        Assert.InRange(frame.Children[0].Bounds.Left, scene.AnchorBounds.Left + 1, scene.ChildBounds[0].Left - 1);
        Assert.InRange(frame.Children[1].Bounds.Left, scene.AnchorBounds.Left + 1, scene.ChildBounds[1].Left - 1);
    }

    [Fact]
    public void Build_keeps_children_visible_while_collapse_animation_is_in_progress()
    {
        var scene = OverlaySceneFactory.Create(new Rectangle(0, 0, 64, 64), childCount: 2, spacing: 24, padding: 16, direction: OverlayDirection.Right);
        var frame = OverlayAnimatedLayout.Build(scene, [new OverlayDisplayItem("Word", null), new OverlayDisplayItem("Excel", null)], progress: 0.5f, isExpanded: false);

        Assert.True(frame.ShowChildren);
        Assert.False(frame.AllowChildInteraction);
        Assert.InRange(frame.Children[0].Bounds.Left, scene.AnchorBounds.Left + 1, scene.ChildBounds[0].Left - 1);
        Assert.InRange(frame.Children[1].Bounds.Left, scene.AnchorBounds.Left + 1, scene.ChildBounds[1].Left - 1);
    }
}
