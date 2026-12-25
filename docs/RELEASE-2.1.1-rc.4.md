# Turismo7 2.1.1-rc.4 (2026-12-25)

Release candidate integrating the upstream RyGT run 51695090968 changes represented in this branch.

## What changed

- **PERF-SGT-497:** updated PGO renderer profile trained on GT7 1.73 and GT Sport, including the 24/12/2026 RyGT development code.
- **FIX-GT7-330:** Play preserves a GT7 1.73 converted executable edited by a mod; setup inputs still trigger conversion when dump, update or profile changes.
- **FIX-GT7-331:** GT7 30 fps track cameras no longer fall to 9 fps at Race frame rates above 60.
- **FEAT-RT-308:** corrected offline country/flag handling with SHADGT_OFFLINE_COUNTRY=1 and executable fallback scanning.
- **FIX-RT-309:** robust retry for transient FFmpeg downloads in CI.

## Notes

- This is a release candidate. Stable remains 2.1.0.
- Validate renderer performance and the GT7 flag after installation.
