using DesktopOrganizer.Core.Overlay;
using System.Drawing;

namespace DesktopOrganizer.Core.Tests.Overlay;

public sealed class OverlayHitTesterTests
{
    [Fact]
    public void ResolveChildIndex_returns_index_when_point_hits_child_bounds()
    {
        var childBounds = new[]
        {
            new Rectangle(88, 0, 64, 64),
            new Rectangle(176, 0, 64, 64),
            new Rectangle(264, 0, 64, 64),
        };

        var childIndex = OverlayHitTester.ResolveChildIndex(childBounds, new Point(190, 32));

        Assert.Equal(1, childIndex);
    }

    [Fact]
    public void ResolveChildIndex_returns_null_when_point_is_outside_child_bounds()
    {
        var childBounds = new[]
        {
            new Rectangle(88, 0, 64, 64),
            new Rectangle(176, 0, 64, 64),
            new Rectangle(264, 0, 64, 64),
        };

        var childIndex = OverlayHitTester.ResolveChildIndex(childBounds, new Point(10, 120));

        Assert.Null(childIndex);
    }
}
