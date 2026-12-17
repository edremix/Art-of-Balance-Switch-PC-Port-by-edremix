# Art of Balance — RecompLauncher setup

This portable Windows x64 package contains the SwitchRecomp runtime binary, the complete runtime source headers used during recompilation, the recompilation tools, and the RecompLauncher profile. Cached compiler object files are excluded because they can contain game-specific recompiled code. The package does not contain game code, game assets, keys, or save data.

## Easy Setup

Choose one folder in RecompLauncher:

- **Extracted source:** the parent folder containing both `exefs\main` and `romfs\`. The RomFS must already include the update. If RecompLauncher starts in one of those child folders, select that child directly; the importer also checks its parent for the sibling folder. RecompLauncher accepts one folder per input, so do not try to add `exefs` and `romfs` as two separate selections.
- **Prepared output:** one `*_code.dll` produced by SwitchRecomp and its matching `*_data\romfs` folder.

For extracted source, the same RecompLauncher program compiles the code locally, then stores the generated code and game data in RecompLauncher's managed data folder. The first compilation asks before downloading portable Python and GCC; SwitchRecomp verifies the downloaded package checksums. These tools stay in this game's managed data folder and are not installed system-wide. Existing prepared output is copied into that folder. Game saves stay there too. Each launch synchronizes the bundled SwitchRecomp sources into the managed tool folder, so updating the RecompLauncher package also repairs incomplete tool files from earlier releases.

## The game dump players need

Use a personal Nintendo Switch dump of *Art of Balance* that includes the base game and its update. The extracted-folder route expects a parent folder with `exefs\main` and an already updated `romfs\` directory. Apply the update before compiling.

This release compiles an extracted `exefs/` + updated `romfs/` folder and imports existing SwitchRecomp output. Direct `.nup`, `.nsp`, or `.xci` ingestion is not implemented yet; NSP/XCI decryption and update extraction must be done first with the user's own keys. The generated code DLL is made locally from the selected copy and is not included in our release.

## Launch outside RecompLauncher

Start `AobRecompLauncher.exe`; it asks for the prepared output folder once and stores its working copy in your local application data. To configure settings, edit `Aob-Audio-Update.ini` next to `Aob-Audio-Update.exe`.

## Compatibility

The bundled runtime is a Windows x64 build. Linux/Proton and other operating systems have not been tested. Full-game completion and every level are not verified.

## Separate Setup installer

The brown-and-gold Setup installer is a separate [download on the GitHub Releases page](https://github.com/edremix/Art-of-Balance-Switch-PC-Port-by-edremix/releases/latest); it does not appear inside RecompLauncher's game library. In RecompLauncher, install the portable ZIP package instead.

