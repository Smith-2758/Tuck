namespace DesktopOrganizer.Core.Desktop;

public static class DesktopHitTester
{
    public static DesktopIconSnapshot? HitTest(IEnumerable<DesktopIconSnapshot> icons, int screenX, int screenY)
    {
        foreach (var icon in icons)
        {
            if (icon.Contains(screenX, screenY))
            {
                return icon;
            }
        }

        return null;
    }
}
