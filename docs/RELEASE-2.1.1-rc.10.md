# Turismo7 2.1.1-rc.10 (2026-12-26)

Release candidate from `2.1.1-restart` (based on stable `v2.1.0`) with the GT7 offline country-flag fix.

## What changed

- **FIX-RT-316:** The launcher now finds GT7's offline `"UN\0"` country fallback block in executable sections (1.71 and 1.73) and patches it with the country selected in the Game page, so the chosen flag appears in races, results and helmet instead of a globe.
- **FIX-RT-315:** Replaced remaining user-visible RyGT mentions in the launcher with Turismo7 (Rig tab, GT7 messages/dialogs, assembly copyright and PT-BR hints). Technical names/IDs remain unchanged.

## Notes

- This is a pre-release. Stable remains 2.1.0.
- Validate the selected country flag in GT7 1.73 races after installation.
- The previously reported post-2.1.0 crash was not reproduced/fixed by this RC; report with `logs\CUSA24769\setup.log` and `stderr.log` if it still occurs.
