# Turismo7 3.1.0 · Picture and performance

[Português](DESEMPENHO.md) · [English](PERFORMANCE.md) · [Español](RENDIMIENTO.md) · [Docs](README.md) · [Windows x64](https://github.com/Turismo7-Project/Turismo7/releases/tag/v3.1.0)

[Setup and saves](GUIDE.md) · [Picture and performance](PERFORMANCE.md) · [Shaders](SHADERS.md) · [Experimental online](ONLINE.md)

## Settings and picture

Start with Automatic in Overview. Try Performance or Balanced on limited hardware. Compare Quality, Ultra, Fidelity and Fidelity+ individually. Custom offers individual adjustments. Check Picture after applying changes. Fidelity is preserved. Fidelity+ needs visual comparison and may increase VRAM use. Ray tracing, PS5 Pro parity and a separate TGE engine are unverified.

Check monitor resolution and aspect ratio. At 2560 × 1080, test native resolution without reconstruction, then FSR and DLSS where supported. Menus may use a 16:9 panel. Check text, edges, HUD, mirrors and the return from rewards. Compare SDR highlights in sunlight and tunnels. For HDR check Windows, display and game settings. Save keyboard, controller, wheel and graphics profiles. Export All settings to JSON, change one value, import and restart. Verify pedals, shifter and axes after reconnecting the wheel.


## Shaders, performance and Benchmark

Keep automatic caching enabled. First launch may compile more pipelines. Catalog scanning cannot guarantee coverage of all cars and tracks. Avoid copying caches between GPUs or drivers. Record first launch and repeat without clearing the cache. Change one variable at a time. Experimental dynamic loads for shader 0xcc0cbf1a were reverted after GPU faults. The offending instruction remains unidentified.

Start the optional monitor before launching the game with the command below. Use -Hardware for additional CPU and GPU engine samples every three seconds, or -Last after exit to analyze the latest CSV. Ctrl+C stops monitoring. Local logs may contain paths and identifiers. Redact private data before sharing.

The report in launcher/Benchmark measures distinct game frames, excluding frame generation. Separate full sessions from racing. An asterisk indicates possible demo footage. The monitor writes P50, P95, P99, 1% Low and 0.1% Low to logs/Homologacao. The lows use the average of the slowest frame times. Peaks include pauses. Vulkan memory figures do not measure total GPU usage. Compare equivalent events, weather, camera, hardware, driver, player and cache conditions.


Run the monitor from the program folder before GT7. Compare two runs with the same track, weather, camera, FPS limit and warm cache.

```powershell
powershell.exe -NoProfile -File .\tools\validation\Monitor-RC.ps1
```

Use `-Last` for the last report and `-Hardware` for optional counters. Blank readings mean unavailable. For similar average FPS, prefer higher 1% Low and lower P99 in ms.

## Choose a starting point

| Situation | First change | What to check |
| --- | --- | --- |
| First run or modest GPU | Start with **Automatic**. | 60 FPS is a target. Compare with a lower stable cap if pacing is uneven. |
| Image quality first | **Fidelity** builds on Ultra with richer SDR race colors and native sharpening. | Compare paint reflections, road markings and frame times. GPU cost may increase. |
| Bright sunlight | Try **Moderate** and then **Strong** SDR highlight reduction. | Compare bright pavement and tunnel exits on the same lap. Adjust contrast separately. |
| Blurry distant surfaces | Compare anisotropic filtering along a straight. | Reduce sharpening if signs or fences develop bright outlines. |

**Overview** and **Picture** share the active profile. Choose output resolution before internal resolution. Borderless mode follows the desktop. On a 2560 × 1080 display, start with the matching desktop resolution and aspect ratio. Native ultrawide preserves proportions where supported. Stretching may distort the image.

## Reconstruction and display

Use reconstruction off as your baseline. FSR 1 is spatial. For compatible ultrawide configurations compare FSR 3.1 at the same output resolution with the required FidelityFX component. DLSS Super Resolution requires a supported RTX GPU and NVIDIA components. Native sharpening controls may differ from those used by reconstruction. Test frame generation separately after measuring regular rendering. See the [hardware matrix](../README.md#amd-and-nvidia-compatibility).

Calibrate HDR output separately from SDR controls. For a graphics diagnosis, set logging to Info and check Graphics APIs in the game’s stdout.log. Vulkan renders the scene even if hybrid HDR presentation uses DXGI.

## Measure one change at a time

1. Repeat the same track, weather, camera, car and grid. Separate first-run [shader preparation](SHADERS.md) from normal driving.
2. Warm up the cache, then record two 60-second runs. Log driver, resolutions, profile, reconstruction, FPS, frame times, VRAM and visible pauses.
3. Compare frame times. A frame has about 16.7 ms at 60 FPS or 33.3 ms at 30 FPS. Large spikes can interrupt driving even with a high average.
4. If reducing internal resolution helps, compare reconstruction modes. If it does not, inspect per-core CPU load, the cap and shader activity before lowering quality further.

The [RX 5500 XT measurements](GT7_RX5500XT_VALIDATION.md) are historical data from a specific setup. They do not predict 3.1.0 performance on other devices.
