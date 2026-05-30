using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Image2Client.App.Services;
using Image2Client.App.ViewModels;
using Image2Client.Core.Configuration;
using Image2Client.Core.History;
using Image2Client.Core.OpenAI;
using Image2Client.Core.SingleInstance;

namespace Image2Client.App;

public sealed class App : Application
{
    private SingleInstanceGuard? _singleInstanceGuard;
    private MainWindow? _mainWindow;
    private TrayIcon? _trayIcon;

    public override void Initialize()
    {
        Dispatcher.UIThread.UnhandledException += (_, e) =>
        {
            e.Handled = true;
            if (_mainWindow?.DataContext is MainWindowViewModel vm)
            {
                vm.Status = e.Exception.Message;
            }
        };

        Styles.Add(new FluentTheme());
        RequestedThemeVariant = ThemeVariant.Light;
    }

    public override async void OnFrameworkInitializationCompleted()
    {
        var paths = AppPaths.CreateDefault();
        var configStore = new JsonConfigStore(paths);
        var config = await configStore.LoadAsync();

        if (!config.AllowMultipleInstances)
        {
            _singleInstanceGuard = SingleInstanceGuard.Create("Image2Client.SingleInstance");
            if (!_singleInstanceGuard.OwnsInstance)
            {
                try
                {
                    await SingleInstanceGuard.NotifyExistingInstanceAsync("Image2Client.SingleInstance");
                }
                catch
                {
                }

                if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime duplicateLifetime)
                {
                    duplicateLifetime.Shutdown();
                }

                return;
            }
        }

        var vm = new MainWindowViewModel(
            configStore,
            new OpenAiImageClient(new HttpClient { Timeout = TimeSpan.FromMinutes(5) }),
            new FileDialogService(),
            config,
            new HistoryStore(paths.HistoryDirectory));

        _mainWindow = new MainWindow(vm, ShutdownApplication);
        SetupTray();

        if (_singleInstanceGuard is not null)
        {
            _singleInstanceGuard.ActivationRequested += () =>
                Avalonia.Threading.Dispatcher.UIThread.Post(() => _mainWindow?.ShowAndFocus());
            _singleInstanceGuard.StartActivationServer();
        }

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = _mainWindow;
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            _mainWindow.Show();
            desktop.Exit += async (_, _) =>
            {
                if (_singleInstanceGuard is not null)
                {
                    await _singleInstanceGuard.DisposeAsync();
                }
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void SetupTray()
    {
        if (_mainWindow is null)
        {
            return;
        }

        var show = new NativeMenuItem("Show");
        show.Click += (_, _) => _mainWindow.ShowAndFocus();
        var quit = new NativeMenuItem("Quit");
        quit.Click += (_, _) => ShutdownApplication();
        var menu = new NativeMenu { Items = { show, quit } };

        _trayIcon = new TrayIcon
        {
            Icon = AppIcons.WindowIcon,
            ToolTipText = "Image2Client",
            Menu = menu,
            IsVisible = true
        };
        _trayIcon.Clicked += (_, _) => _mainWindow.ShowAndFocus();
        TrayIcon.SetIcons(this, new TrayIcons { _trayIcon });
    }

    private void ShutdownApplication()
    {
        if (_trayIcon is not null)
        {
            _trayIcon.IsVisible = false;
            TrayIcon.SetIcons(this, []);
            _trayIcon.Dispose();
            _trayIcon = null;
        }

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.Shutdown();
        }
    }
}

internal static class AppIcons
{
    private static WindowIcon? _windowIcon;

    public static WindowIcon WindowIcon =>
        _windowIcon ??= new WindowIcon(AssetLoader.Open(new Uri("avares://Image2Client/Assets/AppIcon.png")));
}
