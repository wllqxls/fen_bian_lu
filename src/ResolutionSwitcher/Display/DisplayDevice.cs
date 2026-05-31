namespace ResolutionSwitcher.Display;

public sealed record DisplayDevice(
    string DeviceName,
    string FriendlyName,
    string DeviceId,
    bool IsPrimary)
{
    public string DisplayName => IsPrimary
        ? $"{FriendlyName} ({DeviceName}，主屏)"
        : $"{FriendlyName} ({DeviceName})";

    public override string ToString()
    {
        return DisplayName;
    }
}
