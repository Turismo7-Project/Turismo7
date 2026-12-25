# Turismo7 2.1.1-rc.3 (2026-12-25)

Release candidate with robust CI download recovery and GT7 fixes.

## What changed

- **FIX-RT-309 (CI):** FFmpeg downloads now retry transient HTTP 503/URL failures up to five times with backoff and use .part files, preventing partial archives from reaching the renderer build.
- **FEAT-RT-308 (GT7 country flag):** offline country/flag handling via SHADGT_OFFLINE_COUNTRY=1 plus executable fallback scanning.
- **Rig tab:** remaining visible "RyGT" SimHub hint replaced by "Turismo7".
- **FIX-GT7-330 / FIX-GT7-331:** converted executable mod preservation and 30 fps track-camera refresh fix.

## Notes

- This is a release candidate. Stable remains 2.1.0.
- Validate the Windows package and the GT7 flag after installation.
