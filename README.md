# JB-Lite Mic

A tiny Windows mic control for the **JBL Quantum Stream Talk**. Version 1.0.

*Unofficial project. Not affiliated with or endorsed by JBL or HARMAN.*

## Download
Get `JB-Lite-Mic.exe` from [Releases](../../releases/latest), put it in a permanent folder and run it. No installation needed.

The file is not signed, so Windows SmartScreen may warn you: click **More info**, then **Run anyway**.

Requires 64-bit Windows 10 or 11.

## Features
- Microphone level and mute
- **Lock this level** (on by default): restores the level if something else changes it
- Lives in the tray, can start with Windows, remembers the window position
- No polling: it waits for Windows notifications

Closing the window hides it to the tray. To quit, right-click the tray icon and choose **Exit**.

## Limits
It controls the Windows recording level, not the gain knob inside the microphone. It has no EQ, sidetone or lighting controls.

## Build from source
Download `JB-Lite-Mic.cs`, `JB-Lite-Mic.ico` and `build.bat` into one folder and run `build.bat`. It uses the C# compiler built into Windows.

## License
MIT, © 2027 dEVAYTIS. See [LICENSE](LICENSE).
