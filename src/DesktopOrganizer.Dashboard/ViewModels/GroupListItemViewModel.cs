namespace DesktopOrganizer.Dashboard.ViewModels;

public sealed class GroupListItemViewModel : ViewModelBase
{
    private string _name;
    private bool _enabled;
    private string _statusLabel;

    public GroupListItemViewModel(string id, string name, bool enabled, string statusLabel)
    {
        Id = id;
        _name = name;
        _enabled = enabled;
        _statusLabel = statusLabel;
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
}
