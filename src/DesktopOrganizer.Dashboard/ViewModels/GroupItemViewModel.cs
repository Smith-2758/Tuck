using System.Windows.Media;

namespace DesktopOrganizer.Dashboard.ViewModels;

public sealed class GroupItemViewModel : ViewModelBase
{
    private string _name;
    private string _targetPath;
    private string? _shortcutPath;
    private string _arguments;
    private string? _workingDirectory;
    private bool _isAnchor;
    private ImageSource? _icon;

    public GroupItemViewModel(string id, string name, string targetPath, string? shortcutPath, string arguments, string? workingDirectory, bool isAnchor, ImageSource? icon = null)
    {
        Id = id;
        _name = name;
        _targetPath = targetPath;
        _shortcutPath = shortcutPath;
        _arguments = arguments;
        _workingDirectory = workingDirectory;
        _isAnchor = isAnchor;
        _icon = icon;
    }

    public string Id { get; }

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public string TargetPath
    {
        get => _targetPath;
        set => SetProperty(ref _targetPath, value);
    }

    public string? ShortcutPath
    {
        get => _shortcutPath;
        set => SetProperty(ref _shortcutPath, value);
    }

    public string Arguments
    {
        get => _arguments;
        set => SetProperty(ref _arguments, value);
    }

    public string? WorkingDirectory
    {
        get => _workingDirectory;
        set => SetProperty(ref _workingDirectory, value);
    }

    public bool IsAnchor
    {
        get => _isAnchor;
        set => SetProperty(ref _isAnchor, value);
    }

    public ImageSource? Icon
    {
        get => _icon;
        set => SetProperty(ref _icon, value);
    }
}
