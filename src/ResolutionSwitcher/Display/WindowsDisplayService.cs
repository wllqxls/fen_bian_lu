using System.ComponentModel;
using System.Runtime.InteropServices;

namespace ResolutionSwitcher.Display;

public sealed class WindowsDisplayService : IDisplayService
{
    private const int EnumCurrentSettings = -1;
    private const int DisplayDeviceActive = 0x00000001;
    private const int DisplayDevicePrimaryDevice = 0x00000004;
    private const int CdsUpdateRegistry = 0x00000001;
    private const int DispChangeSuccessful = 0;
    private const int DmPelsWidth = 0x00080000;
    private const int DmPelsHeight = 0x00100000;
    private const int DmDisplayFrequency = 0x00400000;

    public IReadOnlyList<DisplayDevice> GetDisplays()
    {
        var displays = new List<DisplayDevice>();

        for (uint index = 0; ; index++)
        {
            var displayDevice = DisplayDeviceNative.Create();
            if (!EnumDisplayDevices(null, index, ref displayDevice, 0))
            {
                break;
            }

            if ((displayDevice.StateFlags & DisplayDeviceActive) == 0)
            {
                continue;
            }

            var friendlyName = string.IsNullOrWhiteSpace(displayDevice.DeviceString)
                ? displayDevice.DeviceName
                : displayDevice.DeviceString;

            displays.Add(new DisplayDevice(
                displayDevice.DeviceName,
                friendlyName,
                displayDevice.DeviceID,
                (displayDevice.StateFlags & DisplayDevicePrimaryDevice) != 0));
        }

        return displays;
    }

    public IReadOnlyList<DisplayMode> GetModes(string deviceName)
    {
        var modes = new HashSet<DisplayMode>();

        for (int index = 0; ; index++)
        {
            var devMode = DevMode.Create();
            if (!EnumDisplaySettingsEx(deviceName, index, ref devMode, 0))
            {
                break;
            }

            if (devMode.dmPelsWidth > 0 && devMode.dmPelsHeight > 0 && devMode.dmDisplayFrequency > 0)
            {
                modes.Add(new DisplayMode(
                    devMode.dmPelsWidth,
                    devMode.dmPelsHeight,
                    devMode.dmDisplayFrequency));
            }
        }

        return modes
            .OrderByDescending(mode => mode.Width)
            .ThenByDescending(mode => mode.Height)
            .ThenByDescending(mode => mode.RefreshRate)
            .ToList();
    }

    public DisplayMode? GetCurrentMode(string deviceName)
    {
        var devMode = DevMode.Create();
        if (!EnumDisplaySettingsEx(deviceName, EnumCurrentSettings, ref devMode, 0))
        {
            return null;
        }

        return new DisplayMode(devMode.dmPelsWidth, devMode.dmPelsHeight, devMode.dmDisplayFrequency);
    }

    public DisplayOperationResult ApplyMode(string deviceName, DisplayMode mode)
    {
        var supportedModes = GetModes(deviceName);
        if (!supportedModes.Contains(mode))
        {
            return DisplayOperationResult.Failure($"{deviceName} 不支持 {mode.Label}");
        }

        var devMode = DevMode.Create();
        if (!EnumDisplaySettingsEx(deviceName, EnumCurrentSettings, ref devMode, 0))
        {
            return DisplayOperationResult.Failure($"无法读取 {deviceName} 的当前设置");
        }

        devMode.dmPelsWidth = mode.Width;
        devMode.dmPelsHeight = mode.Height;
        devMode.dmDisplayFrequency = mode.RefreshRate;
        devMode.dmFields = DmPelsWidth | DmPelsHeight | DmDisplayFrequency;

        var result = ChangeDisplaySettingsEx(deviceName, ref devMode, IntPtr.Zero, CdsUpdateRegistry, IntPtr.Zero);
        if (result == DispChangeSuccessful)
        {
            return DisplayOperationResult.Success($"已应用 {mode.Label}");
        }

        return DisplayOperationResult.Failure($"Windows 拒绝应用 {mode.Label}，错误代码：{result}");
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool EnumDisplayDevices(
        string? lpDevice,
        uint iDevNum,
        ref DisplayDeviceNative lpDisplayDevice,
        uint dwFlags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool EnumDisplaySettingsEx(
        string lpszDeviceName,
        int iModeNum,
        ref DevMode lpDevMode,
        int dwFlags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int ChangeDisplaySettingsEx(
        string lpszDeviceName,
        ref DevMode lpDevMode,
        IntPtr hwnd,
        int dwflags,
        IntPtr lParam);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DisplayDeviceNative
    {
        public int cb;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string DeviceName;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string DeviceString;

        public int StateFlags;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string DeviceID;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string DeviceKey;

        public static DisplayDeviceNative Create()
        {
            return new DisplayDeviceNative
            {
                cb = Marshal.SizeOf<DisplayDeviceNative>(),
                DeviceName = string.Empty,
                DeviceString = string.Empty,
                DeviceID = string.Empty,
                DeviceKey = string.Empty
            };
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DevMode
    {
        private const int CchDevName = 32;
        private const int CchFormName = 32;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = CchDevName)]
        public string dmDeviceName;

        public short dmSpecVersion;
        public short dmDriverVersion;
        public short dmSize;
        public short dmDriverExtra;
        public int dmFields;
        public int dmPositionX;
        public int dmPositionY;
        public int dmDisplayOrientation;
        public int dmDisplayFixedOutput;
        public short dmColor;
        public short dmDuplex;
        public short dmYResolution;
        public short dmTTOption;
        public short dmCollate;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = CchFormName)]
        public string dmFormName;

        public short dmLogPixels;
        public int dmBitsPerPel;
        public int dmPelsWidth;
        public int dmPelsHeight;
        public int dmDisplayFlags;
        public int dmDisplayFrequency;
        public int dmICMMethod;
        public int dmICMIntent;
        public int dmMediaType;
        public int dmDitherType;
        public int dmReserved1;
        public int dmReserved2;
        public int dmPanningWidth;
        public int dmPanningHeight;

        public static DevMode Create()
        {
            return new DevMode
            {
                dmDeviceName = string.Empty,
                dmFormName = string.Empty,
                dmSize = (short)Marshal.SizeOf<DevMode>()
            };
        }
    }
}
