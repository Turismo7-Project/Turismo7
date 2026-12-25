# Turismo7 2.1.1-rc.7 (2026-12-25)

Release candidate with the final NP country syntax fix and GT7 safeguards.

## What changed

- **FIX-RT-311:** corrected the final C++ syntax error in the offline NP country helper.
- **FIX-RT-310:** exact selected GT7 offline country is passed to the renderer.
- **Garage/Car Viewer:** existing garage 60 FPS stays independent; the experimental Car Viewer environment 60 FPS option remains off by default.
- Includes the RC.4 PGO profile and FIX-GT7-330/331 fixes.