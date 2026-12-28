# Changelog

## NUP setup restored (v1.2.8)

- Restore a clear `.nup` file selection in the standalone launcher, setup installer, and RecompLauncher input profile.
- Validate NUP v1 table bounds, table hash, file extents, compression, and per-file SHA-256 before extraction; extract only safe ExeFS/RomFS paths into a temporary local folder.
- Merge packaged update trees over the base game before compiling. The selected NUP remains on the player's disk and is never bundled.
- Continue to reject encrypted `.nsp` and `.xci` files; the port does not decrypt them or use console keys.
- Package the NUP helper and update all v1.2.8 installer, portable, source, and checksum assets.

## RecompLauncher black-screen fix (v1.2.7)
- Use the known-good v190 game runtime confirmed to render with the current game-code and data output. The bridge now stages that runtime beside the prepared game files, where SwitchRecomp resolves its matching code and data paths.
- Copy the user's current INI beside the staged runtime so display, graphics, audio, and controller settings are retained.
- Package only the reusable SwitchRecomp sources and tools. Exclude generated per-game translation `.c`/`.o` files and the unverified runtime build; refuse ROM containers, extracted game folders, and recompiled game-code DLLs.
- Clarify that the RecompLauncher profile accepts folders only. Direct `.nup`, `.nsp`, and `.xci` parsing/decryption is not included.
- Add matching v1.2.7 setup, portable, and source package names with SHA-256 files.

## RecompLauncher startup fix (v1.2.3)
- Fixed runtime startup for RecompLauncher-managed builds: the runtime now honors the code DLL and game-data paths passed by the bridge instead of looking beside its own executable.
- Made the RecompLauncher game-folder prompt explicit about the one folder to choose, the expected `exefs\\main` and updated `romfs`, and unsupported raw package files.
- Added a branded standalone setup/launch window with explicit folder instructions and a Prepare and Play button.
- Updated both Windows packages to include the rebuilt runtime, the launcher window and the refreshed setup prompt.

## Recompilation fix (v1.2.2)
- Bundle the complete SwitchRecomp v190 `runtime/` source tree, including `cpu.h` and `cpu_helpers.c`, which the local GCC build requires. The prior RecompLauncher archive omitted this directory and failed after code translation.
- Synchronize bundled SwitchRecomp sources into the managed RecompLauncher tool folder on each prepare run, so existing installs are repaired when they update the package.
- Bump the preparation cache version so a prior prepared/cached result is rebuilt with the corrected tools.
- Clarify that the themed Setup installer is a separate GitHub release download and does not appear in the RecompLauncher library.

## Themed Windows setup (v1.2.1)
- Replaced the generic folder-picking dialogs with a branded, fixed-size setup window inspired by the Galaxy Setup reference: warm dark background, gold headings and Start button, red divider, game-data notice, separate ExeFS/RomFS Browse fields, install folder, status line and Cancel/Start actions.
- The ROM-free installer now compiles from the user's extracted ExeFS and updated RomFS folders. It asks before downloading portable Python/GCC, verifies the setup downloads, and removes the temporary source/toolchain after a successful build.
- Added `Build-Installer.ps1`; the source installer payload is allowlisted so game dumps or unknown files cannot silently enter the output. The installer refuses symlink/junction paths while staging user-selected game files.
- Direct `.nup`, `.nsp`, and `.xci` parsing/decryption remains unsupported; RecompLauncher/local recompilation still requires a combined parent folder for extracted input.

## RecompLauncher support (v1.2.1 portable package)
- Fix extracted-folder detection when the selected folder is directly `exefs` or `romfs`; the importer now checks sibling folders in the selected folder's parent chain.
- Improve the setup prompt and error text to explain that RecompLauncher takes one folder input: choose the parent containing both `exefs/main` and the updated `romfs`, not two separate selections.
- NUP/NSP/XCI parsing and decryption are still not included; those formats remain unsupported by this package.

## RecompLauncher support (v1.2.0 portable package)
- RecompLauncher now accepts an extracted source folder with `exefs/main` and the already updated `romfs`, then compiles it locally with the same program players launch.
- Before the first compile, the launcher asks before downloading portable Python and GCC into RecompLauncher's managed data folder. SwitchRecomp verifies the dependency checksums; the tools are not installed system-wide.
- Existing prepared SwitchRecomp output folders remain supported. Direct `.nup`, `.nsp`, and `.xci` parsing/decryption remains unsupported.
- Bundled SwitchRecomp sources and a SHA-256 sidecar are included in the ROM-free package.
- VirusTotal report for the previous v1.1.1 ZIP: 4/61 generic ML/heuristic detections; Microsoft, Kaspersky, Bitdefender, and ESET reported undetected. The report's generic tags do not establish malware or prove safety. The release is not Authenticode-signed.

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
