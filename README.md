# Shift One

[简体中文](README.zh-CN.md) · [User guide](docs/guide.en.txt) · [Changes](CHANGELOG.md)

A Windows x64 desktop utility for switching power plans, comparing GPU power draw and restoring the previous configuration. Built with C# and WPF. The interface starts in English and also supports Simplified Chinese.

![Shift One power modes with separate desktop and gaming laptop controls](docs/power-modes.png)

## What it does

| Task | Controls |
| --- | --- |
| Work, play or download on a desktop | Eight profiles including Adaptive eco, Quiet office, Low-power idle and Dual CCD gaming |
| Game on a plugged-in laptop | Performance or Thermal control, with an AC power check |
| Compare power use | 60-second traces, GPU baseline, mean and peak readings |
| Diagnose performance | A/D input timing, CPU and memory checks, optional Apex frame capture |
| Undo changes | Back for the previous plan, Restore for the original plan and managed copies |

**The 70 W profile is a target.** It does not enforce a power limit. CPU and GPU totals omit other components and power supply losses. A whole-system reading requires an external meter. A dash indicates missing data.

## Build and run

Use a Windows x64 desktop with .NET Framework 4.8 and the Framework C# compiler. Run from the repository root in PowerShell.

```powershell
.\src\build.ps1
```

The output is `src\ShiftOne.exe`. Review the [privilege and local data notes](SECURITY.md) before running. The normal build requests administrator rights via Windows UAC. Close older tray instances first. Choose **中文** in the top bar to switch languages.

The active plan persists after exit. Select **Restore** before downgrading or removing the utility. If a test was interrupted, use **Diagnostics → Recover test** first. When trying a lower refresh rate, confirm within 15 seconds or the app attempts to restore the previous mode.

## Optional integrations

| Reading or feature | Requirement |
| --- | --- |
| CPU power | Libre Hardware Monitor with CPU Package available via WMI, or the installed AMD Ryzen Master SDK CLI reporting PPT |
| GPU readings | NVIDIA driver with accessible NVML sensors |
| Wall power | External meter exporting a watt value to `%LOCALAPPDATA%\ShiftOne\wall-watts.txt` every second |
| Frame captures | Supported RTSS PresentMon 2.3.1 executable, tracing permissions and Apex running |

The app does not install these tools. Drivers, firmware and OEM power software can change which readings and policies are available.

## Tests

```powershell
.\scripts\test.ps1
```

This builds the desktop application and runs offline tests for language persistence, simulated profile switching and recovery, power sensor parsing and meter freshness. It does not start the elevated app. On a development PC, add `-Hardware` to probe local sensors and display mode support.

Hardware results vary. The laptop profiles, elevated AMD sensor path and display rollback still need broader real-device testing. See [manual checks](docs/testing.md).

## License status

No open-source license has been selected for this snapshot.

## Start at sign-in (3.3)

Place the executable in a permanent, administrator-protected folder. Right-click the tray icon and select **Start at sign-in (tray)**. Click again to delete the task. This optional Windows scheduled task runs /tray with elevated rights at sign-in for the registering account. It leaves the power plan unchanged. Disable before moving or deleting the executable.
