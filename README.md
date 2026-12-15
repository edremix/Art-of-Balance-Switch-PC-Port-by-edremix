# Art of Balance Switch PC-Port by edremix

<a href="https://recomplauncher.com"><picture><source media="(prefers-color-scheme: dark)" srcset="https://recomplauncher.com/assets/press/launcher/badge-light.svg"><img alt="Get it on RecompLauncher" src="https://recomplauncher.com/assets/press/launcher/badge-dark.svg" height="48"></picture></a>

<a href="https://www.buymeacoffee.com/edremix" target="_blank"><img src="https://cdn.buymeacoffee.com/buttons/v2/default-yellow.png" alt="Buy Me a Coffee" style="height: 60px !important;width: 217px !important;" ></a>

https://ko-fi.com/edremix

**Release 1.0 · Windows x64 · HD/PC version · no game ROM included**

A community-made Windows PC port based on a native SwitchRecomp build of *Art of Balance*. This release adds a configurable PC presentation while keeping the original puzzle rules and game timing.

> This repository and its release assets do not include Nintendo game content. The installer asks for a matching, already prepared SwitchRecomp game-files folder. It does not decrypt raw `.NSP` or `.XCI` images. Use only game files you are authorized to use.

## HD and PC improvements

- **Higher and adjustable internal rendering resolution:** choose 75%, 100%, 125%, 150%, or 200% in the launcher. The default 75% profile reduces GPU load; higher values need more GPU time.
- **Wide and ultrawide output modes:** presets include 2560×1440, 3440×1440 (21:9), and 5120×1440 (32:9), alongside common 16:9 sizes.
- **Aspect-ratio controls:** Fit preserves the 16:9 image, Crop fills the display while trimming the edges, and Stretch fills it by distorting the image.
- **Graphics controls:** OpenGL/Vulkan renderer selection, anisotropic filtering up to 16×, optional sharpening, and dynamic resolution controls are exposed in the launcher.
- **Renderer compatibility work:** the OpenGL texture-view path clears stale error state before creating texture views and logs actual failures. This addressed the flicker/black rendering seen during development; the final local build was reported flicker-free.
- **Sound:** sound effects and the game's background music play through the compatibility audio path. The launcher includes a music-volume control and an audio-slowdown option to reduce audio discontinuities when rendering falls behind.
- **Controller support:** Xbox controller input over Bluetooth was confirmed working on the development PC.
- **English settings launcher:** graphics, display, audio, language, and frame-generation settings can be changed without editing the INI by hand.
- **Optional Lossless Scaling frame generation:** launcher controls expose LSFG target rate, multiplier, flow scale, output height, and DLL/application paths. This is optional and disabled by default.
- **Original-style app icon** and English install/setup guides are included.

## Screenshots

The 16:9 images are direct captures from the running PC port. The ultrawide images are Fit-mode layout previews built from the same unaltered 16:9 game capture on exact 21:9 and 32:9 canvases. They show the expected pillarboxing; the game capture hotkey currently saves at 1920×1080.

### 16:9 — Level select (1280×720)

![Level select at 16:9](docs/screenshots/16-9-level-select.png)

### 21:9 — First puzzle level, Fit-mode preview (3440×1440)

![21:9 Fit-mode preview](docs/screenshots/21-9-fit-preview.png)

### 32:9 — First puzzle level, Fit-mode preview (5120×1440)

![32:9 Fit-mode preview](docs/screenshots/32-9-fit-preview.png)

### 16:9 — First puzzle level (1280×720)

![First puzzle level at 16:9](docs/screenshots/16-9-first-level.png)

## Download and install

Download `Art-of-Balance-PC-Port-v1.0-Bring-Your-Own-Game-Files.exe` from the [GitHub Releases](../../releases) page. During installation, select `Aob-Audio-Update_code.dll` from a prepared SwitchRecomp output folder; the matching `Aob-Audio-Update_data` folder with its `romfs` subfolder must be beside it.

See [Installation Guide](Installation%20Guide.md) and [Setup Guide](Setup%20Guide.md).

## RecompLauncher

The portable Windows x64 release archive includes `recomplauncher.json`. In RecompLauncher, choose your already prepared SwitchRecomp output folder; setup copies the matching code module and game data into the launcher's managed game folder, and saves stay there. This project currently accepts prepared SwitchRecomp output only. It does not prepare a game from `.nup`, `.nsp`, or `.xci` files or decrypt console packages. The installer asset from Release 1.0 is not compatible with RecompLauncher; use the portable ZIP asset from a RecompLauncher-enabled release.

To build that archive from the ROM-free BYOG installer payload and manifest, run `Build-PortableZip.ps1` in PowerShell. It creates `artifacts/Art-of-Balance-PC-Port-v1.1-Windows-x64.zip`; no user game files are included or needed to build the archive.

## Recommended settings

- OpenGL renderer
- 1920×1080 with **Fit** aspect ratio
- 75% internal resolution
- Frame generation off

Increase internal resolution only if performance remains smooth. Frame generation may add latency or cause stutter on some systems. NVIDIA DLSS and AMD FSR are not integrated in this build.

## Current compatibility status

The main menu and the first puzzle level were reached locally. The player confirmed that Xbox Bluetooth controls, block movement, and puzzle physics work as expected. This is an early community port: full-game completion, every level, and all PC hardware/driver combinations have not been verified. Frame generation and the highest internal-resolution settings are not part of the stable default profile.

## Build and rights

The port is based on SwitchRecomp. See [LICENSE.txt](LICENSE.txt), [NOTICE.txt](NOTICE.txt), and [libopus-LICENSE.txt](libopus-LICENSE.txt) for third-party notices. *Art of Balance* and its original assets remain the property of their respective rights holders. This project is not affiliated with or endorsed by them. Do not upload game ROMs, extracted game content, recompiled game-code DLLs, or save data to this repository.


