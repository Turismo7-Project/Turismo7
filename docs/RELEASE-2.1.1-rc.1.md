# Turismo7 2.1.1-rc.1 (2026-12-25)

Release candidate with launcher UI fixes after 2.1.0.

## What changed

- **FIX-RT-307 (UI/branding):** replaced remaining user-visible "RyGT" launcher wording with "Turismo7"/neutral wording (error title, crash log folder name, setup/library/import messages, Rig page labels). Technical compatibility identifiers were preserved (RYGT_*/SHADGT_*/SHARED_*, /rygt/ routes, X-RyGT-*, legacy .RyGT.ini/RyGT.ini detection, legacy invite/prefix behavior) to avoid breaking functionality and upstream compatibility.
- **FIX-RT-307 (PT-BR):** added/applied Portuguese translations for Player/Country (flag) UI and adjusted messages that were still showing raw English/RyGT text when PT-BR was selected.
- **FIX-RT-307 (GT7 country flag):** made offline GT7 country-flag patch application defensive for GT7 layouts where the fixed 1.71 RVA/signature does not match (keeps 1.71 exact patch; falls back to scanning the instruction pattern and logs the result in logs/CUSA24769/setup.log).

## Notes

- This is a **release candidate** for validation. Stable remains 2.1.0.
- If the GT7 flag still does not change in your build, check logs/CUSA24769/setup.log for the "Country ..." line and share it for follow-up.
