using ResolutionSwitcher.Display;

namespace ResolutionSwitcher.QuickSlots;

public sealed record QuickSlot(
    int SlotNumber,
    string DeviceName,
    int Width,
    int Height,
    int RefreshRate)
{
    public string DisplayLabel => $"{Width} x {Height} @ {RefreshRate} Hz";

    public static QuickSlot Create(int slotNumber, DisplayDevice display, DisplayMode mode)
    {
        return new QuickSlot(
            slotNumber,
            display.DeviceName,
            mode.Width,
            mode.Height,
            mode.RefreshRate);
    }

    public DisplayMode ToDisplayMode()
    {
        return new DisplayMode(Width, Height, RefreshRate);
    }
}
