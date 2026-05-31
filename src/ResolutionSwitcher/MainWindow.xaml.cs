using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using ResolutionSwitcher.Display;
using ResolutionSwitcher.QuickSlots;
using ResolutionSwitcher.Tray;
using WpfControls = System.Windows.Controls;
using WpfMessageBox = System.Windows.MessageBox;

namespace ResolutionSwitcher;

public partial class MainWindow : Window
{
    private readonly IDisplayService _displayService;
    private readonly QuickSlotStore _quickSlotStore;
    private IReadOnlyList<DisplayMode> _availableModes = [];
    private TrayService? _trayService;
    private bool _isRefreshingQuickSlots;
    private bool _isRefreshingSlotCount;

    public MainWindow(IDisplayService displayService, QuickSlotStore quickSlotStore)
    {
        InitializeComponent();
        _displayService = displayService;
        _quickSlotStore = quickSlotStore;
        Loaded += OnLoaded;
        StateChanged += OnStateChanged;
    }

    public void AttachTrayService(TrayService trayService)
    {
        _trayService = trayService;
    }

    public void RequestExit()
    {
        Close();
    }

    public void ShowFromTray()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    public bool ApplyQuickSlot(QuickSlot slot)
    {
        var result = _displayService.ApplyMode(slot.DeviceName, slot.ToDisplayMode());

        SetStatus(result.Message);
        RefreshCurrentMode();

        if (!result.IsSuccess)
        {
            WpfMessageBox.Show(this, result.Message, "应用失败", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        return result.IsSuccess;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        InitializeQuickSlotCountControl();
        LoadDisplays();
        _trayService?.RefreshMenu();
    }

    private void OnStateChanged(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Minimized)
        {
            Hide();
            SetStatus("已隐藏到右下角托盘");
        }
    }

    private void DisplayComboBox_OnSelectionChanged(object sender, WpfControls.SelectionChangedEventArgs e)
    {
        RefreshModesForSelectedDisplay();
    }

    private void QuickSlotResolutionComboBox_OnSelectionChanged(object sender, WpfControls.SelectionChangedEventArgs e)
    {
        if (_isRefreshingQuickSlots || sender is not WpfControls.ComboBox comboBox || comboBox.Tag is not QuickSlotRowViewModel slot)
        {
            return;
        }

        RefreshRefreshRates(slot, null);
        SaveQuickSlotRow(slot);
    }

    private void QuickSlotRefreshRateComboBox_OnSelectionChanged(object sender, WpfControls.SelectionChangedEventArgs e)
    {
        if (_isRefreshingQuickSlots || sender is not WpfControls.ComboBox comboBox || comboBox.Tag is not QuickSlotRowViewModel slot)
        {
            return;
        }

        SaveQuickSlotRow(slot);
    }

    private void ApplyQuickSlotButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (sender is not WpfControls.Button button || button.Tag is not QuickSlotRowViewModel slot)
        {
            return;
        }

        if (!TryCreateModeFromSlot(slot, out var display, out var mode))
        {
            SetStatus("请先选择可用的分辨率和刷新率");
            return;
        }

        _quickSlotStore.SaveSlot(slot.SlotNumber, display, mode);
        _trayService?.RefreshMenu();
        ApplyQuickSlot(QuickSlot.Create(slot.SlotNumber, display, mode));
    }

    private void QuickSlotCountComboBox_OnSelectionChanged(object sender, WpfControls.SelectionChangedEventArgs e)
    {
        if (_isRefreshingSlotCount || QuickSlotCountComboBox.SelectedItem is not int slotCount)
        {
            return;
        }

        _quickSlotStore.SetActiveSlotCount(slotCount);
        RefreshQuickSlotRows();
        _trayService?.RefreshMenu();
        SetStatus($"快捷数量已设置为 {slotCount}");
    }

    private void InitializeQuickSlotCountControl()
    {
        _isRefreshingSlotCount = true;
        QuickSlotCountComboBox.ItemsSource = Enumerable.Range(1, QuickSlotStore.MaxSlotCount).ToList();
        QuickSlotCountComboBox.SelectedItem = _quickSlotStore.GetActiveSlotCount();
        _isRefreshingSlotCount = false;
    }

    private void LoadDisplays()
    {
        try
        {
            var displays = _displayService.GetDisplays();
            DisplayComboBox.ItemsSource = displays;
            DisplayComboBox.SelectedItem = displays.FirstOrDefault(display => display.IsPrimary) ?? displays.FirstOrDefault();
            SetStatus(displays.Count == 0 ? "没有找到可用显示器" : "准备就绪");
        }
        catch (Exception ex)
        {
            SetStatus("读取显示器失败");
            WpfMessageBox.Show(this, ex.Message, "显示器错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void RefreshModesForSelectedDisplay()
    {
        if (DisplayComboBox.SelectedItem is not DisplayDevice display)
        {
            _availableModes = [];
            CurrentModeTextBlock.Text = "未选择显示器";
            QuickSlotsItemsControl.ItemsSource = Array.Empty<QuickSlotRowViewModel>();
            return;
        }

        _availableModes = _displayService.GetModes(display.DeviceName);
        RefreshCurrentMode();
        RefreshQuickSlotRows();
    }

    private void RefreshCurrentMode()
    {
        if (DisplayComboBox.SelectedItem is DisplayDevice display)
        {
            CurrentModeTextBlock.Text = _displayService.GetCurrentMode(display.DeviceName)?.Label ?? "未知";
        }
    }

    private void RefreshQuickSlotRows()
    {
        if (DisplayComboBox.SelectedItem is not DisplayDevice display)
        {
            QuickSlotsItemsControl.ItemsSource = Array.Empty<QuickSlotRowViewModel>();
            return;
        }

        var resolutions = GetResolutionOptions();
        var currentMode = _displayService.GetCurrentMode(display.DeviceName);
        var savedSlots = _quickSlotStore.GetSlots();

        _isRefreshingQuickSlots = true;
        var rows = savedSlots
            .Select((slot, index) => CreateQuickSlotRow(index + 1, slot, resolutions, currentMode))
            .ToList();
        QuickSlotsItemsControl.ItemsSource = rows;
        _isRefreshingQuickSlots = false;
    }

    private QuickSlotRowViewModel CreateQuickSlotRow(
        int slotNumber,
        QuickSlot? savedSlot,
        IReadOnlyList<ResolutionOption> resolutions,
        DisplayMode? currentMode)
    {
        var slot = new QuickSlotRowViewModel(slotNumber, $"快捷 {slotNumber}", resolutions);
        var savedMode = savedSlot?.ToDisplayMode();
        var preferredMode = savedSlot?.DeviceName == (DisplayComboBox.SelectedItem as DisplayDevice)?.DeviceName &&
            savedMode is not null &&
            _availableModes.Contains(savedMode)
                ? savedMode
                : currentMode ?? _availableModes.FirstOrDefault();

        slot.SelectedResolution = preferredMode is null
            ? resolutions.FirstOrDefault()
            : resolutions.FirstOrDefault(resolution => resolution.Width == preferredMode.Width && resolution.Height == preferredMode.Height)
                ?? resolutions.FirstOrDefault();

        RefreshRefreshRates(slot, preferredMode?.RefreshRate);
        return slot;
    }

    private IReadOnlyList<ResolutionOption> GetResolutionOptions()
    {
        return _availableModes
            .Select(mode => new ResolutionOption(mode.Width, mode.Height))
            .Distinct()
            .OrderByDescending(resolution => resolution.Width)
            .ThenByDescending(resolution => resolution.Height)
            .ToList();
    }

    private void RefreshRefreshRates(QuickSlotRowViewModel slot, int? preferredRefreshRate)
    {
        slot.RefreshRates.Clear();

        if (slot.SelectedResolution is null)
        {
            slot.SelectedRefreshRate = null;
            return;
        }

        var refreshRates = _availableModes
            .Where(mode => mode.Width == slot.SelectedResolution.Width && mode.Height == slot.SelectedResolution.Height)
            .Select(mode => mode.RefreshRate)
            .Distinct()
            .OrderByDescending(refreshRate => refreshRate)
            .ToList();

        foreach (var refreshRate in refreshRates)
        {
            slot.RefreshRates.Add(new RefreshRateOption(refreshRate));
        }

        slot.SelectedRefreshRate = preferredRefreshRate is not null && refreshRates.Contains(preferredRefreshRate.Value)
            ? slot.RefreshRates.FirstOrDefault(refreshRate => refreshRate.Value == preferredRefreshRate.Value)
            : slot.RefreshRates.FirstOrDefault();
    }

    private void SaveQuickSlotRow(QuickSlotRowViewModel slot)
    {
        if (!TryCreateModeFromSlot(slot, out var display, out var mode))
        {
            return;
        }

        _quickSlotStore.SaveSlot(slot.SlotNumber, display, mode);
        _trayService?.RefreshMenu();
        SetStatus($"快捷 {slot.SlotNumber} 已保存");
    }

    private bool TryCreateModeFromSlot(QuickSlotRowViewModel slot, out DisplayDevice display, out DisplayMode mode)
    {
        display = null!;
        mode = null!;

        if (DisplayComboBox.SelectedItem is not DisplayDevice selectedDisplay ||
            slot.SelectedResolution is null ||
            slot.SelectedRefreshRate is not RefreshRateOption refreshRate)
        {
            return false;
        }

        var selectedMode = new DisplayMode(slot.SelectedResolution.Width, slot.SelectedResolution.Height, refreshRate.Value);
        if (!_availableModes.Contains(selectedMode))
        {
            return false;
        }

        display = selectedDisplay;
        mode = selectedMode;
        return true;
    }

    private void SetStatus(string message)
    {
        StatusTextBlock.Text = message;
    }

    private sealed record ResolutionOption(int Width, int Height)
    {
        public string Label => $"{Width} x {Height}";

        public override string ToString()
        {
            return Label;
        }
    }

    private sealed class QuickSlotRowViewModel : INotifyPropertyChanged
    {
        private ResolutionOption? _selectedResolution;
        private RefreshRateOption? _selectedRefreshRate;

        public QuickSlotRowViewModel(int slotNumber, string title, IReadOnlyList<ResolutionOption> resolutions)
        {
            SlotNumber = slotNumber;
            Title = title;
            Resolutions = resolutions;
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public int SlotNumber { get; }

        public string Title { get; }

        public IReadOnlyList<ResolutionOption> Resolutions { get; }

        public ObservableCollection<RefreshRateOption> RefreshRates { get; } = [];

        public ResolutionOption? SelectedResolution
        {
            get => _selectedResolution;
            set
            {
                if (_selectedResolution == value)
                {
                    return;
                }

                _selectedResolution = value;
                OnPropertyChanged();
            }
        }

        public RefreshRateOption? SelectedRefreshRate
        {
            get => _selectedRefreshRate;
            set
            {
                if (_selectedRefreshRate == value)
                {
                    return;
                }

                _selectedRefreshRate = value;
                OnPropertyChanged();
            }
        }

        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    private sealed record RefreshRateOption(int Value)
    {
        public string Label => $"{Value} Hz";

        public override string ToString()
        {
            return Label;
        }
    }
}
