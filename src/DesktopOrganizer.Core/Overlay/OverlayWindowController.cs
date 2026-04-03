using System.Drawing;

namespace DesktopOrganizer.Core.Overlay;

public sealed class OverlayWindowController : IOverlayController
{
    private readonly Func<Point, OverlayDirection, IReadOnlyList<OverlayDisplayItem>, IOverlayWindow> _formFactory;
    private IOverlayWindow? _form;

    public OverlayWindowController()
        : this((anchorCenter, direction, items) => new OverlayProbeForm(anchorCenter, direction, items))
    {
    }

    public OverlayWindowController(Func<Point, OverlayDirection, IReadOnlyList<OverlayDisplayItem>, IOverlayWindow> formFactory)
    {
        _formFactory = formFactory;
    }

    public event Action<int>? ChildInvoked;

    public event EventHandler? Closed;

    public bool IsVisible => _form is not null && !_form.IsDisposed;

    public void Show(Point anchorCenter, OverlayDirection direction, IReadOnlyList<OverlayDisplayItem> items)
    {
        if (IsVisible)
        {
            Update(anchorCenter, direction, items);
            return;
        }

        _form = _formFactory(anchorCenter, direction, items);
        _form.ChildInvoked += HandleChildInvoked;
        _form.Closed += HandleFormClosed;
        _form.Show();
    }

    public void Update(Point anchorCenter, OverlayDirection direction, IReadOnlyList<OverlayDisplayItem> items)
    {
        if (!IsVisible)
        {
            Show(anchorCenter, direction, items);
            return;
        }

        _form!.SetItems(items);
        _form!.UpdateScene(anchorCenter, OverlaySceneFactory.Create(new Rectangle(0, 0, 64, 64), Math.Max(items.Count, 1), 24, 16, direction));
    }

    public void SavePreview(string outputPath)
    {
        if (!IsVisible)
        {
            return;
        }

        _form!.SavePreview(outputPath);
    }

    public void Hide()
    {
        if (!IsVisible)
        {
            return;
        }

        _form!.BeginCollapse();
    }

    public void Dispose()
    {
        if (_form is not null)
        {
            _form.ChildInvoked -= HandleChildInvoked;
            _form.Closed -= HandleFormClosed;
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
            _form.Closed -= HandleFormClosed;
            _form = null;
        }

        Closed?.Invoke(this, EventArgs.Empty);
    }
}
