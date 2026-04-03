namespace DesktopOrganizer.Core.Desktop;

public sealed record DesktopIconSnapshot(
    string DisplayName,
    string FullPath,
    int Left,
    int Top,
    int Width,
    int Height)
{
    public bool Contains(int screenX, int screenY)
    {
        return screenX >= Left
            && screenX < Left + Width
            && screenY >= Top
            && screenY < Top + Height;
    }
}
