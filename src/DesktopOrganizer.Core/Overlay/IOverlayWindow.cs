using System.Drawing;

namespace DesktopOrganizer.Core.Overlay;

public interface IOverlayWindow : IDisposable
{
    event Action<int>? ChildInvoked;

    event EventHandler? Closed;

    bool IsDisposed { get; }

    void Show();

    void UpdateScene(Point anchorCenter, OverlayScene scene);

    void SavePreview(string outputPath);

    void Close();
}
