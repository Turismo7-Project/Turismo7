<p align="center"><img src="assets/turismo7/wordmark.png" alt="Turismo7" width="540"></p>

# Turismo7

**A Windows x64 launcher and Vulkan runtime for a player-provided racing title.** Prepare your installation, tune how it runs, and launch from one place.

[Download](https://github.com/ms-fastt/Turismo7/releases/latest) · [Quick start](#quick-start) · [Features](#features) · [Performance](#performance) · [Português (Brasil)](README.pt-BR.md)

## Quick start

1. Download the **Windows x64 ZIP** and its `Turismo7-SHA256.txt` from the same release. Compare the published hash with `Get-FileHash .\Turismo7-*-Windows-x64.zip -Algorithm SHA256` before extracting.
2. Extract the entire ZIP to a writable folder. You need Windows x64, a Vulkan-capable graphics driver, and your own supported game files and required system components. Find the supported revision and setup requirements in the [installation guide](docs/GUIA.md#1-preparar-a-garagem).
3. Open **Turismo7.exe**, select the gear in the upper-right corner, then choose **Installation → Set up**. Select the required files and folders when prompted. Keep the input folders accessible after setup.
4. Return to the home screen and select **Play**. The launcher defaults to English (US). To change it, open **About → Launcher language**.

The download contains project tools and runtime components. Players provide their own game files and firmware.

## Features

| Area | What you can do |
| --- | --- |
| **Display** | Choose windowed, borderless, or exclusive fullscreen. Set output and internal rendering resolutions separately and enable HDR where supported. |
| **Ultrawide** | Use 21:9 at 2560 × 1080 across startup, menus, garage, loading screens, races, and HUD. Native mode renders a wide scene on compatible profiles. Stretched mode expands the image to fill the display. |
| **Graphics** | Set a frame cap and tune the graphics profile. Image reconstruction and frame generation depend on the driver, hardware, and installed components. |
| **Shader cache** | Reuse compatible shaders and Vulkan pipelines between sessions. Optional precompilation moves some of that work into startup. |
| **Controls and camera** | Configure keyboard, controller, or wheel inputs. Device-specific feedback and the in-race camera menu depend on the selected mode and device. |
| **Online sessions** | Host an invite-based session or use the **Account** tab to join from an invitation. Joining depends on the host's connectivity and service availability. |
| **Local extras** | View trophies from the supplied files and open folders for logs, shaders, and exported photos. |

## Performance

Frame time shows how consistently frames arrive. Use the median for typical pacing and the 95th and 99th percentiles to see longer delays. For reference, a steady **30 FPS** corresponds to **33.33 ms** per frame and **60 FPS** to **16.67 ms**.

### Reference capture

These figures come from one roughly 70-second, frame-capped time-trial capture. They provide an example of how to read the counters. Results at 21:9 or with different hardware require a separate capture. This measurement establishes no FPS gain over another version.

| Metric | Recorded result |
| --- | ---: |
| Median displayed frame time | 33.34 ms |
| 95th percentile frame time | 50.02 ms |
| 99th percentile frame time | 66.67 ms |
| Peak dedicated graphics memory | 3.67 GiB |
| Pipeline cache on disk | 7.20 MB, unchanged during capture |

### Run your own comparison

1. Use the same replay, camera, graphics settings, and capture window for both runs.
2. Record the first pass, then repeat with the cache left in place. To test a graphics change, repeat this pair with only that setting changed.
3. Record average FPS, 1% low, median and p95/p99 frame time, peak dedicated VRAM, and cache size. Check the image for artifacts and watch for stutter at transitions.
4. To keep image quality comparable, hold internal resolution, effects, HDR, and reconstruction settings fixed. Keep generated frames out of rendered-FPS comparisons or label them separately.

## Update without losing progress

Close the game and open **Settings → About → Updates → Update from ZIP**. Select the Windows ZIP and SHA-256 file from the same release. The launcher checks the package and backs up saves and profiles before installation. **Roll back to previous version** restores the previous program files while keeping current progress and settings. If the launcher cannot open, run `update/Turismo7-Recovery.exe` from the installation folder. [Update and recovery guide](docs/GUIA.md#4-atualizar-e-preservar-o-progresso)

## Troubleshooting

| Symptom | First check |
| --- | --- |
| **Play** is unavailable | Review the setup log and confirm the selected source folders still exist. |
| Image changes size between menus and races | Check the desktop resolution in borderless mode, then verify the output resolution and aspect ratio in **Display**. |
| Stutter on the first pass | Repeat the same route and compare frame times with the cache retained. |
| Cannot join an invitation | Check the selected account, confirm the session is still open, and ask the host to verify connectivity. |
| Startup fails | Open the logs through **About → Folders**. Share the project version and the failing step when reporting an issue. Remove private paths and account data from copied logs. |

## Project information

[Release notes](https://github.com/ms-fastt/Turismo7/releases) · [Build guide](docs/BUILDING.md) · [Credits](AUTHORS.md) · [License](LICENSE) · [Third-party notices](THIRD_PARTY_NOTICES.md)

Turismo7 is an independent project. Product names in the compatibility guide identify the files required for setup.
