using DesktopOrganizer.Core.Overlay;
using System.Drawing;

namespace DesktopOrganizer.Core.Tests.Overlay;

public sealed class OverlaySceneFactoryTests
{
    [Fact]
    public void Create_builds_normalized_scene_from_anchor_and_direction()
    {
        var scene = OverlaySceneFactory.Create(new Rectangle(0, 0, 64, 64), childCount: 3, spacing: 24, padding: 16, direction: OverlayDirection.Left);

        Assert.Equal(new Rectangle(280, 16, 64, 64), scene.AnchorBounds);
        Assert.Equal(new Rectangle(192, 16, 64, 64), scene.ChildBounds[0]);
        Assert.Equal(new Rectangle(104, 16, 64, 64), scene.ChildBounds[1]);
        Assert.Equal(new Rectangle(16, 16, 64, 64), scene.ChildBounds[2]);
        Assert.Equal(new Size(360, 96), scene.CanvasSize);
    }
}
