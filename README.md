# Alarm Clock — Native Windows Desktop App

A standalone **WPF / .NET 8** alarm clock for Windows 10/11.  
**Not** a web app — no HTML, CSS, JavaScript, Electron, Tauri, or localhost.

## Features

| Feature | Details |
|--------|---------|
| Multiple alarms | Add, edit, delete, enable/disable |
| Repeat | Once, Daily, Weekdays, Custom (pick days) |
| Snooze | 5 / 10 / 15 minutes |
| Sounds | 5 built-in tones + custom WAV/MP3/WMA/M4A |
| Volume | Per-alarm slider |
| Labels | Name each alarm |
| Notifications | Balloon tip + full-screen style ring window when minimized/hidden |
| System tray | Minimize/close hides to tray; double-click to restore |
| Startup | Optional “Launch on startup” (HKCU Run key) |
| Persistence | JSON under `%LocalAppData%\AlarmClock\` |
| Themes | System / Light / Dark (Fluent-inspired) |
| World Clock | Multi-city analog/digital clocks, DST, pin/reorder, alarms from cities |
| Animations | Header fade/slide, ring pulse, smooth card UI |

## Requirements

- Windows 10 (1809+) or Windows 11  
- [.NET SDK 8, 9, or 10](https://dotnet.microsoft.com/download/dotnet) to build  
  (this project targets `net10.0-windows`; SDK 10 is preferred)  
- Visual Studio 2022/2026 (recommended) **or** just the SDK + `build.bat`

Runtime: the published `.exe` is **self-contained** — end users do **not** need the .NET runtime installed.

**Quick open (after SDK is installed):** double-click Desktop → **`OPEN Alarm Clock NOW.bat`**

## Build (standalone .exe)

### Option A — Script

```bat
build.bat
```

or

```powershell
.\build.ps1
```

Output:

```
publish\AlarmClock.exe
```

### Option B — Visual Studio

1. Open `AlarmClock.sln` in Visual Studio 2022  
2. Set configuration to **Release**  
3. Right-click project → **Publish** → Folder profile, or run:

```bat
dotnet publish AlarmClock\AlarmClock.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

### Option C — Debug in VS

Press **F5**. Debug builds use the framework-dependent output under `AlarmClock\bin\Debug\`.

## Run

- Double-click `AlarmClock.exe`  
- Closing the window **hides to the system tray** (alarms keep running)  
- Tray menu → **Exit** to quit completely  
- Startup launch uses `AlarmClock.exe --minimized`

## Data location

```
%LocalAppData%\AlarmClock\settings.json
%LocalAppData%\AlarmClock\Sounds\   (generated built-in tones)
```

## Project layout

```
AlarmClock/
├── AlarmClock.sln
├── build.bat / build.ps1
├── README.md
└── AlarmClock/
    ├── AlarmClock.csproj
    ├── App.xaml(.cs)
    ├── MainWindow.xaml(.cs)
    ├── Models/
    ├── Services/          # storage, scheduler, audio, tray, startup, theme
    ├── ViewModels/
    ├── Views/             # edit dialog + ring window
    ├── Themes/            # Light / Dark + Fluent-style controls
    └── Converters/
```

## Tech stack

- **C# 12 / .NET 8**
- **WPF** (native UI)
- **WinForms NotifyIcon** (system tray only)
- **Windows Registry** (startup toggle)
- **System.Text.Json** (local persistence)
- **MediaPlayer** + synthesized WAV tones (no external audio assets required)

No NuGet packages are required beyond the .NET shared framework.

## Optional icon

Place a file at `AlarmClock/Assets/app.ico` to brand the executable and window.  
If omitted, the tray icon is drawn at runtime.

## License

Use freely for personal or educational projects.
