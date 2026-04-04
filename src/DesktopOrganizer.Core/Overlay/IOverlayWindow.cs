using System.Drawing;

namespace DesktopOrganizer.Core.Overlay;

public interface IOverlayWindow : IDisposable
{
    event Action<int>? ChildInvoked;

    event EventHandler? Closed;

    bool IsDisposed { get; }

    void Show();

    void SetItems(IReadOnlyList<OverlayDisplayItem> items);

    void UpdateScene(Point anchorCenter, OverlayScene scene);

    bool ContainsScreenPoint(Point screenPoint);

    void SavePreview(string outputPath);

    void BeginCollapse();

    void Close();
}
