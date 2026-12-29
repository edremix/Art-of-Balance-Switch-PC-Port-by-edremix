# Art of Balance Switch PC-Port by edremix

<a href="https://recomplauncher.com"><picture><source media="(prefers-color-scheme: dark)" srcset="https://recomplauncher.com/assets/press/launcher/badge-light.svg"><img alt="Get it on RecompLauncher" src="https://recomplauncher.com/assets/press/launcher/badge-dark.svg" height="48"></picture></a>

**Latest release v1.2.8 · Windows x64 · HD/PC version · no game ROM included**

A community-made Windows PC port by edremix based on SwitchRecomp. **SwitchRecomp by MZ Labs.** This project adds a configurable PC presentation while keeping the original puzzle rules and game timing.

> This repository and its release assets do not include Nintendo game content or keys. The setup accepts an unencrypted `.nup` package or your extracted ExeFS and updated RomFS folders. It does not decrypt encrypted `.NSP` or `.XCI` files. Use only game files you are authorized to use.

## HD and PC improvements

- **Higher and adjustable internal rendering resolution:** choose 75%, 100%, 125%, 150%, or 200% in the launcher. The default 75% profile reduces GPU load; higher values need more GPU time.
- **Wide and ultrawide output modes:** presets include 2560×1440, 3440×1440 (21:9), and 5120×1440 (32:9), alongside common 16:9 sizes.
- **Aspect-ratio controls:** Fit preserves the 16:9 image, Crop fills the display while trimming the edges, and Stretch fills it by distorting the image.
- **Graphics controls:** OpenGL/Vulkan renderer selection, anisotropic filtering up to 16×, OpenGL CAS sharpening, and dynamic resolution controls are exposed in the launcher. Sharpening is now read from the INI and applied by the OpenGL output pass.
- **Renderer compatibility work:** the OpenGL texture-view path clears stale error state before creating texture views and logs actual failures. This addressed the flicker/black rendering seen during development; the final local build was reported flicker-free.
- **Sound:** the local source candidate now builds Opus 1.5.2 from its checksum-pinned public source archive and links the decoder into the runtime. Its log confirms that a 48 kHz stereo Opus decoder is created; audible background music still needs the user's confirmation before it is called fixed.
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

The ROM-free installer is a [separate download on GitHub Releases](https://github.com/edremix/Art-of-Balance-Switch-PC-Port-by-edremix/releases/latest), named `Art-of-Balance-PC-Port-v1.2.8-Windows-x64-Setup.exe`. Its themed setup window accepts either your unencrypted `.nup` containing the base game and updates, or separate extracted ExeFS and updated RomFS folders. It validates and unpacks NUP locally, then compiles the game after asking before downloading portable compiler tools. RecompLauncher does not run setup installers; install the portable ZIP there. RecompLauncher offers a folder or `.nup` file input. Starting `AobRecompLauncher.exe` outside RecompLauncher opens a branded setup window with separate **Choose Folder** and **Choose NUP File** buttons.

See [Installation Guide](Installation%20Guide.md) and [Setup Guide](Setup%20Guide.md).

## RecompLauncher

The portable Windows x64 release archive includes `recomplauncher.json`. In RecompLauncher, choose your unencrypted `.nup` with the base game and update, an extracted folder containing `exefs/main` and an already updated `romfs`, or a prepared SwitchRecomp output folder. NUP packages are validated and unpacked locally; updates are merged before recompilation into RecompLauncher's managed game-data folder. Before the first compile, the launcher asks permission to download portable Python and GCC; SwitchRecomp verifies their checksums, and they stay in the managed data folder. Encrypted `.nsp` and `.xci` files are not decrypted or accepted. The Release 1.0 installer is not compatible with RecompLauncher; use the portable ZIP from this release.

The source build pins SwitchRECOMP v190 to commit `713c8618689afb26b904673a0f2f9901eb6baf7b` and records the port and runtime patches in `patches/`. `Build-Release.ps1` rebuilds Opus and the runtime from pinned source inputs, compiles the installer and standalone launcher, and creates the portable and source archives. Pass absolute paths to Python 3.14 and `x86_64-w64-mingw32-gcc.exe`; the build records tool versions and hashes in `Build-Provenance.json`. The source archive contains source and build scripts only, without any compiled executables, game dump, keys, or recompiled game-code DLL. See [SwitchRECOMP pin and build details](UPSTREAM-SWITCHRECOMP.md).

The v1.2.8 release assets remain unchanged and use the historical `Aob-Audio-Update.exe` name. A combined source candidate on the open runtime-fix PR carries the title fix from the separate title PR, with both runtime patches retained. Its newest local rebuild has Opus enabled and ran for 12 seconds with no shader failures; its Opus decoder initialized. The user has not yet confirmed audible music, improved sharpness, or removal of the duplicate hand cursor on this exact binary. Earlier controller, physics, and level-transition checks were on an older candidate and must be repeated before release. See [runtime validation notes](docs/runtime-v1.2.9-validation.md).

The v1.2.8 package runtime and the locally available v190 runtime binary are different files (different sizes and SHA-256 hashes). The old runtime's exact build provenance is unverified. The combined source candidate now reaches rendered gameplay with the tested local prepared game output, but that does not prove that the historical v1.2.8 executable can be reproduced from the pinned source. The current source subset also lacks optional runtime archives for native Vulkan, LSFG, and several audio/video decoders, so its build is not feature-equivalent to the historical runtime. RecompLauncher security review remains open until its team clears the package.

## Recommended settings

- OpenGL renderer
- 1920×1080 with **Fit** aspect ratio
- 75% internal resolution
- Frame generation off

Increase internal resolution only if performance remains smooth. Frame generation may add latency or cause stutter on some systems. NVIDIA DLSS and AMD FSR are not integrated in this build.

## Current compatibility status

The earlier combined PR #3 + PR #4 source candidate displayed the title **Art of Balance**, and the user confirmed its menu, controller, physics, and adjacent-level transition. Those gameplay checks predate the current Opus, OpenGL-sharpening, and cursor changes. The current local rebuild (SHA-256 `eb030d9ad64e263df1caa24e8b2b60404592ea54cbe3e3144b2ca4af33b129cf`) ran for 11.81 seconds at 60 FPS and initialized the Opus decoder, but audible music, sharpness, cursor count, and gameplay on this exact binary remain unverified. No new release has been created. Full-game completion, long-session stability, other GPUs/drivers, old-save migration, and RecompLauncher security review also remain open.

## Build and rights

The port is based on SwitchRecomp. See [LICENSE.txt](LICENSE.txt), [NOTICE.txt](NOTICE.txt), and [libopus-LICENSE.txt](libopus-LICENSE.txt) for third-party notices. *Art of Balance* and its original assets remain the property of their respective rights holders. This project is not affiliated with or endorsed by them. Do not upload game ROMs, extracted game content, recompiled game-code DLLs, or save data to this repository.


