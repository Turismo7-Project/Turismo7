# Turismo7 3.1.0 · Setup and saves

[Português](GUIA.md) · [English](GUIDE.md) · [Español](GUIA.es-ES.md) · [Docs](README.md) · [Windows x64](https://github.com/Turismo7-Project/Turismo7/releases/tag/v3.1.0)

[Setup and saves](GUIDE.md) · [Picture and performance](PERFORMANCE.md) · [Shaders](SHADERS.md) · [Experimental online](ONLINE.md)

[Turismo7-3.1.0-Windows-x64.zip](https://github.com/Turismo7-Project/Turismo7/releases/download/v3.1.0/Turismo7-3.1.0-Windows-x64.zip) · [SHA-256](https://github.com/Turismo7-Project/Turismo7/releases/download/v3.1.0/Turismo7-SHA256.txt)

```powershell
Get-FileHash .\Turismo7-3.1.0-Windows-x64.zip -Algorithm SHA256
```

`659eef812c0ab45178f0abee80c35f236b3f9bb11f94609000de841095ef6c51`

## Setup and recovery

1. Extract the entire archive to a new writable folder. Keep existing installations separate. Compare Get-FileHash on the ZIP with the external SHA-256 file.
2. Use Windows x64 and a current driver with Vulkan 1.3 and presentation support. The local relay requires the .NET 10 x64 runtime. DLSS requires compatible NVIDIA hardware and available components. No minimum VRAM capacity or frame rate is guaranteed.
3. Open Turismo7.exe, select US English and point Setup to your legitimate GT7 game folder. Wait for preparation and check the detected version. The local reference is CUSA24769 1.73. No game, credentials, saves or personal caches are included.
4. To use your progress, close the game and launchers. Back up user/savedata externally. Copy only the matching title directory into user/savedata in the empty installation. Never overwrite newer progress. Check identity, garage and credits. Restore only with the game closed and after verifying the backup.


Save graphics, controller, keyboard and wheel profiles separately or export **All settings** as one JSON file. Export current settings before importing. Restart and check axes, pedals, shifter and resolution. Back up game progress separately.

## Install and launch

1. Extract the entire archive to a writable folder. You need a Vulkan driver, your own decrypted GT7 files (CUSA24769 or CUSA24767), update 1.71 or 1.73, and the required system modules and fonts.
2. Open `Turismo7.exe`, press **F2** and select **Installation**. Select your game folder, separate update if applicable and firmware files. Run **Set up**, check the log, then return to **Play**.
3. Under **About → Launcher language**, choose English, Brazilian Portuguese or Spanish. Shader notices follow the launcher. Game language is separate.

## First drive

Start with Automatic graphics and Automatic shader preparation. For borderless fullscreen use your desktop resolution. Under **Controls**, test the selected keyboard, controller or wheel before remapping axes. Open [Camera Manager](user/CAMERA_MANAGER.md) with **F4**. The GT7 Debug Menu switch is under Installation. Leave it off for regular play.

The Turismo7 logo and repository card appear on the GT7 title screen. If the trophy check finds only `trophy00.trp`, play can continue without trophies. Extracted trophy files are required for trophy support.

## Update and recover

Close the game and back up saves before updating. For ZIP updates, select the package and checksum file from the same release. Check the player backup under `update/zip-…/player-data/`. Rolling back the runtime keeps current progress and settings. If the launcher cannot start, close GT7 and run `update/Turismo7-Recovery.exe` if available.

For manual updates, close both programs, extract to a new folder and verify your profile before retiring the old folder. If setup fails, open logs from **About**. Report the last successful step, game update, GPU and driver. Remove private data and invites.


## Online, content and support

In Online, host a game and create a private invitation. The guest should use the same Turismo7 release and game version and join by invitation. Keep the code private. Check connectivity and latency, open the in-game lobby, create a room and check its visibility on the other PC. Remove incompatible filters. Test joining, starting, traffic, reconnecting and closing. Launcher connectivity does not confirm room visibility. Testing across networks is pending.

The unavailable store returns cancellation. No purchase, authorization or paid credits are generated. Use Power Pack only with authorized content. Sophy requires your own compatible files. Sophy 3.0 and Power Pack progression await validation. For black screens, shader failures or device loss, retain stdout.log, stderr.log, setup.log and the CSV before restarting. Note track, vehicle, time and last action.
