using System.Drawing;

namespace DesktopOrganizer.Core.Overlay;

public sealed class OverlayWindowController : IOverlayController
{
    private readonly Func<Point, OverlayDirection, IReadOnlyList<OverlayDisplayItem>, Rectangle, IOverlayWindow> _formFactory;
    private IOverlayWindow? _form;
    private Point? _lastAnchorCenter;
    private Rectangle? _lastAnchorBounds;
    private OverlayDirection? _lastDirection;
    private IReadOnlyList<OverlayDisplayItem> _lastItems = Array.Empty<OverlayDisplayItem>();

    public OverlayWindowController()
        : this((anchorCenter, direction, items, anchorBounds) => new OverlayProbeForm(anchorCenter, anchorBounds, direction, items))
    {
    }

    public OverlayWindowController(Func<Point, OverlayDirection, IReadOnlyList<OverlayDisplayItem>, Rectangle, IOverlayWindow> formFactory)
    {
        _formFactory = formFactory;
    }

    public event Action<int>? ChildInvoked;

    public event EventHandler? Closed;

    public bool IsVisible => _form is not null && !_form.IsDisposed;

    public void Show(Point anchorCenter, Rectangle anchorBounds, OverlayDirection direction, IReadOnlyList<OverlayDisplayItem> items)
    {
        if (IsVisible)
        {
            Update(anchorCenter, anchorBounds, direction, items);
            return;
        }

        _form = _formFactory(anchorCenter, direction, items, anchorBounds);
        _form.ChildInvoked += HandleChildInvoked;
        _form.Closed += HandleFormClosed;
        RecordState(anchorCenter, anchorBounds, direction, items);
        _form.Show();
    }

    public void Update(Point anchorCenter, Rectangle anchorBounds, OverlayDirection direction, IReadOnlyList<OverlayDisplayItem> items)
    {
        if (!IsVisible)
        {
            Show(anchorCenter, anchorBounds, direction, items);
            return;
        }

        if (_lastAnchorCenter == anchorCenter
            && _lastAnchorBounds == anchorBounds
            && _lastDirection == direction
            && OverlayItemsEqual(_lastItems, items))
        {
            return;
        }

        _form!.SetItems(items);
        _form!.UpdateScene(anchorCenter, OverlaySceneFactory.Create(anchorBounds, Math.Max(items.Count, 1), 24, 16, direction));
        RecordState(anchorCenter, anchorBounds, direction, items);
    }

    public bool ContainsScreenPoint(Point screenPoint)
    {
        return IsVisible && _form!.ContainsScreenPoint(screenPoint);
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

        _lastAnchorCenter = null;
        _lastAnchorBounds = null;
        _lastDirection = null;
        _lastItems = Array.Empty<OverlayDisplayItem>();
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

        _lastAnchorCenter = null;
        _lastAnchorBounds = null;
        _lastDirection = null;
        _lastItems = Array.Empty<OverlayDisplayItem>();

        Closed?.Invoke(this, EventArgs.Empty);
    }

    private void RecordState(Point anchorCenter, Rectangle anchorBounds, OverlayDirection direction, IReadOnlyList<OverlayDisplayItem> items)
    {
        _lastAnchorCenter = anchorCenter;
        _lastAnchorBounds = anchorBounds;
        _lastDirection = direction;
        _lastItems = items.ToArray();
    }

    private static bool OverlayItemsEqual(IReadOnlyList<OverlayDisplayItem> left, IReadOnlyList<OverlayDisplayItem> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        for (var index = 0; index < left.Count; index++)
        {
            if (!string.Equals(left[index].Label, right[index].Label, StringComparison.Ordinal)
                || !string.Equals(left[index].IconPath, right[index].IconPath, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }
}
