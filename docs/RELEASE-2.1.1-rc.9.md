# Turismo7 2.1.1-rc.9 (2026-12-25)

Release candidate with the Garage/Job-thread crash mitigation and GT7 country flag fix.

## What changed

- **FIX-RT-313:** `garage60` is opt-in. Aggregate 1080p/Full presets no longer enable GT7 mode 5 implicitly after the 1.73 Job-thread crash.
- **FEAT-RT-312:** exact `UN\0\0` GT7 1.73 literals are found across PE sections and patched with the selected country.
- **FIX-RT-310:** exact offline country code is passed to the NP renderer routes.
- Includes the RC.4 PGO profile and FIX-GT7-330/331 fixes.

## Validation

- Select a non-US country and verify its flag offline.
- Leave Garage 60 off when using aggregate presets and test environment changes.