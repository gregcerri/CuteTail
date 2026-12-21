CuteTail - live log viewer for Windows
======================================

INSTALL
Copy this folder anywhere (for example C:\Tools\CuteTail) and run CuteTail.exe.
Nothing needs to be installed: .NET is already inside the exe.
Requires 64-bit Windows 10 or 11.

FIRST START
- Windows may show "Windows protected your PC" (the exe is not signed):
  click "More info" and then "Run anyway".
- If your antivirus blocks it, add an exclusion for this folder.
- Choose the folder that holds the machines' logs, one sub-folder per machine
  (e.g. D:\Logs\PC-10.0.0.5), in Settings (gear icon) -> Devices folder.
- A dot on each PC's icon shows whether it answers ping: green yes, red no.
  The dot at the top right lights up when the log is receiving lines.
  You can also open any log file with Open (Ctrl+O) or by dropping it on the window.

SHORTCUT
Right-click CuteTail.exe -> "Show more options" -> "Send to" -> "Desktop (create shortcut)",
or, while the app is open, right-click its taskbar icon -> "Pin to taskbar".

SSH TERMINAL
The SSH button opens a terminal on the log's machine, built into the bottom of the window
(for folders whose name ends with an IP address, e.g. PC-10.0.0.5)
(Ctrl+Shift+T shows or hides it). User, port and password are set in Settings -> SSH.
The password is stored encrypted for your Windows user: on another PC you type it again.

SETTINGS
Each Windows user has their own settings (open tabs, filters, alerts, theme) in:
  %AppData%\CuteTail\settings.json
To move them to another PC, copy that file to the same place.

UPDATE
The app tells you when a new version is out: click "Update now" and it updates and restarts by itself.
(Settings -> About -> Check now checks at once.) Or close CuteTail and replace CuteTail.exe
with the new version by hand. Settings are kept either way.
New versions: https://github.com/gregcerri/CuteTail/releases

CHECK THE DOWNLOAD
Releases are built by GitHub Actions from the public source code, not on a private PC.
To check that the zip or the exe really come from there (needs the GitHub CLI, https://cli.github.com):
  gh attestation verify CuteTail-win-x64.zip --repo gregcerri/CuteTail
You can also build it yourself: see the README on the project page.

UNINSTALL
Delete the folder. If you like, delete %AppData%\CuteTail too.

Main shortcuts: Ctrl+F find, Ctrl+G go to time, Ctrl+L clear screen,
F5 reload, F11 focus mode, Ctrl+Shift+G message groups,
Ctrl+C copies the selected lines, Ctrl+Shift+C only their messages (also on right-click).
Ctrl+click adds single lines to the selection, Shift+click a whole range.

License: MIT (see LICENSE.txt). Project page: https://github.com/gregcerri/CuteTail
