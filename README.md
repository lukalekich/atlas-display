# ATLAS Display

An unofficial, open-source graphical desktop application (GUI) for compatible digital displays used in GAMDIAS products. ATLAS Display can show PC sensor readings, custom numbers, and digit-based animations on the display connected over USB. It is a graphical app, not a command-line tool. Windows is currently supported; Linux support is planned, but no Linux build is available yet.

This project is independent and is not affiliated with, endorsed by, or sponsored by GAMDIAS. GAMDIAS and ATLAS are trademarks of their respective owners.

Project information and updates: [Luka Lekich on GitHub](https://github.com/lukalekich).

## Features

- Show live CPU and GPU temperatures, CPU load, and RAM usage.
- Show a custom three-digit value, including a decimal point, for example `777` or `77.7`.
- Play built-in digit animations or create an animation from a sequence of frames.
- Select what the physical display reports: CPU, GPU, ambient temperature, or off.
- Read ambient temperature from the sensor built into the display and optionally show it in a separate system-tray icon.
- Set a temperature alarm that flashes the display.
- Choose Celsius or Fahrenheit.
- Minimize to the system tray, start with Windows, and view diagnostic information.

## Supported platforms and requirements

- Windows 10 or Windows 11, 64-bit is currently supported.
- Linux support is planned for a future version; this release does not include a Linux build.
- ATLAS Display uses a graphical interface and is not a command-line application.
- A compatible GAMDIAS display. The application identifies the tested USB device as VID `1B80`, PID `B538`; other devices are not confirmed to work.
- CPU and other hardware sensor readings use LibreHardwareMonitor and require the signed PawnIO driver on supported hardware. Driver installation is available from **Settings → CPU temperature support**. Administrator approval may be required to install the driver and access CPU sensors.
- Building from source requires the .NET 8 SDK.
- Building the setup program additionally requires Inno Setup 6 or 7.

The installer itself installs per-user under `%LOCALAPPDATA%\Programs\ATLAS Display` and does not require administrator rights. The application executable requests administrator rights when launched because hardware sensor access may require them. The installer does not automatically install PawnIO.

## Install

Download `AtlasDisplay-Setup-<version>.exe` from the repository's **Releases** page and run it. The setup creates a Start menu shortcut and optionally a desktop shortcut.

To use the portable published build instead, download or build the `publish` output and run `AtlasDisplay.exe`.

## Build from source

Clone the repository and open PowerShell in its directory. Publish the self-contained 64-bit application and build the Inno Setup installer with:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

The script publishes the application to `publish\` and, when it finds Inno Setup, writes the installer to `installer\output\AtlasDisplay-Setup-<version>.exe`. Close ATLAS Display before building so Windows does not lock the published executable.

To publish only the application without Inno Setup:

```powershell
dotnet publish .\AtlasDisplay.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o .\publish
```

The application version is set in `AtlasDisplay.csproj`. Installer publisher, repository URL, icon, install location, and other setup options are in `installer\AtlasDisplay.iss`.

## Using the app

### Display sources

On the **Display** page, choose Live temperatures, CPU load, RAM usage, or Off. Live mode uses the CPU/GPU mode currently selected on the physical display. The display's mode buttons in the app set which sensor the display itself reports.

The display can show only three digit positions. Custom values accept up to three digits and an optional decimal point, such as `123`, `777`, or `77.7`. Enter a value and press **Show** or Enter.

### Animations

The **Animations** page provides built-in animations and a custom frame editor. Each frame contains three digits, optionally with a decimal point, such as `123` or `12.3`. A `?` can be used for a random digit, `!` makes a frame flash, and `*N` holds a frame for N display ticks. Separate frames with spaces, for example:

```text
123 12.3 ???*5 888!*10
```

### Ambient-temperature tray icon

Enable **Show case ambient temperature in tray** in Settings to show a second tray icon with the ambient temperature measured by the display's built-in sensor. This is a sensor in the display, not a PC motherboard or room-temperature sensor. The icon waits for a valid display connection and disappears when the option is turned off.

### Startup and closing

The startup option creates a Windows scheduled task for the current account. The app can start minimized. When **Keep running in the tray when closed** is enabled, closing the window hides it; use **Exit** from the tray menu to quit the app. On exit, the program attempts to clear the display.

## Experimental behavior and limitations

This is an experimental, device-specific integration. The application communicates with the display through USB HID: it constructs a 64-byte protocol payload and writes it through the HID interface with a report-ID byte. The display's firmware processes the reports and may update more slowly than the application sends them. Depending on the display and its firmware, digits can occasionally lag or freeze. The exact cause may vary by device; this notice does not assume that payload size alone is responsible.

CPU load and RAM usage may also appear delayed or freeze on some displays. These modes depend on the PC sensor values as well as how the display processes updates.

Only the USB device `1B80:B538` is currently targeted. Other GAMDIAS displays, case models, and firmware versions have not been verified. Close other software that writes to this display, such as ZEUS CAST or SignalRGB, while using ATLAS Display; competing writers can cause flicker or inconsistent output.

## USB HID protocol overview

The application communicates with the display using HID reports. It builds a 64-byte payload; the HID output buffer includes a leading report-ID byte (`00`). The payload begins with `38 B5 01`, carries CPU and GPU digit slots, display mode, temperature unit, and a checksum. The remaining bytes are padding.

| Payload byte(s) | Meaning |
| --- | --- |
| `0–2` | Header `38 B5` and set command `01` |
| `3` | CPU slot tag (`01`) |
| `4–6` | CPU digits, as numeric digit values rather than ASCII characters |
| `7` | CPU decimal-point flag |
| `8` | GPU slot tag (`02`) |
| `9–11` | GPU digits |
| `12` | GPU decimal-point flag |
| `13` | Display flash flag |
| `14` | Temperature unit (`01` Celsius, `00` Fahrenheit) |
| `15` | Display mode (`FF` keep current, `01` CPU, `02` GPU, `03` ambient, `00` off) |
| `16` | Low byte of the sum of payload bytes `0–15` |
| `17–63` | Padding |

The display replies with a 12-byte status report containing the firmware version, active mode, unit, ambient-temperature digits, decimal-point flag, and checksum. The app validates the reply checksum before using it. See `Core/DisplayDevice.cs` for packet construction and parsing.

The protocol was independently documented by the open-source [`rozbh/gamdias-atlas`](https://github.com/rozbh/gamdias-atlas) project. This application is a separate Windows implementation and is not affiliated with that project or GAMDIAS.

## Settings and diagnostics

Settings and logs are stored in:

```text
%APPDATA%\AtlasDisplay\settings.json
%APPDATA%\AtlasDisplay\log.txt
```

The **About → Diagnostics** page shows connection and sensor information, lets you copy a diagnostic report, and opens the log folder. Review the report before sharing it publicly because local diagnostic files may contain device or system details.

## Project layout

| Path | Contents |
| --- | --- |
| `Core/` | HID display communication, frame formatting, sensor collection, settings, animations, and logging |
| `Views/` | WPF pages and the seven-segment display preview |
| `Assets/` | Application icon and the bundled official PawnIO Setup resource |
| `installer/AtlasDisplay.iss` | Inno Setup configuration for the per-user Windows installer |
| `build.ps1` | Publish and installer build script |
| `THIRD-PARTY-NOTICES.md` | Notices and references for redistributed third-party components |

## Dependencies and licensing

The application is licensed under the MIT License; see [LICENSE](LICENSE). Third-party components remain under their own licenses. See [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) for the bundled PawnIO Setup details and links to the dependency projects.

Main dependencies include [HidSharp](https://github.com/zer7/HidSharp) for USB HID access, [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) for PC sensor readings, and [WPF UI](https://github.com/lepoco/wpfui) for interface controls.

## Contributions and support

Bug reports and feature suggestions are welcome through the repository's GitHub Issues. When reporting a problem, include your Windows version, display model and firmware (if known), the selected app and display modes, and the diagnostic report. Do not include private logs or personal information unless you have reviewed them first.
