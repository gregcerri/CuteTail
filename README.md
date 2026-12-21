# CuteTail

A live log viewer for Windows (WPF, .NET 10, Fluent design), inspired by [SnakeTail](https://github.com/snakefoot/snaketail-net).
It is built for a folder that collects the rotating logs of several machines, one sub-folder per machine,
for example `D:\Logs\PC-10.0.0.5\app.log`.

The app never writes to the log files. It opens them read-only and shares them with the logger,
so the logger can keep writing and rotating them while you read.

![CuteTail: devices panel, level chips and a live log](docs/screenshot.png)

## Run

- **Download:** get `CuteTail-win-x64.zip` from the [releases](https://github.com/gregcerri/CuteTail/releases), unzip it and run `CuteTail.exe`. It is self-contained: .NET is inside the exe, so nothing needs to be installed. See [how to check a download](#releases-and-how-to-check-a-download), or [build it yourself](#build-it-yourself).
- **For other PCs:** copy `dist\CuteTail` (or `dist\CuteTail-win-x64.zip`) and run `CuteTail.exe`. Run `build-dist.cmd` to rebuild it (tests, publish, zip).
- `publish\CuteTail.exe` is smaller but needs the .NET 10 Desktop Runtime installed.
- From source: `dotnet run --project src/CuteTail`.
- Command line: `CuteTail.exe <file> [<file> …]` opens those files in tabs.

## Features

- **Live tail** of several files in tabs. Open files from the Devices panel, with Open (Ctrl+O), by drag & drop, or from Recent files.
- **Log rotation**: when `app.log` is renamed to `app.log.1`, the rest of the old file is read and the new file is followed. A separator marks the point in the view.
- **Series**: opens `.log.N … .log.1 + .log` as a single, chronological view.
- **Devices panel**: one card per sub-folder of the logs folder, showing the device's address (when the folder name ends with an IPv4 address, e.g. `PC-10.0.0.5`), size, last write and a live dot (the log was written in the last 30 seconds). A second dot, on the device icon, shows whether the PC answers ping: green yes, red no (pinged every 5 seconds; Settings → Ping the devices turns it off). The device you used last is at the top; devices you never opened follow in folder order. Use **Live** to follow the active log, **Series** to open all its files, and the arrow to list the files.
- **Filters**: Include and Exclude boxes (separate several terms with `;`), regex / match case / whole word, chips for each level with counters, and thread, source/function and time range fields. You can save filters as presets.
  - Right-click a line for quick filters: only this thread, hide this source, show in context, and more.
- **Clear (Ctrl+L)** empties the screen only; the file is not touched. **Reload (F5)** reads it again.
- **Pause (Space)** freezes the view while new lines are still collected ("+N new lines"). Scrolling up stops following; **End** or **Latest** follows again.
- **Find (Ctrl+F)**: matches are highlighted in the text and on the overview strip. F3 / Shift+F3 jump between them.
- **Bookmarks**: Ctrl+F2 adds one, F2 / Shift+F2 jump. You can also click in the left margin.
- **Raw view** colours each field: time, level, thread (one colour per thread), source, function. **Columns view (Ctrl+T)**, the default, shows the same fields in aligned columns.
  - Drag the edge between two column headers to resize; double-click an edge to reset that column; right-click the header to reset all.
  - Thread and Source can be narrowed to nothing to hide them. A Time column wide enough also shows the date.
  - Widths are saved and shared by all tabs.
- **Highlight rules** (palette button): text or regex, colouring the whole line or only the matched text.
- **Scrollbar with overview**: the strip on the right is the scrollbar.
  - It shows errors, warnings, find matches and bookmarks along the whole log.
  - Its large thumb marks where you are. Drag the thumb, or click elsewhere on the strip to jump there.
  - Hovering or dragging shows the line number and time at that point.
  - The status bar shows the rows on screen and how far down you are (e.g. "Rows 12,345–12,390 of 1,234,567 · 37%").
- **Timeline**: the toolbar or Devices-panel button merges the logs of several devices into one tab, in time order.
  - Each line shows its device in a coloured column.
  - Filter devices with the Device box (`31; -29` hides 29), or right-click a line → only / hide this device.
  - What was loaded at open is fully sorted. Live lines are sorted within each 0.1 s batch.
- **Message groups (Ctrl+Shift+G)**: a side panel that counts similar messages; numbers are ignored, so "Retries = 7" and "Retries = 12" are one group.
  - Groups are sorted by frequency, with an optional "only warnings and errors" switch.
  - Double-click a group to find its lines. Right-click it to show only those lines or hide them.
- **Go to time (Ctrl+G)**: jump to `HH:mm`, `HH:mm:ss`, `yyyy-MM-dd HH:mm:ss`, or a time before the last line (`-5m`, `-1h30m`); quick buttons for start, −1 h … −1 min and end.
- **Alerts** (bell button): when a new line matches a text/regex and/or a level, you get a Windows notification and/or a sound, even if the tab is in the background.
  - Each alert fires at most once every 30 s per tab; the lines in between are counted.
  - Clicking the notification jumps to the line.
  - The tray icon has "Mute alerts".
- Activity sparkline (lines/s), badges with new errors on background tabs, and line details (Ctrl+D).
- **Copy**: select lines (click, then Shift+click or drag; Ctrl+click adds or removes single lines) and right-click → Copy *n* lines (Ctrl+C) or Copy *n* messages only (Ctrl+Shift+C), which leaves out time, level, thread and source. Export writes the shown lines or the selection to a file.
- **SSH terminal**, built into the bottom of the window. Open it from the SSH button in the toolbar or on a device card (or right-click a card); Ctrl+Shift+T shows or hides the panel.
  - It is offered for device folders whose name ends with an IPv4 address: that address is the host.
  - Each device opens in its own session tab, with a status dot, Reconnect and close. Drag the panel's top edge to resize it.
  - It runs the Windows SSH client in Windows Terminal's renderer, so colours, top and vi work.
  - While you type in the terminal, the app's shortcuts are paused, so Ctrl+L, F3 and the like go to the shell.
  - User, port and password are set in Settings → SSH. The password is stored encrypted for the Windows user (DPAPI) and only reaches ssh in that encrypted form, through SSH_ASKPASS.
  - Remove the password to type it in the terminal instead, or switch the SSH buttons off.
- **More room for the log**:
  - **Focus mode (F11)** hides the toolbar, devices panel, filters and status bar.
  - **Ctrl+Shift+F** hides only the filters; while one is active, a slim line says so.
  - **Row spacing** (Settings) can be set to Compact, Normal or Comfortable.
- Dark / light / system theme, always on top, Ctrl + mouse wheel zoom. Tabs and filters are restored at startup.
- **Updates**: once a day the app asks GitHub whether a newer version is out (only the app's name and version are sent).
  - When there is one, a notice offers **Update now**: it downloads the new exe, puts it in place of the old one and restarts. Tabs and settings are kept.
  - The first start after an update shows a **What's new** card with the changes. Settings → About opens it again.
  - Settings → About has **Check now** and a switch to turn the daily check off.

## Keyboard

| Keys | Action |
| --- | --- |
| Ctrl+O / Ctrl+W | Open file / close tab |
| Ctrl+Tab / Ctrl+Shift+Tab | Next / previous tab |
| Ctrl+L | Clear screen |
| F5 | Reload from file |
| Space | Pause / resume (log view focused) |
| End | Follow the end of the file |
| Ctrl+F, F3, Shift+F3 | Find, next, previous |
| Ctrl+E | Focus the Include filter |
| Ctrl+Shift+X | Clear all filters |
| Ctrl+F2, F2, Shift+F2 | Toggle bookmark, next, previous |
| Ctrl+T / Alt+Z / Ctrl+D | Columns view / word wrap / line details |
| Ctrl+B | Devices panel |
| Ctrl+G | Go to time |
| Ctrl+Shift+G | Message groups |
| F11 | Focus mode (only the log) |
| Ctrl+Shift+T | Show / hide the SSH terminal |
| Ctrl+Shift+F | Show / hide the filters |
| Ctrl+C / Ctrl+Shift+C | Copy selected lines / only their messages |
| Ctrl+A | Select all |
| Ctrl+click | Add a line to the selection, or take it out |
| Ctrl + wheel, Ctrl+Plus/Minus/0 | Zoom |

## Settings

Settings are stored in `%AppData%\CuteTail\settings.json`. Set the `CUTETAIL_SETTINGS` environment variable to use another file.

| Setting | Default |
| --- | --- |
| Devices folder | none: choose it in Settings at first start |
| Initial load | 20 MB (0 = whole file) |
| Lines kept in memory | 2,000,000 |
| Check interval | 250 ms |

## Project layout

- `src/CuteTail.Core`: parser (source-location and log4net formats), tailer with rotation detection, document and filters, highlight rules, settings. No UI code.
- `src/CuteTail`: the WPF app (WPF-UI Fluent controls, CommunityToolkit.Mvvm). `Controls/LogViewControl.cs` draws only the visible lines, so millions of lines scroll smoothly.
- `tests/CuteTail.Tests`: xUnit tests (`dotnet test`).
- `tools/LogSimulator.ps1`: writes sample lines and rotates the file, to try the viewer. Run it with `powershell -ExecutionPolicy Bypass -File tools\LogSimulator.ps1`.
- `tools/make_icon.py`: builds `app.ico` and `app.png` from `tools/icon-source/icon.png` (needs Pillow).

## Releases and how to check a download

From version 1.2.3 on, releases are built by GitHub Actions on GitHub's servers, from the tagged commit
([release workflow](.github/workflows/release.yml)), not on a developer's PC. The build log of each release is public
on the Actions tab.

Each release zip and the `CuteTail.exe` inside it carry a signed build-provenance attestation. To check that a file
was built by this repository's workflow, install the [GitHub CLI](https://cli.github.com/) and run:

```powershell
gh attestation verify CuteTail-win-x64.zip --repo gregcerri/CuteTail
gh attestation verify CuteTail.exe --repo gregcerri/CuteTail
```

The in-app updater also checks the SHA-256 of the download against the one GitHub records for the release.

## Build it yourself

You need Windows and the [.NET SDK](https://dotnet.microsoft.com/download) 10 or later (the releases use 11).

```powershell
git clone https://github.com/gregcerri/CuteTail.git
cd CuteTail
dotnet test tests/CuteTail.Tests
.\build-dist.cmd
```

`build-dist.cmd` runs the tests and builds the same package as a release: `dist\CuteTail\CuteTail.exe`
(self-contained) and `dist\CuteTail-win-x64.zip`.
For a small exe that needs the .NET 10 Desktop Runtime installed:

```powershell
dotnet publish src/CuteTail -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:DebugType=none -o publish
```

## Acknowledgements

- [SnakeTail](https://github.com/snakefoot/snaketail-net) by snakefoot, the log viewer that inspired this one.
- Written with [Claude Code](https://claude.com/claude-code), Anthropic's AI coding assistant.

## License

MIT: see [LICENSE](LICENSE). The libraries it uses are listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
