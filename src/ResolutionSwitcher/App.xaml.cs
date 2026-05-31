using System.Windows;
using ResolutionSwitcher.Display;
using ResolutionSwitcher.QuickSlots;
using ResolutionSwitcher.Tray;

namespace ResolutionSwitcher;

public partial class App : System.Windows.Application
{
    private TrayService? _trayService;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        ShutdownMode = ShutdownMode.OnMainWindowClose;

        IDisplayService displayService = new WindowsDisplayService();
        var quickSlotStore = QuickSlotStore.CreateDefault();

        var mainWindow = new MainWindow(displayService, quickSlotStore);
        _trayService = new TrayService(mainWindow, quickSlotStore);
        mainWindow.AttachTrayService(_trayService);
        MainWindow = mainWindow;
        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _trayService?.Dispose();
        base.OnExit(e);
    }
}
