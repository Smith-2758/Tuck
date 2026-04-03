using System.Drawing;

namespace DesktopOrganizer.Core.Overlay;

public sealed record OverlayRenderFrame(
    Rectangle AnchorBounds,
    IReadOnlyList<OverlayRenderItem> Children,
    Size CanvasSize,
    float Progress,
    bool ShowChildren,
    bool AllowChildInteraction);
