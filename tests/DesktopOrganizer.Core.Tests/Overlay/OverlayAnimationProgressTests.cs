using DesktopOrganizer.Core.Overlay;

namespace DesktopOrganizer.Core.Tests.Overlay;

public sealed class OverlayAnimationProgressTests
{
    [Fact]
    public void Advance_clamps_progress_to_one()
    {
        var progress = OverlayAnimationProgress.Advance(0.85f, elapsed: TimeSpan.FromMilliseconds(60), duration: TimeSpan.FromMilliseconds(180));

        Assert.Equal(1f, progress);
    }

    [Fact]
    public void EaseOut_moves_faster_than_linear_in_the_first_half()
    {
        var eased = OverlayAnimationProgress.EaseOutCubic(0.5f);

        Assert.True(eased > 0.5f);
        Assert.True(eased < 1f);
    }
}
