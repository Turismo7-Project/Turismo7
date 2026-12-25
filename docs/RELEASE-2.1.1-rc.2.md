# Turismo7 2.1.1-rc.2 (2026-12-25)

Release candidate with the latest flag/Rig and upstream GT7 fixes.

## What changed

- **FEAT-RT-308 (GT7 country flag):** the Player/Country choice is now applied offline by a renderer route (SHADGT_OFFLINE_COUNTRY=1) and, for compatibility with older layouts, by patching the GT7 "UN\0\0" fallback literal found in the executable. Setup logs the match/site used.
- **Rig tab:** removed the remaining user-visible "RyGT" SimHub product name in favor of "Turismo7" and added PT-BR text. Technical identifiers remain unchanged for compatibility.
- **FIX-GT7-330:** Play keeps a GT7 1.73 executable edited by a mod, since setup now compares the conversion inputs rather than the converted executable hash.
- **FIX-GT7-331:** 30 fps track cameras no longer drop to 9 fps above 60 fps in countdown, pit stop and post-race views; pit-stop controls remain available.

## Notes

- This is a release candidate. Stable remains 2.1.0; 2.1.1-rc.1 remains available.
- Validate the flag in both the launcher and an offline GT7 race, and share logs/CUSA24769/setup.log if it remains incorrect.
