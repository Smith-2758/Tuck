using System.Windows.Media;

namespace DesktopOrganizer.Dashboard.ViewModels;

public sealed class GroupListItemViewModel : ViewModelBase
{
    private string _name;
    private bool _enabled;
    private string _statusLabel;
    private ImageSource? _anchorIcon;

    public GroupListItemViewModel(string id, string name, bool enabled, string statusLabel, ImageSource? anchorIcon = null)
    {
        Id = id;
        _name = name;
        _enabled = enabled;
        _statusLabel = statusLabel;
        _anchorIcon = anchorIcon;
    }

    public string Id { get; }

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public bool Enabled
    {
        get => _enabled;
        set => SetProperty(ref _enabled, value);
    }

    public string StatusLabel
    {
        get => _statusLabel;
        set => SetProperty(ref _statusLabel, value);
    }

    public ImageSource? AnchorIcon
    {
        get => _anchorIcon;
        set => SetProperty(ref _anchorIcon, value);
    }
}
