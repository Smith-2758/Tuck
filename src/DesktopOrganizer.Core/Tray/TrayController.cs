using DesktopOrganizer.Core.Bootstrap;

namespace DesktopOrganizer.Core.Tray;

public sealed class TrayController : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly ToolStripMenuItem _pauseItem;
    private readonly ToolStripMenuItem _resumeItem;

    public TrayController(Action openDashboard, CoreLifecycleController lifecycleController, Action exitCore)
    {
        ArgumentNullException.ThrowIfNull(openDashboard);
        ArgumentNullException.ThrowIfNull(lifecycleController);
        ArgumentNullException.ThrowIfNull(exitCore);

        _pauseItem = new ToolStripMenuItem("Pause Core", null, (_, _) =>
        {
            lifecycleController.Pause();
            UpdatePauseState(lifecycleController.IsPaused);
        })
        {
            Enabled = !lifecycleController.IsPaused,
        };
        _resumeItem = new ToolStripMenuItem("Resume Core", null, (_, _) =>
        {
            lifecycleController.Resume();
            UpdatePauseState(lifecycleController.IsPaused);
        })
        {
            Enabled = lifecycleController.IsPaused,
        };

        var menu = new ContextMenuStrip();
        menu.Items.Add(new ToolStripMenuItem("Open Dashboard", null, (_, _) => openDashboard()));
        menu.Items.Add(_pauseItem);
        menu.Items.Add(_resumeItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Exit", null, (_, _) =>
        {
            lifecycleController.RequestExit();
            exitCore();
        }));

        _notifyIcon = new NotifyIcon
        {
            Text = "Desktop Organizer Core",
            Visible = false,
            ContextMenuStrip = menu,
        };
    }

    public static IReadOnlyList<TrayMenuItemDefinition> CreateMenuDefinition(bool isPaused)
    {
        return
        [
            new TrayMenuItemDefinition("Open Dashboard", true),
            new TrayMenuItemDefinition("Pause Core", !isPaused),
            new TrayMenuItemDefinition("Resume Core", isPaused),
            new TrayMenuItemDefinition("Exit", true),
        ];
    }

    public void Show()
    {
        _notifyIcon.Visible = true;
    }

    public void UpdatePauseState(bool isPaused)
    {
        _pauseItem.Enabled = !isPaused;
        _resumeItem.Enabled = isPaused;
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
    }
}
