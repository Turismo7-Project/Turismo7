# Turismo7 3.0.0 · Windows x64 player guide

[Português](GUIA.md) · [English](GUIDE.md) · [Downloads](https://github.com/Turismo7-Project/Turismo7/releases/tag/v3.0.0)

[Picture and performance](PERFORMANCE.md) · [Shaders](SHADERS.md) · [Online](ONLINE.md)

## Install and launch

1. Download the main Windows x64 ZIP for local play or hosting. Guests should use the Guest ZIP separately. Download the matching SHA-256 list. In PowerShell run `Get-FileHash .\Turismo7-3.0.0*Windows-x64.zip -Algorithm SHA256` and compare each result with the line for that exact filename.
2. Extract the entire archive to a writable folder. You need a Vulkan driver, your own decrypted GT7 files (CUSA24769 or CUSA24767), update 1.71 or 1.73, and the required system modules and fonts.
3. Open `Turismo7.exe`, press **F2** and select **Installation**. Select your game folder, separate update if applicable and firmware files. Run **Set up**, check the log, then return to **Play**.
4. Under **About → Launcher language**, choose English or Brazilian Portuguese. Shader notices follow the launcher. Game language is separate.

## First drive

Start with Adaptive and Automatic shader preparation. For borderless fullscreen use your desktop resolution. Under **Controls**, test the selected keyboard, controller or wheel before remapping axes. Open [Camera Manager](user/CAMERA_MANAGER.md) with **F4**. The GT7 Debug Menu switch is under Installation. Leave it off for regular play.

The Turismo7 logo and repository card appear on the GT7 title screen. If the trophy check finds only `trophy00.trp`, play can continue without trophies. Extracted trophy files are required for trophy support.

## Update and recover

Close the game and back up saves before updating. For ZIP updates, select the package and checksum file from the same release. Check the player backup under `update/zip-…/player-data/`. Rolling back the runtime keeps current progress and settings. If the launcher cannot start, close GT7 and run `update/Turismo7-Recovery.exe` if available.

For manual updates, close both programs, extract to a new folder and verify your profile before retiring the old folder. If setup fails, open logs from **About**. Report the last successful step, game update, GPU and driver. Remove private data and invites.
