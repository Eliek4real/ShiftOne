# Changelog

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

## 5.1.0 (local)

- Add AC Competitive mode with Intel hybrid scheduling preference and native AMD scheduling.
- Verify Windows restore point identity before optional combined activation.
- Compare the current and temporary Competitive plans in Apex. Include 0.1% low and long-frame percentage.

## 5.0.0

- Add CPU Center, Intel efficiency classes, AMD L3 groups and parked thread counts.
- Add manual and automatic Gaming sessions, optional PresentMon data and local HTML reports.
- Add display adapter inventory, power diagnostics, opt-in battery policy and 20 checks.
- Keep stable 4.0 settings and energy history.

## 5.0.0-preview.1

- Add sidebar navigation, overview, hardware detection and energy summaries.
- Add driver-limited NVIDIA power reductions with explicit confirmation and recovery.
- Compare two PresentMon captures and export an offline HTML report.
- Add manual release checks, local error codes and 13 offline checks.

## 4.0.0

- Add opt-in AutoShift app rules, priorities, idle fallback, session recovery and manual override.
- Add local XML rule import/export, optional pause hotkey and single-instance tray activation.
- Track sampled wall and component energy separately, with wall cost estimation and CSV export.
- Add 24 offline checks for automation, configuration and energy.

## 3.3.0

- Added an optional Start at sign-in toggle to the English and Chinese tray menus.
- Start in the tray with /tray without changing the active power plan.

## 3.2.0

- English on first launch with an in-app Simplified Chinese switch.
- Saved language choice independent of power plan identifiers.
- Localized tray menus, sensor messages and diagnostics.

## 3.1.0

- Separate desktop and gaming laptop controls.
- Administrator manifest and runtime privilege indicator.

## 3.0.0

- Adaptive desktop profile and two AC-only laptop profiles.
- GPU baseline comparison and temporary refresh rate trials.

## 2.x

- Power profiles, monitoring, recovery and optional diagnostics.
