namespace DesktopOrganizer.Core.Overlay;

public static class OverlayAnimationProgress
{
    public static float Advance(float currentProgress, TimeSpan elapsed, TimeSpan duration)
    {
        if (duration <= TimeSpan.Zero)
        {
            return 1f;
        }

        var nextProgress = currentProgress + (float)(elapsed.TotalMilliseconds / duration.TotalMilliseconds);
        return Math.Clamp(nextProgress, 0f, 1f);
    }

    public static float EaseOutCubic(float progress)
    {
        var clamped = Math.Clamp(progress, 0f, 1f);
        var inverse = 1f - clamped;
        return 1f - (inverse * inverse * inverse);
    }
}
