# Windows Display API Notes

ResolutionSwitcher uses the classic `user32.dll` display APIs because they are available on Windows 10/11 and do not require elevated privileges for normal per-display mode changes.

## APIs

- `EnumDisplayDevices`: lists active display adapters/devices. The app filters inactive devices and marks the primary display.
- `EnumDisplaySettingsEx`: lists supported modes for a display and reads the current mode with `ENUM_CURRENT_SETTINGS`.
- `ChangeDisplaySettingsEx`: applies a selected mode to one display.

## Behavior

- Presets are tied to Windows device names such as `\\.\DISPLAY1`.
- The app checks that a mode is currently listed by Windows before applying it.
- If Windows rejects a mode, the native return code is shown in the UI instead of failing silently.

## V1 Non-Goals

- No global hotkeys.
- No startup registration.
- No one-click all-display layout switching.
- No import/export.
