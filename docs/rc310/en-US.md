# Turismo7 3.1.0 RC2 · Validation guide

**Local testing on Windows x64.** The public version remains 3.0.0. This candidate awaits acceptance testing.

## Setup and recovery

1. Extract the entire archive to a new writable folder. Keep existing installations separate. Compare Get-FileHash on the ZIP with the external SHA-256 file.
2. Use Windows x64 and a current driver with Vulkan 1.3 and presentation support. The local relay requires the .NET 10 x64 runtime. DLSS requires compatible NVIDIA hardware and available components. No minimum VRAM capacity or frame rate is guaranteed.
3. Open Turismo7.exe, select US English and point Setup to your legitimate GT7 game folder. Wait for preparation and check the detected version. The local reference is CUSA24769 1.73. No game, credentials, saves or personal caches are included.
4. To use your progress, close the game and launchers. Back up user/savedata externally. Copy only the matching title directory into user/savedata in the empty installation. Never overwrite newer progress. Check identity, garage and credits. Restore only with the game closed and after verifying the backup.

## Settings and picture

Start with Automatic in Overview. Try Performance or Balanced on limited hardware. Compare Quality, Ultra, Fidelity and Fidelity+ individually. Custom offers individual adjustments. Check Picture after applying changes. Fidelity is preserved. Fidelity+ needs visual comparison and may increase VRAM use. Ray tracing, PS5 Pro parity and a separate TGE engine are unverified.

Check monitor resolution and aspect ratio. At 2560 × 1080, test native resolution without reconstruction, then FSR and DLSS where supported. Menus may use a 16:9 panel. Check text, edges, HUD, mirrors and the return from rewards. Compare SDR highlights in sunlight and tunnels. For HDR check Windows, display and game settings. Save keyboard, controller, wheel and graphics profiles. Export All settings to JSON, change one value, import and restart. Verify pedals, shifter and axes after reconnecting the wheel.

## Shaders, performance and Benchmark

Keep automatic caching enabled. First launch may compile more pipelines. Catalog scanning cannot guarantee coverage of all cars and tracks. Avoid copying caches between GPUs or drivers. Record first launch and repeat without clearing the cache. Change one variable at a time. Experimental dynamic loads for shader 0xcc0cbf1a were reverted after GPU faults. The offending instruction remains unidentified.

Start the optional monitor before launching the game with the command below. Use -Hardware for additional CPU and GPU engine samples every three seconds, or -Last after exit to analyze the latest CSV. Ctrl+C stops monitoring. Local logs may contain paths and identifiers. Redact private data before sharing.

The report in launcher/Benchmark measures distinct game frames, excluding frame generation. Separate full sessions from racing. An asterisk indicates possible demo footage. The monitor writes P50, P95, P99, 1% Low and 0.1% Low to logs/Homologacao. The lows use the average of the slowest frame times. Peaks include pauses. Vulkan memory figures do not measure total GPU usage. Compare equivalent events, weather, camera, hardware, driver, player and cache conditions.

## Online, content and support

In Online, host a game and create a private invitation. The guest should use the same RC and game version and join by invitation. Keep the code private. Check connectivity and latency, open the in-game lobby, create a room and check its visibility on the other PC. Remove incompatible filters. Test joining, starting, traffic, reconnecting and closing. Launcher connectivity does not confirm room visibility. Testing across networks is pending.

The unavailable store returns cancellation. No purchase, authorization or paid credits are generated. Use Power Pack only with authorized content. Sophy requires your own compatible files. Sophy 3.0 and Power Pack progression await validation. For black screens, shader failures or device loss, retain stdout.log, stderr.log, setup.log and the CSV before restarting. Note track, vehicle, time and last action.

## Changes and limits

Unified Windows and guest package, portable profiles, persistence improvements, Benchmark, three languages and session recovery. RC2 protects profile folders, reduces telemetry flush frequency and adds spike analysis. Gameplay, services, physical peripherals and performance still need acceptance tests. See AUTHORS.md, LICENSE, THIRD_PARTY_NOTICES.md and licenses for credits and licensing.

```powershell
powershell.exe -NoProfile -File .\tools\validation\Monitor-RC.ps1
```

## RC2

Automatic limits preload workers by CPU and local GPU memory. Reports include P50, P95, P99, 0.1% Low and spikes above 100 ms. With -Hardware, process dedicated memory depends on Windows counters. Blank readings mean unavailable.
