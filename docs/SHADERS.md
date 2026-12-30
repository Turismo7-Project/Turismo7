# Turismo7 3.1.0 · Shaders

[Português](SHADERS.pt-BR.md) · [English](SHADERS.md) · [Español](SHADERS.es-ES.md) · [Docs](README.md) · [Windows x64](https://github.com/Turismo7-Project/Turismo7/releases/tag/v3.1.0)

[Setup and saves](GUIDE.md) · [Picture and performance](PERFORMANCE.md) · [Shaders](SHADERS.md) · [Experimental online](ONLINE.md)

Automatic limits preload concurrency based on CPU and local GPU memory. Avoid transferring caches between drivers.

A shader is a program executed by the GPU. A pipeline combines shaders with rendering state. Shader translation can reach 100% while pipeline preparation still has work left.

## Choose a mode before launching GT7

| Startup preparation | When to use it |
| --- | --- |
| Automatic (recommended) | Everyday play. Reuses compatible results and prepares new entries. |
| All known pipelines | Checks every recorded pipeline at each startup. Launch may take longer. |
| On demand only | Skips startup preparation. New effects may briefly interrupt play. |
| Full in menu (manual) | To schedule work yourself, open GT7, wait for the menu, return to the launcher and click **Start**. Pause before loading a race. |
| Car and track catalog (test) | Open the World Map and wait. Scanning starts without manual selection. Minimizing pauses new loads. |

**Stay in the menus during catalog preparation.** Loading a race in this mode may hang the game. Wait for completion, close GT7, select Automatic and restart before racing. No mode guarantees coverage of every track, time of day and car combination.

## If progress appears stuck

1. Check the stage and counters. For example, 661/661 during translation means that stage is complete. Early time estimates can vary widely.
2. Check the last pipeline progress in the launcher. Compare the first and second launch on the same track. A clean installation builds its own cache.
3. If the same stage repeatedly stalls, save the logs before restarting. Record the GPU, driver, stage and last counter.
4. If you suspect an incompatible cache, close the game and use **Rebuild cache**. The launcher backs up the driver cache and preserves known shaders and saves. Expect the next launch to take longer.

Compilation notices follow the launcher language. See [performance testing](PERFORMANCE.md).
