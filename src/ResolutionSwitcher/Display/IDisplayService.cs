namespace ResolutionSwitcher.Display;

public interface IDisplayService
{
    IReadOnlyList<DisplayDevice> GetDisplays();

    IReadOnlyList<DisplayMode> GetModes(string deviceName);

    DisplayMode? GetCurrentMode(string deviceName);

    DisplayOperationResult ApplyMode(string deviceName, DisplayMode mode);
}
