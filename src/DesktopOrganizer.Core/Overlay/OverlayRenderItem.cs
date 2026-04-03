using System.Drawing;

namespace DesktopOrganizer.Core.Overlay;

public sealed record OverlayRenderItem(Rectangle Bounds, string Label, string? IconPath);
