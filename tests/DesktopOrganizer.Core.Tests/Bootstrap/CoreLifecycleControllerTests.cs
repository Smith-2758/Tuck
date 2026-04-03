using DesktopOrganizer.Core.Bootstrap;

namespace DesktopOrganizer.Core.Tests.Bootstrap;

public sealed class CoreLifecycleControllerTests
{
    [Fact]
    public void Pause_marks_core_as_paused()
    {
        var controller = new CoreLifecycleController();

        controller.Pause();

        Assert.True(controller.IsPaused);
    }

    [Fact]
    public void Resume_marks_core_as_running()
    {
        var controller = new CoreLifecycleController();
        controller.Pause();

        controller.Resume();

        Assert.False(controller.IsPaused);
    }

    [Fact]
    public void RequestExit_marks_exit_as_requested()
    {
        var controller = new CoreLifecycleController();

        controller.RequestExit();

        Assert.True(controller.ExitRequested);
    }
}
