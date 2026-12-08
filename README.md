<p align="center">
  <img src="docs/images/icon.png" width="96" alt="TaskBarHub icon">
</p>

<h1 align="center">TaskBarHub</h1>

<p align="center">
  Put the windows of several apps under one taskbar button.
</p>

---

TaskBarHub is a small portable Windows utility that cuts down taskbar clutter.
You pin a single **hub** button and add the apps you want to keep together.
Every window of those apps then stacks under the hub button, the same way
Windows stacks several windows of one app.

<p align="center">
  <img src="docs/images/stack-preview.png" alt="Notepad, Paint and Character Map windows stacked under the TaskBarHub button">
</p>

## Features

- **One button, many apps.** Windows of apps in the Group share the hub's AppUserModelID, so the taskbar shows them as one stack.
- **Automatic stacking.** A window of a Group app joins the stack even when you start the app outside the hub.
- **Manual control.** Use `+` / `–` to add any open window to the stack or take it out.
- **Jump List launcher.** Right-click the hub button to start any Group app.
- **Window count badge.** The hub button shows how many windows are in the stack.
- **Drag and drop.** Drop `.exe` or `.lnk` files onto the hub window to add them to the Group.
- **Portable.** Settings are stored in `settings.json` next to the executable. No installer, no registry, no autostart.
- **Localized UI.** English and Russian. The language follows the OS by default.

## Screenshots

### Hub window

<img src="docs/images/hub-window.png" width="442" alt="TaskBarHub hub window">

The hub window has two lists:

- **Group** — the apps you added. Click a row to launch the app. Hover a row to show two buttons: open the file location, or remove the app (`×`).
- **Open windows** — all top-level windows. Stacked windows have a blue marker on the left. Click a row to bring the window to the front. Click `+` / `–` to add the window to the stack or take it out.

(Titles of unrelated windows are blurred in this screenshot.)

### Jump List

<img src="docs/images/jump-list.png" width="258" alt="TaskBarHub Jump List">

Right-click the pinned hub button. Pick an app under **Group** to launch it into the stack. Use **Open hub** to bring up the hub window, and **Exit hub** to quit.

### Taskbar badge

<img src="docs/images/taskbar-button.png" alt="TaskBarHub taskbar button with a window count badge">

The overlay badge shows how many windows are in the stack. The hub window itself is not counted.

## Getting started

1. Build or download TaskBarHub and put it in its own folder (see [Building](#building)).
2. Run `TaskBarHub.exe`.
3. Right-click its taskbar button and choose **Pin to taskbar**.
4. Drag `.exe` or `.lnk` files into the hub window to fill the Group.
5. Launch apps from the Jump List or from the hub window. Their windows appear under the hub button.

Closing the hub window with `✕` only minimizes it, so the stack keeps working.
Use **Exit** (in the hub window or the Jump List) to quit. On exit, every stacked window goes back to its own taskbar button.

## Requirements

- Windows 10 or Windows 11, x64.
- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) to build. The published build is self-contained and does not need .NET installed.

## Building

Debug build:

```powershell
dotnet build src/TaskBarHub/TaskBarHub.csproj
```

Single-file self-contained release:

```powershell
./src/TaskBarHub/build-single-exe.ps1 -OutputDir "D:\Apps\TaskBarHub"
```

The script publishes `TaskBarHub.exe` together with the `assets` folder to `-OutputDir`.

| Parameter | Default | Meaning |
|-----------|---------|---------|
| `-OutputDir` | — (required) | Target folder. **It is wiped before copying**, but an existing `settings.json` is preserved. Drive roots, the user profile, Windows and Program Files folders are refused. |
| `-Runtime` | `win-x64` | .NET runtime identifier. |
| `-Configuration` | `Release` | Build configuration. |
| `-Launch` | off | Start the hub after publishing. |

If a hub from `-OutputDir` is running, the script stops it before copying.

## Command line

| Command | Effect |
|---------|--------|
| `TaskBarHub.exe` | Start the hub or bring the running hub to the front. |
| `TaskBarHub.exe --launch "<path>"` | Launch an `.exe` / `.lnk` and stack its windows. |
| `TaskBarHub.exe --show` | Bring the hub window to the front. |
| `TaskBarHub.exe --exit` | Quit the running hub. |

Only one hub runs per user session. A second start passes its command to the running instance over a named pipe and exits.

## Configuration

`settings.json` is created next to `TaskBarHub.exe` and updated automatically.

```json
{
  "Language": "",
  "WindowX": 200,
  "WindowY": 120,
  "WindowWidth": 440,
  "WindowHeight": 600,
  "FallbackRefreshSeconds": 10,
  "Entries": [
    {
      "Path": "C:\\Windows\\System32\\notepad.exe",
      "Name": "Notepad",
      "IconPath": "C:\\Windows\\System32\\notepad.exe",
      "IconIndex": 0,
      "ProcessPaths": [ "C:\\Windows\\System32\\notepad.exe" ]
    }
  ]
}
```

| Key | Meaning |
|-----|---------|
| `Language` | UI language code (`en`, `ru`). Empty means the OS UI language. Unknown keys fall back to English. |
| `WindowX`, `WindowY`, `WindowWidth`, `WindowHeight` | Hub window placement, saved on exit. |
| `FallbackRefreshSeconds` | How often the window list is rescanned when no window events arrive (1–3600). |
| `Entries` | The Group. `ProcessPaths` lists the executables whose windows are stacked automatically. For a shortcut, this is the shortcut target. |

If the folder is read-only, the hub still works but shows a warning that settings are not saved.

To add a language, copy `assets/lang/en.json` to `assets/lang/<code>.json`, translate the values, and set `Language` to `<code>`.

## Limitations

- Windows of elevated (administrator) processes cannot be stacked by a non-elevated hub. They are labeled **admin** in the list.
- The Jump List is stored by Windows in `%APPDATA%\Microsoft\Windows\Recent\CustomDestinations`. This is the only file TaskBarHub writes outside its own folder.
- The hub does not hide windows or start with Windows. Pin it and start it yourself.

## How it works

- At startup the hub sets its explicit AppUserModelID to `TaskBarHub.Hub`.
- It sets the same ID (through `IPropertyStore` on `PKEY_AppUserModel_ID`) on every window it stacks. The taskbar then groups those windows under the hub button.
- WinEvent hooks track windows appearing, closing and changing titles. A periodic rescan catches anything the hooks miss.
- The Jump List is built with `ICustomDestinationList`, and the badge is drawn with `ITaskbarList3::SetOverlayIcon`.
- The UI is rendered with [SFML.Net](https://www.sfml-dev.org/) using the bundled Noto Sans font.

## Project layout

```
src/TaskBarHub/
  App/           hub lifecycle and main loop
  Tracking/      window enumeration, WinEvent watcher, stack tracker
  Taskbar/       Jump List, overlay badge, window property store
  Launching/     process launch, .lnk parsing, Group entry creation
  Ipc/           single instance and command-line commands
  Ui/            SFML view, hit testing, drag-and-drop hook
  Interop/       Win32 and COM declarations
  Settings/      settings.json model and storage
  Localization/  JSON string tables
  assets/        font and language files
design/          icon concept sheet
docs/images/     README images
```
