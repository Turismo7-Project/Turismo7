# Turismo7 3.0.0 · Picture and performance

[Português](GUIA.md) · [English](GUIDE.md) · [Downloads](https://github.com/Turismo7-Project/Turismo7/releases/tag/v3.0.0)

## Choose a starting point

| Situation | First change | What to check |
| --- | --- | --- |
| First run or modest GPU | Keep adaptive defaults and start with **Adaptive**. | 60 FPS is a target. Compare with a lower stable cap if pacing is uneven. |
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

The [RX 5500 XT measurements](GT7_RX5500XT_VALIDATION.md) are historical data from a specific setup. They do not predict 3.0.0 performance on other devices.
