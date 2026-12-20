# Manual release checks

Record OS build, hardware, baseline plan and driver versions before testing. Keep a copy of any existing recovery state. Do not publish raw diagnostic logs.

| Check | Expected result |
| --- | --- |
| Fresh launch | UAC prompt for the release build. English on first launch. |
| Language | Switch both ways and restart. Verify saved choice, menus, diagnostic list and current plan. |
| Plan recovery | Switch profiles, use Back, then Restore. Compare with the original active plan. |
| Laptop | Check AC gating, unplug under load, reconnect, then verify the selected plan and battery behavior. |
| CPU sensors | Compare PPT or CPU Package against the same source and sampling window. Missing sensors must not produce fabricated values. |
| Display | On a supported spare display, test cancel, timeout and normal exit. Record whether the original mode returns. |
| Meter | Compare fresh, missing and stale meter input. Verify that stale wall power is excluded. |

## Measurements

For a power comparison, keep the workload, monitor configuration and sampling interval fixed. Run at least three trials per profile. Report the meter source and the range of measured values. For games include FPS, 1% lows, temperature and test duration. Keep estimates separate from measurements.
