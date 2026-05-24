using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Declarative;
using Avalonia.Platform;
using Image2Client.App.ViewModels;
using Image2Client.App.Views;

namespace Image2Client.App;

public sealed class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;
    private readonly Action _quitApplication;
    private bool _forceClose;

    public MainWindow(MainWindowViewModel viewModel, Action quitApplication)
    {
        _viewModel = viewModel;
        _quitApplication = quitApplication;
        _viewModel.AttachOwner(this);
        DataContext = viewModel;
        Title = "Image2Client";
        Width = 1180;
        Height = 780;
        MinWidth = 980;
        MinHeight = 660;
        Icon = AppIcons.WindowIcon;
        Content = new MainWindowView(viewModel);
        Closing += OnClosing;
    }

    public void ShowAndFocus()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    public void Quit()
    {
        _forceClose = true;
        _quitApplication();
    }

    private void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        if (_forceClose || !_viewModel.MinimizeToTrayOnClose)
        {
            return;
        }

        e.Cancel = true;
        Hide();
        _viewModel.Status = "Window hidden. Use the tray/Dock menu to show or quit.";
    }
}
