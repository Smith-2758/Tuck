using System.Drawing;

namespace DesktopOrganizer.Core.Overlay;

public interface IOverlayController : IDisposable
{
    event Action<int>? ChildInvoked;

    event EventHandler? Closed;

    bool IsVisible { get; }

    void Show(Point anchorCenter, OverlayDirection direction);

    void Update(Point anchorCenter, OverlayDirection direction);

    void SavePreview(string outputPath);

    void Hide();
}
