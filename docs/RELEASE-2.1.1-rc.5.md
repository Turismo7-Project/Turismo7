# Turismo7 2.1.1-rc.5 (2026-12-25)

Release candidate correcting GT7 offline country/flag handling.

## What changed

- **FIX-RT-310:** the launcher now sends the exact selected two-letter country to the renderer (`SHADGT_OFFLINE_COUNTRY=br`, `us`, and others), instead of only `1`.
- The renderer's `sceNpGetAccountCountry` and `sceNpGetAccountCountryA` return this country while signed out, even if `users.json` has not loaded yet.
- The existing executable fallback patch remains for GT7 1.71/1.73 layouts.
- Includes the RC.4 PGO profile and FIX-GT7-330/331 fixes.

## Validation

- Test the Country/Region selector and start GT7 offline with a country other than US.
- Check `logs/CUSA24769/setup.log` for the `Country ...` line.