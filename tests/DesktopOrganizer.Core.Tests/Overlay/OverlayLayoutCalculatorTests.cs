using DesktopOrganizer.Core.Overlay;
using System.Drawing;

namespace DesktopOrganizer.Core.Tests.Overlay;

public sealed class OverlayLayoutCalculatorTests
{
    [Fact]
    public void Calculate_returns_rightward_children_when_direction_is_right()
    {
        var anchor = new Rectangle(0, 0, 64, 64);

        var children = OverlayLayoutCalculator.Calculate(anchor, 3, 24, OverlayDirection.Right);

        Assert.Equal(new Rectangle(88, 0, 64, 64), children[0]);
        Assert.Equal(new Rectangle(176, 0, 64, 64), children[1]);
        Assert.Equal(new Rectangle(264, 0, 64, 64), children[2]);
    }

    [Fact]
    public void Calculate_returns_leftward_children_when_direction_is_left()
    {
        var anchor = new Rectangle(300, 0, 64, 64);

        var children = OverlayLayoutCalculator.Calculate(anchor, 3, 24, OverlayDirection.Left);

        Assert.Equal(new Rectangle(212, 0, 64, 64), children[0]);
        Assert.Equal(new Rectangle(124, 0, 64, 64), children[1]);
        Assert.Equal(new Rectangle(36, 0, 64, 64), children[2]);
    }

    [Fact]
    public void Calculate_returns_centered_children_when_direction_is_center()
    {
        var anchor = new Rectangle(200, 0, 64, 64);

        var children = OverlayLayoutCalculator.Calculate(anchor, 3, 24, OverlayDirection.Center);

        Assert.Equal(new Rectangle(112, 0, 64, 64), children[0]);
        Assert.Equal(new Rectangle(200, 0, 64, 64), children[1]);
        Assert.Equal(new Rectangle(288, 0, 64, 64), children[2]);
    }
}
