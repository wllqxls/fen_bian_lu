using System.Windows;
using ResolutionSwitcher.QuickSlots;
using Forms = System.Windows.Forms;
using Path = System.IO.Path;

namespace ResolutionSwitcher.Tray;

public sealed class TrayService : IDisposable
{
    private readonly MainWindow _mainWindow;
    private readonly QuickSlotStore _quickSlotStore;
    private readonly Forms.NotifyIcon _notifyIcon;
    private readonly System.Drawing.Icon _icon;
    private bool _disposed;

    public TrayService(MainWindow mainWindow, QuickSlotStore quickSlotStore)
    {
        _mainWindow = mainWindow;
        _quickSlotStore = quickSlotStore;
        _icon = new System.Drawing.Icon(Path.Combine(AppContext.BaseDirectory, "Assets", "app-icon.ico"));

        _notifyIcon = new Forms.NotifyIcon
        {
            Icon = _icon,
            Text = "分辨率切换器",
            Visible = true
        };
        _notifyIcon.DoubleClick += (_, _) => _mainWindow.Dispatcher.Invoke(_mainWindow.ShowFromTray);
        RefreshMenu();
    }

    public void RefreshMenu()
    {
        var menu = new Forms.ContextMenuStrip();

        var openItem = new Forms.ToolStripMenuItem("打开主窗口");
        openItem.Click += (_, _) => _mainWindow.Dispatcher.Invoke(_mainWindow.ShowFromTray);
        menu.Items.Add(openItem);
        menu.Items.Add(new Forms.ToolStripSeparator());

        foreach (var slot in _quickSlotStore.GetConfiguredSlots())
        {
            var slotItem = new Forms.ToolStripMenuItem(slot.DisplayLabel);
            slotItem.Click += (_, _) => _mainWindow.Dispatcher.Invoke(() => _mainWindow.ApplyQuickSlot(slot));
            menu.Items.Add(slotItem);
        }

        menu.Items.Add(new Forms.ToolStripSeparator());
        var exitItem = new Forms.ToolStripMenuItem("退出程序");
        exitItem.Click += (_, _) => _mainWindow.Dispatcher.Invoke(_mainWindow.RequestExit);
        menu.Items.Add(exitItem);

        _notifyIcon.ContextMenuStrip?.Dispose();
        _notifyIcon.ContextMenuStrip = menu;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _notifyIcon.Visible = false;
        _notifyIcon.ContextMenuStrip?.Dispose();
        _notifyIcon.Dispose();
        _icon.Dispose();
        _disposed = true;
    }
}
