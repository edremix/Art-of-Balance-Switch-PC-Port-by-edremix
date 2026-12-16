# Art of Balance — RecompLauncher setup

This portable Windows x64 package contains the SwitchRecomp runtime and the RecompLauncher profile. It does not contain game code, game assets, keys, or save data.

## Easy Setup

Choose your already prepared SwitchRecomp output folder. It must contain:

- one `*_code.dll` file produced by SwitchRecomp from your own game dump
- the matching `*_data\romfs` folder beside it

The output can be the game folder itself or its parent `games` folder if that contains exactly one matching game output. RecompLauncher copies the code module and matching data to its managed game-data folder, then launches the runtime from there. Game saves are kept under that managed folder too. The launcher exposes display, graphics, audio, and optional Lossless Scaling settings.

## The game dump players need

Use a personal Nintendo Switch dump of *Art of Balance* that includes the base game and its update. The recommended source is one `.nup` containing both; NUP is unencrypted and needs no keys. A personal `.nsp` or `.xci` can also be used after the owner decrypts and extracts it with their own Switch keys. The update must be applied so the prepared RomFS includes the game's updated data.

This RecompLauncher build does not accept `.nup`, `.nsp`, or `.xci` directly and does not decrypt or compile them. First prepare the dump as the `exefs/` and updated `romfs/` input accepted by SwitchRecomp, then compile it locally. Select the resulting output folder in RecompLauncher. Its matching code DLL is generated from that player's own copy; it is not included in our release.

## Launch outside RecompLauncher

Start `AobRecompLauncher.exe`; it asks for the prepared output folder once and stores its working copy in your local application data. To configure settings, edit `Aob-Audio-Update.ini` next to `Aob-Audio-Update.exe`.

## Compatibility

The bundled runtime is a Windows x64 build. Linux/Proton and other operating systems have not been tested. Full-game completion and every level are not verified.
