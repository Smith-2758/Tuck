using DesktopOrganizer.Dashboard.Services;
using DesktopOrganizer.Dashboard.ViewModels;
using System.Windows;

namespace DesktopOrganizer.Dashboard;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;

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
            MessageBox.Show(this, ex.Message, "Dashboard Config Load Failed", MessageBoxButton.OK, MessageBoxImage.Error);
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
            MessageBox.Show(this, ex.Message, "Dashboard Action Failed", MessageBoxButton.OK, MessageBoxImage.Error);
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
            MessageBox.Show(this, ex.Message, "Dashboard Action Failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void SaveChanges_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await _viewModel.SaveAsync(CancellationToken.None);
            MessageBox.Show(this, "Configuration saved.", "Dashboard", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Dashboard Save Failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
