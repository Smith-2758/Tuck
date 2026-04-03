using System.Drawing;

namespace DesktopOrganizer.Core.Overlay;

public sealed class OverlayWindowController : IOverlayController
{
    private readonly Func<Point, OverlayDirection, OverlayProbeForm> _formFactory;
    private OverlayProbeForm? _form;

    public OverlayWindowController()
        : this((anchorCenter, direction) => new OverlayProbeForm(anchorCenter, direction))
    {
    }

    public OverlayWindowController(Func<Point, OverlayDirection, OverlayProbeForm> formFactory)
    {
        _formFactory = formFactory;
    }

    public event Action<int>? ChildInvoked;

    public bool IsVisible => _form is not null && !_form.IsDisposed;

    public void Show(Point anchorCenter, OverlayDirection direction)
    {
        if (IsVisible)
        {
            return;
        }

        _form = _formFactory(anchorCenter, direction);
        _form.ChildInvoked += HandleChildInvoked;
        _form.FormClosed += HandleFormClosed;
        _form.Show();
    }

    public void Update(Point anchorCenter, OverlayDirection direction)
    {
        if (!IsVisible)
        {
            Show(anchorCenter, direction);
            return;
        }

        _form!.UpdateScene(anchorCenter, OverlaySceneFactory.Create(new Rectangle(0, 0, 64, 64), 3, 24, 16, direction));
    }

    public void Hide()
    {
        if (!IsVisible)
        {
            return;
        }

        _form!.Close();
    }

    public void Dispose()
    {
        if (_form is not null)
        {
            _form.ChildInvoked -= HandleChildInvoked;
            _form.FormClosed -= HandleFormClosed;
            _form.Dispose();
            _form = null;
        }
    }

    private void HandleChildInvoked(int childIndex)
    {
        ChildInvoked?.Invoke(childIndex);
    }

    private void HandleFormClosed(object? sender, EventArgs e)
    {
        if (_form is not null)
        {
            _form.ChildInvoked -= HandleChildInvoked;
            _form.FormClosed -= HandleFormClosed;
            _form = null;
        }
    }
}
