# MacroDeck: technical notes

## How it works
- C# Windows Forms app for .NET Framework 4.x (part of Windows 10 and 11). One exe, no installer, no packages.
- Key presses are read with Windows Raw Input, so the app knows which device a key came from. Only the selected device triggers actions.
- Without driver mode the original key still reaches Windows.
- Optional driver mode uses the Interception keyboard filter driver through `interception.dll`. Mapped keys of registered pads are swallowed, everything else is passed on. Media (consumer control) keys are not filtered by it.
- Windows numbers every keyboard connection since it started, and Interception rejects every keyboard after the tenth until Windows restarts. `BlockedPads.cs` finds such a pad by opening its HID path without access rights: a rejected device fails with error 31. The app then shows a warning.
- Low-level keyboard and mouse hooks are used only for the double-press filter and while a macro is being recorded.
- Each layout keeps its own hidden page of key tiles (up to 256 keys in total). A switch swaps pages while painting is frozen, then paints once.
- The tab order is saved as `TabOrder` and `MacroTabIndex`. The order of `Layouts` in the file never changes, so dragging tabs cannot change which layout a pad uses.
- Macro playback runs on its own thread on one stopwatch timeline with a high-resolution timer.
- The app runs without administrator rights. Only installing or removing the driver asks for them.

## Folders in this repository
- `src\`: the source code of the app, its icon and its manifest.
- `tests\`: test code. It is only compiled into test builds.
- `driver\`: the third-party Interception files, see `THIRD_PARTY_NOTICES.md`.
- `screenshots\`: the pictures used in `README.md`.
- `build.ps1` and `version.json` stay in the root.

## Files next to the exe
- `MacroDeck.json`: all settings (devices, layouts, profiles, assignments, macros).
- `MacroDeck.json.bak`: previous save.
- Backups are kept beside the exe.
- `MacroDeck-diagnostics.log`: errors, freezes and unclean shutdowns. No key presses are logged.
- `interception.dll` and `driver\install-interception.exe`: third party, see `THIRD_PARTY_NOTICES.md`.
- Nothing is written to AppData.
- "Start with Windows" adds a startup entry for the current Windows user.

## Limits
- Up to 256 keys, 32 rows and 64 columns per layout.
- Up to 2000 events per macro in the editor.
- Nested macros expand to at most 10000 events.
- Paste Text: up to 4,000 characters.

## Security notes
- The driver installer is checked against a fixed SHA-256 value before it runs with administrator rights. A changed file is refused.
- Network: only layout import from a link, which reads a GitHub Gist over HTTPS. No other connections, no telemetry, no update check.
- Imported layouts and macros are data only. Nothing in them is executed.

## Build
- Needs only Windows with .NET Framework 4.x.
- `build.ps1` calls the C# compiler that ships with Windows (`%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`).
- The code must stay C# 5.

Live build into `build\`, no test code, raises the dev number:
```powershell
.\build.ps1
```
Test build with test code:
```powershell
.\build.ps1 -OutputDirectory staging
```
Release build with the plain version label:
```powershell
.\build.ps1 -OutputDirectory release -Release -NoTests
```

Switches:
- `-NoTests` leaves the test code out.
- `-WithTests` forces the test code in.
- `-Release` gives the plain version label.

## Version label
- The app shows its version at the bottom right.
- `version.json` holds `version` and `dev`.
- Local builds show `v<version>-dev V<n>`.
- Only a `-Release` build shows the plain `v<version>`. That one is for GitHub.
- A live build raises `dev` by one after a successful compile. Other builds do not change the file.
- `src\Version.g.cs` is written by the build and is not in the repository.

## Tests
- Test code is only in test builds.
- Run them as arguments of the test exe, for example `staging\MacroDeck.exe --self-test`.

| Argument | What it checks |
|---|---|
| `--self-test` | Saving and loading, validation, layout recording, device filtering, driver key filter, migration (882 checks) |
| `--macro-test` | Macro editing, undo and redo, nested macros, recording options (125 checks) |
| `--timing-test` | Playback timing and stopping a running macro |
| `--ui-test` | Window, settings pages, key drawing, tabs (animation, drag order), drop-down lists, close to tray |
| `--switch-bench` | Speed of switching between two layouts (`switch-bench-results.txt`). A measurement, not a pass/fail test |

- Results are written as text files next to the exe: `test-results.txt`, `macro-test-results.txt`, `timing-test-results.txt`, `ui-test-results.txt`.
- Exit code 0 means pass.
- A build without test code exits with code 2 when it gets a test argument.
- The tests do not cover real hardware. Driver mode, unplugging and real key timing must be checked by hand on a real pad.
