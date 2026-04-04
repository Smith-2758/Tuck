using DesktopOrganizer.Dashboard.Services;
using DesktopOrganizer.Dashboard.ViewModels;
using DesktopOrganizer.Shared.Configuration;
using Microsoft.Win32;
using System.IO;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace DesktopOrganizer.Dashboard;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;
    private readonly ShortcutMetadataResolver _shortcutMetadataResolver = new();
    private readonly DispatcherTimer _configReloadTimer;
    private readonly DispatcherTimer _autoSaveTimer;
    private GroupItemViewModel? _draggedItem;
    private Point _dragStartPoint;
    private FileSystemWatcher? _configWatcher;
    private bool _isReloadingConfig;
    private bool _isSavingConfig;
    private DateTimeOffset _ignoreConfigChangesUntil;

    public MainWindow()
    {
        InitializeComponent();
        _viewModel = new MainWindowViewModel(
            new DashboardConfigService(Environment.GetEnvironmentVariable("DESKTOP_ORGANIZER_CONFIG_PATH")),
            _shortcutMetadataResolver);
        _configReloadTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(250),
        };
        _configReloadTimer.Tick += ConfigReloadTimer_Tick;
        _autoSaveTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(400),
        };
        _autoSaveTimer.Tick += AutoSaveTimer_Tick;
        DataContext = _viewModel;
        _viewModel.PropertyChanged += ViewModel_PropertyChanged;
        Loaded += OnLoadedAsync;
        Closed += OnClosed;
    }

    private async void OnLoadedAsync(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoadedAsync;

        try
        {
            await _viewModel.LoadAsync(CancellationToken.None);
            StartConfigWatcher();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Desktop Organizer 配置加载失败", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void CreateGroup_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _viewModel.CreateGroup();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Desktop Organizer 操作失败", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void DeleteGroup_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _viewModel.DeleteSelectedGroup();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Desktop Organizer 操作失败", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void SaveChanges_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await SaveConfigAsync(CancellationToken.None);
            MessageBox.Show(this, "配置已保存。", "Desktop Organizer", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Desktop Organizer 保存失败", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void AddItem_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var dialog = new OpenFileDialog
            {
                Filter = "快捷方式文件 (*.lnk)|*.lnk",
                Multiselect = false,
                CheckFileExists = true,
                Title = "选择要添加的快捷方式",
            };

            if (dialog.ShowDialog(this) != true)
            {
                return;
            }

            var draft = _shortcutMetadataResolver.Resolve(dialog.FileName);
            _viewModel.AddItem(draft);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "添加快捷方式失败", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void RemoveItem_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _viewModel.RemoveSelectedItem();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "移除应用失败", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void MoveItemUp_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _viewModel.MoveSelectedItemUp();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "应用排序失败", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void MoveItemDown_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _viewModel.MoveSelectedItemDown();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "应用排序失败", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ItemsListBox_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _dragStartPoint = e.GetPosition(ItemsListBox);
        _draggedItem = FindAncestor<ListBoxItem>(e.OriginalSource as DependencyObject)?.DataContext as GroupItemViewModel;
    }

    private void ItemsListBox_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || _draggedItem is null)
        {
            return;
        }

        var currentPosition = e.GetPosition(ItemsListBox);
        var diff = _dragStartPoint - currentPosition;

        if (Math.Abs(diff.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(diff.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }

        var data = new DataObject(typeof(GroupItemViewModel), _draggedItem);
        DragDrop.DoDragDrop(ItemsListBox, data, DragDropEffects.Move);
        _draggedItem = null;
    }

    private void ItemsListBox_DragOver(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(typeof(GroupItemViewModel)))
        {
            e.Effects = DragDropEffects.None;
            return;
        }

        e.Effects = DragDropEffects.Move;
        e.Handled = true;
    }

    private void ItemsListBox_Drop(object sender, DragEventArgs e)
    {
        if (_draggedItem is null)
        {
            return;
        }

        var targetIndex = GetDropIndex(e);
        if (targetIndex >= 0)
        {
            _viewModel.MoveItemToIndex(_draggedItem, targetIndex);
        }

        _draggedItem = null;
    }

    private int GetDropIndex(DragEventArgs e)
    {
        var position = e.GetPosition(ItemsListBox);

        for (var i = 0; i < ItemsListBox.Items.Count; i++)
        {
            var container = ItemsListBox.ItemContainerGenerator.ContainerFromIndex(i);
            if (container is not ListBoxItem item)
            {
                continue;
            }

            var topLeft = item.TranslatePoint(new Point(0, 0), ItemsListBox);
            if (position.Y < topLeft.Y + item.ActualHeight / 2)
            {
                return i;
            }
        }

        return ItemsListBox.Items.Count - 1;
    }

    private void StartConfigWatcher()
    {
        if (_configWatcher is not null)
        {
            return;
        }

        var configDirectory = Path.GetDirectoryName(_viewModel.ConfigPath);
        var configFileName = Path.GetFileName(_viewModel.ConfigPath);
        if (string.IsNullOrWhiteSpace(configDirectory) || string.IsNullOrWhiteSpace(configFileName) || !Directory.Exists(configDirectory))
        {
            return;
        }

        _configWatcher = new FileSystemWatcher(configDirectory, configFileName)
        {
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.CreationTime,
            EnableRaisingEvents = true,
        };

        _configWatcher.Changed += ConfigWatcher_Changed;
        _configWatcher.Created += ConfigWatcher_Changed;
        _configWatcher.Renamed += ConfigWatcher_Renamed;
    }

    private async void ConfigReloadTimer_Tick(object? sender, EventArgs e)
    {
        _configReloadTimer.Stop();

        if (_isReloadingConfig || _isSavingConfig)
        {
            _configReloadTimer.Start();
            return;
        }

        try
        {
            _isReloadingConfig = true;
            await _viewModel.LoadAsync(CancellationToken.None);
        }
        catch (Exception ex) when (ex is IOException or ConfigStoreException)
        {
            _configReloadTimer.Start();
        }
        finally
        {
            _isReloadingConfig = false;
        }
    }

    private async void AutoSaveTimer_Tick(object? sender, EventArgs e)
    {
        _autoSaveTimer.Stop();

        if (_isReloadingConfig || _isSavingConfig || !_viewModel.HasPendingChanges)
        {
            if (_viewModel.HasPendingChanges)
            {
                _autoSaveTimer.Start();
            }

            return;
        }

        try
        {
            await SaveConfigAsync(CancellationToken.None);
        }
        catch (Exception ex) when (ex is IOException or ConfigStoreException)
        {
            _autoSaveTimer.Start();
        }
    }

    private void ConfigWatcher_Changed(object sender, FileSystemEventArgs e)
    {
        if (_isSavingConfig || DateTimeOffset.UtcNow < _ignoreConfigChangesUntil)
        {
            return;
        }

        Dispatcher.InvokeAsync(ScheduleConfigReload);
    }

    private void ConfigWatcher_Renamed(object sender, RenamedEventArgs e)
    {
        if (_isSavingConfig || DateTimeOffset.UtcNow < _ignoreConfigChangesUntil)
        {
            return;
        }

        Dispatcher.InvokeAsync(ScheduleConfigReload);
    }

    private void ScheduleConfigReload()
    {
        _configReloadTimer.Stop();
        _configReloadTimer.Start();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _configReloadTimer.Stop();
        _autoSaveTimer.Stop();
        _viewModel.PropertyChanged -= ViewModel_PropertyChanged;

        if (_configWatcher is null)
        {
            FlushPendingConfigChanges();
            return;
        }

        _configWatcher.Changed -= ConfigWatcher_Changed;
        _configWatcher.Created -= ConfigWatcher_Changed;
        _configWatcher.Renamed -= ConfigWatcher_Renamed;
        _configWatcher.Dispose();
        _configWatcher = null;
        FlushPendingConfigChanges();
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (!string.Equals(e.PropertyName, nameof(MainWindowViewModel.HasPendingChanges), StringComparison.Ordinal)
            || !_viewModel.HasPendingChanges)
        {
            return;
        }

        ScheduleAutoSave();
    }

    private void ScheduleAutoSave()
    {
        _autoSaveTimer.Stop();
        _autoSaveTimer.Start();
    }

    private async Task SaveConfigAsync(CancellationToken cancellationToken)
    {
        _autoSaveTimer.Stop();
        _isSavingConfig = true;

        try
        {
            await _viewModel.SaveAsync(cancellationToken);
            _ignoreConfigChangesUntil = DateTimeOffset.UtcNow.AddMilliseconds(600);
        }
        finally
        {
            _isSavingConfig = false;
        }
    }

    private void FlushPendingConfigChanges()
    {
        if (!_viewModel.HasPendingChanges)
        {
            return;
        }

        try
        {
            SaveConfigAsync(CancellationToken.None).GetAwaiter().GetResult();
        }
        catch
        {
        }
    }

    private static T? FindAncestor<T>(DependencyObject? dependencyObject)
        where T : DependencyObject
    {
        while (dependencyObject is not null)
        {
            if (dependencyObject is T typedAncestor)
            {
                return typedAncestor;
            }

            dependencyObject = VisualTreeHelper.GetParent(dependencyObject);
        }

        return null;
    }
}
