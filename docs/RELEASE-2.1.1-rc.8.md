# Turismo7 2.1.1-rc.8 (2026-12-25)

Release candidate correcting the GT7 1.73 offline country/flag fallback.

## What changed

- **FEAT-RT-312:** GT7 1.73 executables are scanned for exact `UN\0\0` fallback literals across PE sections, when the 1.71 LEA signature is absent.
- The launcher patches every matching country literal with the exact selected country code and keeps the NP offline route.
- The experimental FPS gate for Car Viewer was removed; it did not resolve the crash reproduced in the supplied logs.

## Validation

- Select Brazil or another non-US country and start GT7 offline.
- Check `logs/CUSA24769/setup.log` for the exact `UN`/RVA patch line.