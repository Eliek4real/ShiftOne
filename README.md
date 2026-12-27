# Shift One

## 6.2.0 · AAA Eco

Gaming, Power modes, /aaa or AutoShift. AC only, Balanced base, EPP 70, CPU 5–100%, boost enabled. GPU limit unchanged. Prefer the in-game limiter. Optional 60/90/120 FPS caps require RTSS running from C:\Program Files (x86)\RivaTuner Statistics Server. Choose the game EXE (ASCII filename only). Caps persist by EXE name across mode changes. Select the same EXE to restore its prior cap. Newly created profiles may remain. Restore caps and plan and remove newer rules before downgrading. RTSS writes and in-game results remain untested.

## 6.1.1 · Eco Gaming (AC)

Power modes → Desktop PC → Eco Gaming, tray, AutoShift or /ecogame. Clones Windows Balanced. CPU min/max 5%/100%, idle enabled, boost enabled, EPP 50. Inherits parking, PCIe and display settings. No GPU cap changes. Results vary by hardware and game. Restore the original plan before downgrading to remove the new profile key.

## 6.1.0 local · Auto calculation

Open Tuning Center → Auto. Uses the separately installed AMD Ryzen Master SDK command-line getters with administrator privileges for CO, live timings and EXPO where supported. Rescan after changing hardware settings. Missing values stay unavailable. Intel voltage offsets remain manual.

CO projections take a two-step trial toward −12. Memory projections round cycle counts up at the next 200 MT/s grid point at least 100 MT/s away, within worksheet bounds. tRCD uses read timing. No assumption of achievable speed. Quick screening checks current settings only. A failure, cancellation or inaccessible event log pauses CO projection. No BIOS writes or guaranteed stability.

## 6.0.0 local · Tuning Center

- NVIDIA per-game worksheet with four scenarios, editable display Hz, optional FPS ceiling and manual Reflex selection. Confirm G-SYNC support separately. The 3 FPS margin is a trial value.
- Manual AMD group 0 core notes and Intel offset calculator. Steps of 2 CO or 5 mV stop advancing at -12 CO or -50 mV. Optional separate PL trial uses 90% of input limits. No candidate is guaranteed stable. Confirm firmware numbering, platform support and manufacturer limits. Copy notes before exit.
- DDR4 and DDR5 tRFC1 minimum cycles use user-supplied chip specifications. IC labels are for reference only.
- Save work before quick checks. One thread per physical core in group 0, 2 seconds each, then four 64 MiB patterns. WHEA queries count up to 100 events and show five newest IDs and times. Check Event Viewer separately if access is denied. No fault attribution or certification.
- No automatic voltage, BIOS or NVIDIA writes. System restore points cannot undo firmware tuning.

## 5.2.0 local · Memory Lab

Choose DDR4 or DDR5, check firmware data, enter base timing cycles, target MT/s and optional target CL. Compare equal-time cycle counts rounded up. tREFI shows interval only. Read-only estimates. No profile detection, timing readback, BIOS writes or stability testing. Rescanning or exiting clears input.

## 5.1.0 · Local build · Windows x64

Exit the old version and disable its sign-in task before moving executables. Run ShiftOne.exe with administrator rights. The GitHub link below points to the public release.

- Open Optimize on AC power. Competitive copies Windows Balanced and changes AC settings only. CPU max 100%, boost policy 2, energy preference 0 and PCIe link savings off can increase heat and power. Intel CPUs with multiple efficiency classes prefer P-cores for long threads and retain E-cores. Other CPUs including AMD X3D keep Windows scheduling and Balanced parking.
- To compare first, start Apex in the firing range on your usual plan, stop automatic sessions and choose Start Apex A/B with PresentMon available. Return within 12 seconds. Repeat the same scene and cap for two 60-second captures separated by 8 seconds. The temporary plan is reverted after testing. Compare frame times across repeated runs.
- Restore point + apply requires a newly verified Windows point. If verification fails check System protection. Apply only, rules and temporary tests do not create points. Create restore point is also available separately. To revert a plan use Previous plan. Before downgrading remove Competitive rules and restore your original plan.

## 5.0.0 · CPU Center and Gaming

[Windows x64 release](https://github.com/Eliek4real/ShiftOne/releases/latest) · .NET Framework 4.8

Disable sign-in launch and exit the old version first. Use a fixed administrator-protected folder and restore sign-in if needed. Stable 4.0 rules and energy history carry over. Transfer preview rules through XML.

- CPU Center shows processor group 0, per-core load and parked thread counts. Intel P/E labels are inferred from Windows efficiency classes. Ambiguous classes are not labeled LP E. AMD L3 groups approximate CCDs. These system readings do not show game affinity.
- Gaming records manually or via enabled game, CCD or gaming laptop rules. Add the actual game executable in AutoShift, save and enable auto-record in Gaming. Recording is independent of plan switching. After a five-second exit grace period the report is saved. Use manual recording for inaccessible processes. The last 30 summaries and game names stay local. Attach a single-game PresentMon CSV for FPS metrics and export HTML. There is no automatic FPS capture.
- Optional battery switching requires AutoShift and an available Windows Power saver plan. Reconnecting AC re-evaluates rules. GPU health lists Windows display adapters. Limit controls require compatible NVIDIA GPU 0.
- **Overview** shows hardware and a 60-second power chart. A dash means no sample. Energy shows 1, 7 and 30 day totals for recorded intervals.
- **GPU health** reads NVIDIA GPU 0 via System32 NVIDIA SMI. Only lower limits within the reported range are offered. This is a driver setting, not measured power. Restore manually before exiting. Normal exit attempts to restore an unchanged limit, but interruption can leave the limit applied. Reopen GPU health to review it. Do not combine with other GPU tuning tools.
- **Compare** takes two PresentMon CSV files. Use the same scene, one changed setting and 55–65 seconds per capture. Export a local HTML report. Small differences need repeated trials.
- **Settings** checks stable GitHub releases only on request and shows a limited local log of error codes.

Validated offline, with local Ryzen and NVIDIA readouts and a short manual session. Intel and battery logic use simulations. Hardware writes, restoration, live games, other GPU vendors and network update checks need device testing.

## What's new in 4.0



1. Open **AutoShift**, choose a preset, add the game EXE (not its launcher) and check **Enable rules**. Preview matches running apps without switching. The top matching rule wins. Select a row, choose another preset and click **Set mode** to edit it. Save to apply.
2. After two matching scans, Shift One uses the selected plan. After five seconds without matches it returns to the starting plan, provided it still controls the current plan. An optional idle threshold in minutes uses Quiet office when no applications match. Zero disables idle detection. Input inactivity can include unattended renders, downloads and playback.
3. Manual changes take priority until the rules clear. Pause from the tray or opt into Ctrl+Alt+F10. Pause retains the current plan and ends that session. Resume starts from the current plan. Closing the application normally tries to return from an active automatic session. After an interruption, review the session in AutoShift.
4. Optional energy history retains 30 sampled days locally. Use Refresh to update the view or export CSV. Wall and CPU + GPU estimates are separate. Only valid wall intervals and a positive USD/kWh price produce a cost estimate. Monitoring pauses, sleep gaps and unavailable sensors can leave coverage incomplete.
5. Exported XML contains absolute application paths. Import replaces the editor list, with automation, recording and the hotkey switched off until reselected. Review and save. Local settings and readings are in %LOCALAPPDATA%\ShiftOne. Keep exports private.

Offline checks cover rule logic, configuration validation, energy integration and the existing mode tests. Protected processes may be inaccessible. Verify your own game, AC changes and restart behavior before relying on unattended operation. No performance or savings guarantee.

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
