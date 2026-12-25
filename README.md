<p align="center"><img src="assets/turismo7/wordmark.png" alt="Turismo7" width="540"></p>

# Turismo7

**A Windows x64 launcher and Vulkan runtime for a player-provided racing title.** Prepare your installation, tune how it runs, and launch from one place.

[Downloads](#windows-x64-downloads) · [Quick start](#quick-start) · [Features](#features) · [AMD and NVIDIA](#amd-and-nvidia-compatibility) · [Performance](#performance) · [Português (Brasil)](README.pt-BR.md)

<!-- FEAT-RT-194 -->
## Windows x64 downloads

Turismo7 runs a player-provided copy of Gran Turismo 7 (US CUSA24769 or Europe CUSA24767,
update 1.71 or 1.73) on Windows x64. The game is not emulated: the converter turns the game's
executable into `Gran Turismo 7.exe`, the game code runs directly on your CPU, and Turismo7's
libraries stand in for the PS4 system. Graphics go through
[shadGT](https://github.com/rygt-team/shadGT/tree/ryty-gpu)'s Vulkan renderer, built as the
game's video output library.

| Version | Best for | Files |
| --- | --- | --- |
| **2.1.0 · Stable** | Recommended for everyday play | [Download ZIP](https://github.com/Turismo7-Project/Turismo7/releases/download/v2.1.0/Turismo7-2.1.0-Windows-x64.zip) · [SHA-256](https://github.com/Turismo7-Project/Turismo7/releases/download/v2.1.0/Turismo7-SHA256.txt) · [Release notes](https://github.com/Turismo7-Project/Turismo7/releases/tag/v2.1.0) |
| **2.1.1-rc.1 · RC** | Validation build (launcher UI/PT-BR + GT7 flag fallback) | [Release notes](https://github.com/Turismo7-Project/Turismo7/releases/tag/v2.1.1-rc.1) |

[2.1.0 · GT7 1.73, rig and upstream integration](docs/RELEASE-2.1.0.md) ·
[2.0.1 · Original menu sounds](docs/RELEASE-2.0.1.md) ·
[Turismo7 2.0.0 · Launcher, updates and experimental multiplayer](docs/RELEASE-2.0.0.md)

### What’s new in 2.1.0

- **GT7 1.73 and the European release (CUSA24767).** One launcher sets up, imports and migrates saves for GT7 updates 1.71 and 1.73, with backups and rollback.
- **Experimental race frame rates above 60 fps** (90, 120, 144, 240 in offline races via `SHADGT_RACE_RATE`), adjustable shadow range and resolution, no spectators, sharper GT7 rendering, and full-width 21:9 race interface and HUD.
- **Rig page** for SimHub, Simucube Tuner ActivePedal, Qubic Manager and Sensit Cockpit, plus VR support in development and upstream performance and stability fixes.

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
| **Graphics** | Set a frame cap and tune the graphics profile. Image reconstruction and frame generation depend on the driver, hardware, and installed components. Higher-than-60 fps in GT7 offline races (`SHADGT_RACE_RATE`), shadow range and resolution, and spectator removal are available as experimental options. |
| **Shader cache** | Reuse compatible shaders and Vulkan pipelines between sessions. Optional precompilation moves some of that work into startup. |
| **Controls and camera** | Configure keyboard, controller, or wheel inputs. Device-specific feedback and the in-race camera menu depend on the selected mode and device. Sim rig and wheel smoothing options are available. |
| **Online sessions** | Host an invite-based session or use the **Account** tab to join from an invitation. Joining depends on the host's connectivity and service availability. |
| **Local extras** | View trophies from the supplied files and open folders for logs, shaders, and exported photos. |

### Compatibility status

| Area | Status |
| --- | --- |
| Boot, menus, car and track selection | Working |
| Races | Working, about 60-120 fps depending on how many cars are on screen (above 60: GT7's offline races, experimental) |
| Race summary and results | Working |
| Audio | Working |
| Controllers | Working through SDL |
| Steering Wheels | Working |
| Online features | In Development |
| VR features | In Development |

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

GT7 (US CUSA24769 or Europe CUSA24767, update 1.71 or 1.73) is set up and started by the same
launcher, with its Offline mode patch (`patches\CUSA24769.xml`) and its online pages (Account,
Online: RyGTServer and shadNet, see [server](server)).

- **AMD hardware:** Vulkan enumerated a Radeon RX 5500 XT with device API version 1.4.315. The historical AMD reference capture below provides measured frame pacing and graphics memory use.
- **Launcher and setup:** the automated regression run passed 467 launcher checks and 103 setup checks. The render-scale suite also checked startup patches, dimensions, cleanup and rejection of conflicting changes.
- **NVIDIA hardware:** no GeForce device was available for this validation. There are no RTX performance numbers or NVIDIA race results to report yet.

### Validate a graphics profile

Get the latest build from [Releases](https://github.com/Turismo7-Project/Turismo7/releases). The
release contains the runtime libraries, the renderer, the converter, the launcher and GT7's files
(its stub library `libs\libSceTextToSpeech.prx`, its Offline mode patch `patches\CUSA24769.xml`,
and the online server in `server`). It contains **no game files**: you need your own decrypted
dump of GT7 (US CUSA24769 or Europe CUSA24767) with update 1.71 or 1.73, and the system modules
and fonts from your own PS4 firmware.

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

```
your dump: GT7 (CUSA24769 or CUSA24767, 1.71 or 1.73)
           eboot.bin + sce_module
        |
        |  Turismo7.exe: unwrap the SELF, convert with Turismo7Converter.exe --windows --ps4 --app0 app0/<serial>
        v
Gran Turismo 7.exe
app0\<serial>\sce_module\*.guest.prx
        |
        v
libs\  runtime (kernel, libc, save data, audio, input, network, ...)
       + shadGT renderer (libSceVideoOut.prx: Gnm driver, PM4 processing, Vulkan;
         plus shadGT's audio, NP and other libraries)
       + GT7's stub library (libSceTextToSpeech.prx)
```

Close the game and open **Settings → About → Updates → Update from ZIP**. Select the Windows ZIP and SHA-256 file from the same release. The launcher checks the package and backs up saves and profiles before installation. **Roll back to previous version** restores the previous program files while keeping current progress and settings. If the launcher cannot open, run `update/Turismo7-Recovery.exe` from the installation folder. [Update and recovery guide](docs/GUIA.md#4-atualizar-e-preservar-o-progresso)

## How the package fits together

| Component | Role |
| --- | --- |
| **Launcher** | Prepares the installation, stores options, selects the Vulkan adapter, and starts the runtime. |
| **Converter and runtime** | Prepare the required player-provided files and load the scene, controls, and saved progress. |
| **Vulkan renderer** | Presents frames, manages shader and pipeline caches, and exposes graphics options supported by the device. |
| **Update and recovery tools** | Verify the downloaded package, back up saves and profiles, and support recovery after an interrupted update. |
| **Online tools** | Handle invite-based sessions. A GPU feature can be evaluated independently of joining a session. |

Everything the game writes is named after its serial (CUSA24769 for both US and European GT7),
so files stay separated by title and never touch each other.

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

### Building from source

Most people should use a [release](https://github.com/Turismo7-Project/Turismo7/releases). To build
from source, clone with `--recursive` (the `3rdparty` submodules supply SDL2, FFmpeg, FreeType, stb,
glslang and the others; without them CMake builds only the converter and skips the runtime libraries),
then follow the [build guide](docs/BUILDING.md). The launcher itself is built with
`loader\build.cmd [output folder]` using the C# compiler that ships with Windows, and checked with
`loader\test-launcher.cmd`. The renderer (`libSceVideoOut.prx`) comes from
[shadGT, branch `ryty-gpu`](https://github.com/rygt-team/shadGT/tree/ryty-gpu), and the DLSS plugin
(`dlss\ryGT_dlss.dll`) is a separate MIT-licensed component carrying NVIDIA's NGX loader under
NVIDIA's licence; see [third-party notices](THIRD_PARTY_NOTICES.md) and [license](LICENSE).

Turismo7 integrates upstream work from [RyGT](https://github.com/RyGT-Team/RyGT) and preserves the
upstream authors, ticket IDs, technical identifiers, configuration keys and switch names; see
[AUTHORS.md](AUTHORS.md) and [docs/UPSTREAM_INTEGRATION.md](docs/UPSTREAM_INTEGRATION.md).

Gran Turismo is a trademark of Sony Interactive Entertainment. This project is independent of Sony
and Polyphony Digital.
