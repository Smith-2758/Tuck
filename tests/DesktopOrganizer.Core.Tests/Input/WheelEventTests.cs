using DesktopOrganizer.Core.Input;

namespace DesktopOrganizer.Core.Tests.Input;

public sealed class WheelEventTests
{
    [Theory]
    [InlineData((short)120)]
    [InlineData((short)-120)]
    [InlineData((short)240)]
    public void FromRawMouseData_extracts_signed_delta(short wheelDelta)
    {
        var timestamp = new DateTimeOffset(2026, 4, 3, 13, 30, 0, TimeSpan.Zero);
        var mouseData = ((uint)(ushort)wheelDelta) << 16;

        var wheelEvent = WheelEvent.FromRawMouseData(mouseData, 640, 480, timestamp);

        Assert.Equal(wheelDelta, wheelEvent.Delta);
        Assert.Equal(640, wheelEvent.ScreenX);
        Assert.Equal(480, wheelEvent.ScreenY);
        Assert.Equal(timestamp, wheelEvent.Timestamp);
    }
}
