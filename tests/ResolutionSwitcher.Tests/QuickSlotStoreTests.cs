using ResolutionSwitcher.Display;
using ResolutionSwitcher.QuickSlots;
using Xunit;

namespace ResolutionSwitcher.Tests;

public sealed class QuickSlotStoreTests
{
    [Fact]
    public void GetSlots_WhenFileDoesNotExist_ReturnsDefaultEmptySlots()
    {
        var filePath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "quick-slots.json");

        var store = new QuickSlotStore(filePath);

        Assert.Null(Assert.Single(store.GetSlots()));
        Assert.Empty(store.GetConfiguredSlots());
    }

    [Fact]
    public void SaveSlot_PersistsSlotToDisk()
    {
        var directory = Directory.CreateTempSubdirectory("resolution-switcher-tests-");
        var filePath = Path.Combine(directory.FullName, "quick-slots.json");
        var display = new DisplayDevice(@"\\.\DISPLAY1", "Primary Display", "device-id", true);
        var mode = new DisplayMode(1920, 1080, 144);

        var store = new QuickSlotStore(filePath);
        store.SaveSlot(1, display, mode);

        var reloaded = new QuickSlotStore(filePath);
        var slot = Assert.Single(reloaded.GetConfiguredSlots());
        Assert.Equal(1, slot.SlotNumber);
        Assert.Equal(@"\\.\DISPLAY1", slot.DeviceName);
        Assert.Equal(1920, slot.Width);
        Assert.Equal(1080, slot.Height);
        Assert.Equal(144, slot.RefreshRate);
    }

    [Fact]
    public void SaveSlot_WhenSlotAlreadyExists_OverwritesSlot()
    {
        var directory = Directory.CreateTempSubdirectory("resolution-switcher-tests-");
        var filePath = Path.Combine(directory.FullName, "quick-slots.json");
        var display = new DisplayDevice(@"\\.\DISPLAY1", "Primary Display", "device-id", true);
        var store = new QuickSlotStore(filePath);
        store.SetActiveSlotCount(2);

        store.SaveSlot(2, display, new DisplayMode(1920, 1080, 60));
        store.SaveSlot(2, display, new DisplayMode(2560, 1440, 165));

        var reloaded = new QuickSlotStore(filePath);
        var slot = Assert.Single(reloaded.GetConfiguredSlots());
        Assert.Equal(2, slot.SlotNumber);
        Assert.Equal(2560, slot.Width);
        Assert.Equal(1440, slot.Height);
        Assert.Equal(165, slot.RefreshRate);
    }

    [Fact]
    public void SetActiveSlotCount_ControlsVisibleSlotsAndTraySlots()
    {
        var directory = Directory.CreateTempSubdirectory("resolution-switcher-tests-");
        var filePath = Path.Combine(directory.FullName, "quick-slots.json");
        var display = new DisplayDevice(@"\\.\DISPLAY1", "Primary Display", "device-id", true);
        var store = new QuickSlotStore(filePath);

        store.SaveSlot(1, display, new DisplayMode(1920, 1080, 60));
        store.SaveSlot(5, display, new DisplayMode(2560, 1440, 144));
        store.SetActiveSlotCount(3);

        var reloaded = new QuickSlotStore(filePath);
        Assert.Equal(3, reloaded.GetActiveSlotCount());
        Assert.Equal(3, reloaded.GetSlots().Count);
        Assert.Single(reloaded.GetConfiguredSlots());
    }

    [Fact]
    public void DisplayLabel_ContainsOnlyModeText()
    {
        var slot = new QuickSlot(4, @"\\.\DISPLAY1", 1920, 1080, 144);

        Assert.Equal("1920 x 1080 @ 144 Hz", slot.DisplayLabel);
    }

    [Fact]
    public void GetSlots_WhenJsonIsCorrupt_ReturnsDefaultEmptySlots()
    {
        var directory = Directory.CreateTempSubdirectory("resolution-switcher-tests-");
        var filePath = Path.Combine(directory.FullName, "quick-slots.json");
        File.WriteAllText(filePath, "{ this is not valid json");

        var store = new QuickSlotStore(filePath);

        Assert.Null(Assert.Single(store.GetSlots()));
    }
}
