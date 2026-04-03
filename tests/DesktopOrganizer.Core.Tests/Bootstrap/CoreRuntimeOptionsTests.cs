using DesktopOrganizer.Core.Bootstrap;

namespace DesktopOrganizer.Core.Tests.Bootstrap;

public sealed class CoreRuntimeOptionsTests
{
    [Fact]
    public void Parse_returns_idle_mode_when_no_arguments_are_provided()
    {
        var options = CoreRuntimeOptions.Parse(Array.Empty<string>());

        Assert.Equal(CoreRuntimeMode.Core, options.Mode);
    }

    [Theory]
    [InlineData("core", CoreRuntimeMode.Core)]
    [InlineData("wheel-probe", CoreRuntimeMode.WheelProbe)]
    [InlineData("desktop-probe", CoreRuntimeMode.DesktopProbe)]
    [InlineData("overlay-probe", CoreRuntimeMode.OverlayProbe)]
    [InlineData("m0-demo", CoreRuntimeMode.M0Demo)]
    public void Parse_maps_probe_modes(string rawMode, CoreRuntimeMode expectedMode)
    {
        var options = CoreRuntimeOptions.Parse(new[] { rawMode });

        Assert.Equal(expectedMode, options.Mode);
    }

    [Fact]
    public void Parse_throws_for_unknown_mode()
    {
        var exception = Assert.Throws<ArgumentException>(() => CoreRuntimeOptions.Parse(new[] { "unknown-mode" }));

        Assert.Contains("unknown-mode", exception.Message, StringComparison.Ordinal);
    }
}
