# JB-Lite Mic

A small, free mic control for the **JBL Quantum Stream Talk**. A light replacement for JBL Quantum Engine if all you need is the microphone.

![JB-Lite Mic](screenshot.png)

**[Download JB-Lite-Mic.exe](../../releases/latest/download/JB-Lite-Mic.exe)** (Windows 10/11, 64-bit)

## Why I made it
Quantum Engine kept dropping my mic volume to zero. I only needed a level slider and a mute button.

- About 7 MB of RAM instead of about 250 MB, 0% CPU while idle (measured on my PC)
- One tiny exe: no installer, no admin rights, no internet access
- Level, mute, tray icon, start with Windows
- If the level is 0% when the app starts, it restores your last one

## Setup
1. Uninstall JBL Quantum Engine and restart the PC.
2. Download the exe, put it in a permanent folder and run it.

The exe is not signed, so Windows SmartScreen may warn you: **More info**, then **Run anyway**.

## Good to know
- The slider sets the Windows recording level. The knob on the mic changes its internal gain. They are separate, so the slider does not move when you turn the knob.
- The mute button on the mic works inside the device. **Mute** in the app is a separate Windows mute.
- Double-click the tray icon to show or hide the window. Right-click it to exit.
- No EQ, sidetone or lighting controls. Tested only with the Quantum Stream Talk.

## Help and bug reports
Questions, bugs and settings for the mic: [r/QuantumStreamTalk](https://www.reddit.com/r/QuantumStreamTalk/)

## Remove
Untick **Start with Windows**, exit from the tray, delete the exe and the `JB-Lite Mic` files in `%APPDATA%`.

## Build from source
Put `JB-Lite-Mic.cs`, `JB-Lite-Mic.ico` and `build.bat` in one folder and run `build.bat`. It uses the C# compiler built into Windows.

## License
MIT, © 2027 dEVAYTIS. See [LICENSE](LICENSE).

*Unofficial project, not affiliated with or endorsed by JBL or HARMAN.*
