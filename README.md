<p align="center"><img src="assets/turismo7/wordmark.png" alt="Turismo7" width="540"></p>

# Turismo7 3.1.6

[Português](README.pt-BR.md) · [English](README.md) · [Español](README.es-ES.md) · [Docs](docs/README.md) · [3.1.6](docs/RELEASE-3.1.6.md)

![Turismo7 · Launcher](assets/turismo7/launcher-3.1.0.png)

[Setup and saves](docs/GUIDE.md) · [Picture and performance](docs/PERFORMANCE.md) · [Shaders](docs/SHADERS.md) · [Experimental online](docs/ONLINE.md)

**A Windows x64 launcher and Vulkan runtime for a player-provided racing title.** Prepare your installation, tune how it runs, and launch from one place.

**Graphics+** brings image quality and performance controls together in a simpler Graphics tab. Start with **Balanced** or choose **Custom** to fine-tune individual effects.

**PREPARE / TUNE / DRIVE** — Your setup. Your line.

**Creator and developer:** [ms-fastt](https://github.com/ms-fastt). Turismo7 is independently maintained and includes credited upstream contributions; see [Authors](AUTHORS.md) and [License](LICENSE).

**Community:** [YouTube — Turismo7 Project](https://www.youtube.com/@Turismo7Project) · [Discord](https://discord.gg/NHk2HPk5xw) · [Feature guide](docs/FEATURES.md)

## Your route through Turismo7

**01 / GARAGE** · [Set up and launch](#quick-start). Verify the download and prepare your own supported files.

**02 / COCKPIT** · [Explore the features](#features) and [graphics compatibility](#amd-and-nvidia-compatibility). Tune display, rendering and controls for your hardware.

**03 / TELEMETRY** · [Measure performance](#performance). Compare the same scene, distinguish cold and warm cache, and check frame pacing as well as image quality.

**Go deeper:** [Player guide](docs/GUIDE.md) · [Performance](docs/PERFORMANCE.md) · [Shaders](docs/SHADERS.md) · [Online](docs/ONLINE.md) · [Contributing](CONTRIBUTING.md)

<!-- FEAT-RT-194 -->
## Windows x64 downloads

**3.1.6 · Stable** · [Windows x64](https://github.com/Turismo7-Project/Turismo7/releases/download/v3.1.6/Turismo7-3.1.6-Windows-x64.zip) · [SHA-256](https://github.com/Turismo7-Project/Turismo7/releases/download/v3.1.6/Turismo7-SHA256.txt) · [Release notes](https://github.com/Turismo7-Project/Turismo7/releases/tag/v3.1.6)

**Experimental online play.** No public relay is included. Cross-network racing still needs validation. [Online guide](docs/ONLINE.md)

One ZIP includes solo, host and guest modes. Check the SHA-256, back up saves and extract to a new folder. Game files are not included.

## What’s new in Turismo7 3.1.6

Customize **Overlay T7** and press Ctrl + F8 to toggle it. Ctrl + F searches Display and Graphics. Compare profiles, export benchmarks and configure automatic backup archiving. VR remains experimental.

## What’s new in Turismo7 3.1.5

Minor fixes and improved settings layout. The FPS counter is now **Overlay T7**. Graphics groups monitor mirrors, particles and a single three-mode Vulkan selector that preserves existing preferences. VR remains experimental.

## What’s new in Turismo7 3.1.4

- Track performance on a horizontal Turismo7 strip with adjustable opacity and CPU temperature via LibreHardwareMonitor or OpenHardwareMonitor, compare sessions and export results.
- Extend the shadow range while preserving the near split. Verify save backups and calibrate pedal deadzones.
- **Experimental VR** is available under Display → VR · OpenXR. Activate the headset runtime before playing. Monitor mirror scaling and adaptive particle resolution are also experimental and optional.

## What’s new in Turismo7 3.1.3

- Adjust texture sharpness per preset and wet road and car reflections separately in Custom.
- Advanced graphics now groups Vulkan compatibility and NVIDIA parallel rendering. Both are optional and off by default.
- Keep the classic T7 wheel or display a model-specific diagram. This release also improves shader caching, AMD compatibility and wheel feedback.

## What’s new in Turismo7 3.1.2

- **Graphics and performance.** Choose Performance, Balanced, Fidelity, Ultra or Custom to control shadows, reflections and spectators. Balanced and Fidelity use native-resolution MLAA. This update fixes ultrawide cropping in Fidelity and adjusts caching and texture filtering.
- **Benchmark.** Game FPS, 1% and 0.1% lows, frame times, percentiles and spikes. Generated frames are excluded. Possible demo samples are flagged.
- **Profiles and progress.** Combined controller, keyboard, wheel and graphics exports, restore support, upgrade protection and GT Auto persistence improvements.
- **Launcher.** New panoramic T7 background, English, Brazilian Portuguese and Spanish, transparent startup and language switching fixes.
- **Experimental online play.** Private invites, reconnection, network diagnostics and each player's last lobby search. A connected session does not guarantee a visible room. Shared relay requires a separately configured service. Use matching versions and see [Experimental online](docs/ONLINE.md).

## Which graphics profile should I use?

| Goal | Recommended setting |
| --- | --- |
| Prioritize smooth gameplay | Start with **Balanced**. Try **Performance** for a lighter workload. |
| Bring out car detail | **Fidelity** builds on Ultra with richer SDR race colors and native-resolution sharpening. It may lower frame rates. |
| Control glare in sunlight | Try **Moderate** under **SDR highlight reduction**. Compare with **Strong** if bright pavement or paint still loses detail. |
| Tune the image for your display | Adjust anisotropic filtering, contrast and SDR sharpening. Compatible ultrawide setups also have FSR 3.1 controls. |

**Overview and Picture** share the same profile. First-run settings adapt to your hardware. To compare profiles, drive the same section with the same camera and resolution after the cache has warmed up.

### Performance and shaders

- **Automatic** is recommended for driving. Version 3.1.1 reuses compatible pipeline records and streamlines native SDR processing. New effects may still require compilation during a race.
- **Manual menu preparation** lets you start and pause preparation of known pipelines. Select the mode before launching GT7, then click **Start** in the launcher once you reach the game menu. Pause before loading a race.
- **Car and track catalog (test)** starts from the World Map without manual selection. Minimizing pauses new loads. **Stay in the menus** because loading a race in this mode may cause a hang. When finished, close GT7 and switch back to Automatic.

### Launcher and in-game features

- **Saves** are checked before play, with backup and restore support. Updates avoid nesting previous backups inside new ones.
- **Interface** improvements include shader progress in the launcher language, Turismo7 branding and a GitHub shortcut exclusive to the GT7 title screen.
- **Camera and diagnostics** include a redesigned F4 panel and a GT7 Debug Menu switch in the Installation tab.
- **Experimental online play** includes a guide to hosting and joining rooms, session checks and revised lobby filters. Connections across separate networks still need verification.

**Earlier releases:** [2.0.1 · Original menu sounds](docs/RELEASE-2.0.1.md) — adjust the volume in **About → Menu sounds**.

[Turismo7 2.0.0 · Launcher, updates and experimental multiplayer](docs/RELEASE-2.0.0.md)

### Earlier highlights: 2.0.0

- **Choose weight units independently of language.** In **Settings → Display → Weight unit**, select kg or lbs. For example, keep the menus in English and see vehicle weight in kilograms. Choose **Automatic** to follow the game language. Restart GT7 through the launcher to apply the change.
- **Vulkan diagnostics.** Set the log level to `Info` before starting the game. Search for `Graphics APIs` in `logs/CUSA24769/stdout.log`. The `render` field identifies the API that draws the scene. The `presentation` field shows how frames reach the screen, through Vulkan or DXGI in hybrid HDR10 mode.

## Quick start

1. Download the **Windows x64 ZIP** and its `Turismo7-SHA256.txt` from the same release. Compare the published hash with `Get-FileHash .\Turismo7-*-Windows-x64.zip -Algorithm SHA256` before extracting.
2. Extract the entire ZIP to a writable folder. You need Windows x64, a Vulkan-capable graphics driver, and your own supported game files and required system components. Find the supported revision and setup requirements in the [installation guide](docs/GUIDE.md#install-and-launch).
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

## AMD and NVIDIA compatibility

The launcher lists adapters reported by Vulkan. On a multi-GPU system, select the discrete adapter in the launcher before comparing results. Start with upscaling and frame generation set to **Off** and verify startup, menu transitions, and one race before enabling optional effects.

| Graphics path | AMD Radeon | NVIDIA GeForce | Turismo7 validation |
| --- | --- | --- | --- |
| **Base Vulkan rendering** | Available with a compatible driver | Available with a compatible driver | Radeon RX 5500 XT detected in Vulkan and covered by an earlier recorded race. GeForce game execution remains unverified. |
| **FSR 1** | Selectable | Selectable where supported | Spatial upscaling path in the launcher. Performance and image quality vary with the output resolution. |
| **FSR 3.1** | Optional on compatible devices | Optional on compatible devices | Requires the FidelityFX Vulkan component. Upscaling and frame generation have separate controls and need independent testing. |
| **DLSS Super Resolution** | — | GeForce RTX with the required NVIDIA files | The launcher includes a component download option. In-race validation on RTX is pending. |
| **DLSS Frame Generation** | — | RTX 40 series or newer, subject to component and driver support | Optional. Validate the regular render path and DLSS Super Resolution first. |

See the vendor references for [AMD FidelityFX](https://gpuopen.com/fidelityfx-super-resolution-3/) and [NVIDIA DLSS](https://www.nvidia.com/en-us/geforce/forums/geforce-graphics-cards/5/555374/dlss-4-faq/). The table describes available project paths and the evidence for each.

### What has been verified

- **AMD hardware:** Vulkan enumerated a Radeon RX 5500 XT with device API version 1.4.315. The historical AMD reference capture below provides measured frame pacing and graphics memory use.
- **Launcher and setup:** the automated regression run passed 467 launcher checks and 103 setup checks. The render-scale suite also checked startup patches, dimensions, cleanup and rejection of conflicting changes.
- **NVIDIA hardware:** no GeForce device was available for this validation. There are no RTX performance numbers or NVIDIA race results to report yet.

### Validate a graphics profile

| Step | What to check |
| --- | --- |
| **Start with native rendering** | Launch with optional features off. Check the image and pacing from the home screen through loading, the garage, a race, the HUD, and the return to menus. |
| **Test one option at a time** | Enable either an upscaler or frame generation. Check camera cuts, replays, HUD edges and response to controls. Repeat the same scene to isolate the change. |
| **Retest after a driver or release change** | Start with the same graphics settings and identify cold-cache and warm-cache runs before drawing conclusions. |
| **Confirm online separately** | Use a known working profile and an invitation to enter a real hosted session. Record whether joining and returning to the menus work. |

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

Close the game and open **Settings → About → Updates → Update from ZIP**. Select the Windows ZIP and SHA-256 file from the same release. The launcher checks the package and backs up saves and profiles before installation. **Roll back to previous version** restores the previous program files while keeping current progress and settings. If the launcher cannot open, run `update/Turismo7-Recovery.exe` from the installation folder. [Update and recovery guide](docs/GUIDE.md#update-and-recover)

## How the package fits together

| Component | Role |
| --- | --- |
| **Launcher** | Prepares the installation, stores per-game options, selects the Vulkan adapter, and starts the runtime. |
| **Converter and runtime** | Prepare the required player-provided files and load the scene, controls, and saved progress. |
| **Vulkan renderer** | Presents frames, manages shader and pipeline caches, and exposes graphics options supported by the device. |
| **Update and recovery tools** | Verify the downloaded package, back up saves and profiles, and support recovery after an interrupted update. |
| **Online tools** | Handle invite-based sessions. A GPU feature can be evaluated independently of joining a session. |

## Troubleshooting

| Symptom | First check |
| --- | --- |
| **Play** is unavailable | Review the setup log and confirm the selected source folders still exist. |
| Image changes size between menus and races | Check the desktop resolution in borderless mode, then verify the output resolution and aspect ratio in **Display**. |
| Stutter on the first pass | Repeat the same route and compare frame times with the cache retained. |
| Cannot join an invitation | Check the selected account, confirm the session is still open, and ask the host to verify connectivity. |
| Startup fails | Open the logs through **About → Folders**. Share the project version and the failing step when reporting an issue. Remove private paths and account data from copied logs. |

## Report a compatibility result

Open a report with the Turismo7 version, GPU model, driver version, output and internal resolutions, graphics options used, and the exact step that succeeds or fails. For a performance report, include a repeatable replay, capture duration, and paired frame-time measurements. Remove account details and private paths before attaching logs. [Issue tracker](https://github.com/Turismo7-Project/Turismo7/issues)

## Project information

[Release notes](https://github.com/Turismo7-Project/Turismo7/releases) · [Build guide](docs/BUILDING.md) · [Credits](AUTHORS.md) · [License](LICENSE) · [Third-party notices](THIRD_PARTY_NOTICES.md)

Turismo7 is an independent project. Product names in the compatibility guide identify the files required for setup.
