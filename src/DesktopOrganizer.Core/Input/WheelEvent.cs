namespace DesktopOrganizer.Core.Input;

public sealed record WheelEvent(int ScreenX, int ScreenY, int Delta, DateTimeOffset Timestamp)
{
    public static WheelEvent FromRawMouseData(uint mouseData, int screenX, int screenY, DateTimeOffset timestamp)
    {
        var signedDelta = (short)((mouseData >> 16) & 0xFFFF);
        return new WheelEvent(screenX, screenY, signedDelta, timestamp);
    }
}
