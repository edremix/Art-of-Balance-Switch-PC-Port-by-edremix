# Art of Balance — RecompLauncher setup

This portable Windows x64 package contains the tested SwitchRecomp game runtime, runtime source headers used during recompilation, the recompilation tools, and the RecompLauncher profile. Generated game translations, object files, game code, game assets, keys, and save data are not included.

## Easy Setup

On the game's page, choose **Set Up**. RecompLauncher then shows the game-folder input and its **Choose** button. The button opens the normal Windows folder picker; this is RecompLauncher's built-in setup UI, not the separate brown-and-gold Setup installer. The input label tells you what to select:

- **NUP package:** choose your unencrypted `.nup` containing the base game and update. The launcher validates and unpacks it locally, then overlays its update packages before recompiling. It does not need console keys for NUP files.
- **Extracted source:** choose ONE folder: the parent containing both `exefs\main` and `romfs\`, or either `exefs` or `romfs` child folder if they are siblings. The RomFS must already include the update. Do not select the runtime `.exe` or try to select the two folders separately.
- **Prepared output:** one `*_code.dll` produced by SwitchRecomp and its matching `*_data\romfs` folder.

For extracted source, the same RecompLauncher program compiles the code locally, then stores the generated code and game data in RecompLauncher's managed data folder. The first compilation asks before downloading portable Python and GCC; SwitchRecomp verifies the downloaded package checksums. These tools stay in this game's managed data folder and are not installed system-wide. Existing prepared output is copied into that folder. Game saves stay there too. Each launch synchronizes the bundled SwitchRecomp sources into the managed tool folder, so updating the RecompLauncher package also repairs incomplete tool files from earlier releases.

## The game dump players need

Use a personal Nintendo Switch dump of *Art of Balance* that includes the base game and its update. The extracted-folder route expects a parent folder with `exefs\main` and an already updated `romfs\` directory. Apply the update before compiling. The `.nup` route expects an unencrypted NUP package with one base package and its update packages.

This release compiles an extracted `exefs/` + updated `romfs/` folder, unpacks an unencrypted `.nup`, and imports existing SwitchRecomp output. Encrypted `.nsp` and `.xci` files are not decrypted or accepted. The generated code DLL is made locally from the selected copy and is not included in our release.

When you press **Play**, the launcher starts the same `AobRecompLauncher.exe` included in the portable ZIP. It stages the tested game runtime and the current INI beside the managed SwitchRecomp output in RecompLauncher's data folder. This keeps the runtime, code DLL, and data folder together and fixes the black screen seen with the prior startup arrangement.

## Launch outside RecompLauncher

Start `AobRecompLauncher.exe` outside RecompLauncher to open the branded setup window. It offers separate buttons for an extracted folder and a `.nup` file, then prepares the game when you press **Prepare and Play**. The first compilation asks before downloading the local compiler tools. The game runtime is `Art-of-Balance.exe`; its matching code and data files use the same `Art-of-Balance` base name. Existing installs migrate their `Aob-Audio-Update.ini` settings on first launch and their prepared game files and missing saves on the next setup or play.

## Compatibility

The bundled runtime is a Windows x64 build. Linux/Proton and other operating systems have not been tested. Full-game completion and every level are not verified.

## Separate Setup installer

The brown-and-gold Setup installer is a separate [download on the GitHub Releases page](https://github.com/edremix/Art-of-Balance-Switch-PC-Port-by-edremix/releases/latest); it does not appear inside RecompLauncher's game library. In RecompLauncher, install the portable ZIP package instead.
