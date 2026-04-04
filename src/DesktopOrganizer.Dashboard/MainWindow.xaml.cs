using DesktopOrganizer.Dashboard.Services;
using DesktopOrganizer.Dashboard.ViewModels;
using Microsoft.Win32;
using System.Windows;

namespace DesktopOrganizer.Dashboard;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;
    private readonly ShortcutMetadataResolver _shortcutMetadataResolver = new();

    public MainWindow()
    {
        InitializeComponent();
        _viewModel = new MainWindowViewModel(new DashboardConfigService(Environment.GetEnvironmentVariable("DESKTOP_ORGANIZER_CONFIG_PATH")));
        DataContext = _viewModel;
        Loaded += OnLoadedAsync;
    }

    private async void OnLoadedAsync(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoadedAsync;

        try
        {
            await _viewModel.LoadAsync(CancellationToken.None);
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
            await _viewModel.SaveAsync(CancellationToken.None);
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
}
