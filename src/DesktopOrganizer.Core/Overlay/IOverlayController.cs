using System.Drawing;

namespace DesktopOrganizer.Core.Overlay;

public interface IOverlayController : IDisposable
{
    event Action<int>? ChildInvoked;

    event EventHandler? Closed;

    bool IsVisible { get; }

    void Show(Point anchorCenter, Rectangle anchorBounds, OverlayDirection direction, IReadOnlyList<OverlayDisplayItem> items);

    void Update(Point anchorCenter, Rectangle anchorBounds, OverlayDirection direction, IReadOnlyList<OverlayDisplayItem> items);

    bool ContainsScreenPoint(Point screenPoint);

    void SavePreview(string outputPath);

    void Hide();
}
