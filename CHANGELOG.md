# Changelog

## Release 1.2.8 — NUP setup restored

- Restores an unencrypted NUP file selector in themed setup, standalone launcher and RecompLauncher, or use extracted ExeFS and updated RomFS folders.
- Base game and update are validated and merged locally before recompilation. Encrypted NSP/XCI inputs are not supported.
- Published separate Windows installer, portable ZIP, source ZIP and SHA-256 checksums. No game content/keys are included; unsigned executable warnings do not establish a safety verdict.

## Release 1.2.7 — extracted-folder setup

- The setup accepted extracted game folders only; NUP selection was restored in 1.2.8.

## Release 1.2.6 — NUP setup and title correction
- Accept the unencrypted `.nup` format in RecompLauncher's Easy Setup and extract it locally after structural and deep file-hash verification.
- Merge the base game with the highest-version matching update before recompilation; reject malformed packages and unsafe archive paths.
- Accept a single combined `exefs/main` + `romfs` folder as the extracted-input route and clarify that separate folder selections and encrypted NSP/XCI inputs are not supported.
- Keep `Aob-Audio-Update` as the output filename while writing the user-facing module and game-window title as `Art of Balance`.
- Include the pinned MIT-licensed NUP reader/verifier source and its license in the release packages.
- VirusTotal currently reports 11/73 detections for the v1.2.5 portable ZIP. This release does not attempt to conceal or evade antivirus detection; users should review the listed engines and report suspected false positives to those vendors.

## Release 1.2.5 — path-aware runtime hotfix
- Replace the legacy runtime inherited from the v1.0 installer with the vendored SwitchRecomp v190 Windows runtime used for local compilation. The previous binary ignored the game-code and data paths supplied by the RecompLauncher bridge and looked for `Aob-Audio-Update_code.dll` beside itself.
- Apply the same corrected runtime to the RecompLauncher ZIP and the separate Setup installer; verify its SHA-256 during packaging.
- The v1.2.4 preparation had completed successfully; this release fixes the subsequent game start.

## Release 1.2.4 — clean RecompLauncher package
- Remove 58 stale `t*.o` object files from the RecompLauncher and source archives. Symbol inspection showed that these objects contain translated game functions (`F_800...`), so they were game-specific recompiled code and should never have shipped in a ROM-free package.
- Keep only SwitchRecomp runtime/tool sources and the generic runtime binary; the user's own selected dump is compiled locally.
- Add a filtered source archive builder and refresh both package builders to version 1.2.4.
- This packaging correction is expected to address VirusTotal and RecompLauncher catalog flags, but scanner results require a fresh scan and are not guaranteed in advance.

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

