# Changelog

## RecompLauncher support (v1.1.1 portable package)
- Easy Setup now accepts the user's own SwitchRecomp output naming instead of requiring the private `Aob-Audio-Update_code.dll` filename. It detects one matching `*_code.dll` and `*_data/romfs` pair and stores the game files and saves in RecompLauncher's managed data directory.
- Added a portable Windows x64 archive builder and settings exposed through the RecompLauncher game page.
- Direct `.nup`, `.nsp`, and `.xci` setup remains unsupported; the current integration requires an already prepared SwitchRecomp output folder. `.nup` is the recommended source copy and can contain the base game and update.

## Release 1.0

- Packaged the stable local SwitchRecomp build as a Windows x64 BYO-game-files installer.
- Added a standalone English settings launcher for window size, aspect handling, internal resolution, renderer, filtering, sharpening, dynamic resolution, audio, language, and optional Lossless Scaling frame generation.
- Added OpenGL texture-view error-state cleanup and clearer reporting of texture-view failures to address the renderer flicker/black-screen issue encountered during development.
- Restored the background music path alongside working sound effects and exposed music volume/audio slowdown in the launcher.
- Added output presets for 16:9, 21:9 (3440×1440), and 32:9 (5120×1440), with Fit/Crop/Stretch aspect modes.
- Confirmed Xbox Bluetooth input and first-level block movement/physics on the development PC.
- Set a conservative default profile: OpenGL, 1920×1080, Fit, 75% internal resolution, and frame generation off.
- Added an original-style app icon and English installation/setup guides.

## Known limitations

- Only the menu and first puzzle level were confirmed locally; full-game compatibility is not claimed.
- Lossless Scaling frame generation can be slower or unstable on some systems; it is disabled by default.
- DLSS and FSR are not integrated.
- The BYO installer needs an already prepared SwitchRecomp game-files folder. Raw `.NSP`/`.XCI` decryption is not provided.
