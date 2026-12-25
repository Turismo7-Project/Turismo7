# Turismo7 2.1.1-rc.6 (2026-12-25)

Release candidate correcting the RC.5 renderer build failure and GT7 issues.

## What changed

- **FIX-RT-311:** fixed the RC.5 C++ declaration/syntax failure in the NP country code.
- **FIX-RT-310:** exact selected country remains available offline for GT7 1.73.
- **Garage/Car Viewer:** existing garage 60 FPS stays independent from the experimental Car Viewer 60 FPS option, which remains off by default.
- Includes the RC.4 PGO profile and FIX-GT7-330/331 fixes.

## Validation

- Test a non-US country in GT7 offline and inspect setup.log.
- Test environment changes in Car Viewer; the game should not crash.