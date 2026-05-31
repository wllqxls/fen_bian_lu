# ResolutionSwitcher Project Rules

## Purpose

Build a Windows 10/11 x64 desktop utility for quickly switching one display's resolution and refresh rate.

## Structure

- `src/ResolutionSwitcher`: WPF desktop app.
- `tests/ResolutionSwitcher.Tests`: unit tests for non-UI logic.
- `docs`: implementation notes and future ideas.
- `outputs`: generated artifacts only; do not put source code here.
- `work`: temporary scratch space only; clean it when it is no longer needed.

## Naming

- C# types and public members use `PascalCase`.
- Private fields use `_camelCase`.
- Async methods end with `Async`.
- Windows API interop types stay close to the native names when that improves traceability.

## Configuration

- Quick slots and the active quick-slot count are stored at `%APPDATA%\ResolutionSwitcher\quick-slots.json`.
- Secrets, tokens, machine-specific paths, and installer credentials must not be committed.

## Validation

Run these before considering a code change complete:

```powershell
dotnet build
dotnet test
```

For UI changes, also run the app manually and verify:

- Displays are listed.
- Supported modes are listed for the selected display.
- A resolution and refresh rate can be selected and applied.
- Quick slot rows can be selected, applied, and controlled by the active quick-slot count.
- Only configured quick slots appear in the tray menu.
- The app minimizes to tray and the close button exits the app.

## Safety Rules

- Do not delete files, directories, or git history without explicit user approval.
- Do not modify `.env`, secrets, tokens, or CI/CD configuration without explicit user approval.
- Do not change database schemas or migrate data without explicit user approval.
- Do not run `git push`, `git rebase`, `git reset --hard`, force push, publish, or deploy without explicit user approval.
- Do not install global dependencies or modify system configuration without explicit user approval.
