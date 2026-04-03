namespace DesktopOrganizer.Core.Bootstrap;

public sealed class CoreLifecycleController
{
    public bool IsPaused { get; private set; }

    public bool ExitRequested { get; private set; }

    public void Pause()
    {
        IsPaused = true;
    }

    public void Resume()
    {
        IsPaused = false;
    }

    public void RequestExit()
    {
        ExitRequested = true;
    }
}
