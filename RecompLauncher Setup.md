Attempting to perform the InitializeDefaultDrives operation on the 'FileSystem' provider failed.
# Art of Balance — RecompLauncher setup

This portable Windows x64 package contains the SwitchRecomp runtime and the RecompLauncher profile. It does not contain game code, game assets, keys, or save data.

## Easy Setup

Choose your already prepared SwitchRecomp output folder. It must contain:

- `Aob-Audio-Update_code.dll`
- `Aob-Audio-Update_data\romfs`

RecompLauncher copies those files into its managed game-data folder and launches the runtime from there. Game saves are kept under that managed folder too. The launcher exposes display, graphics, audio, and optional Lossless Scaling settings.

This release does not accept `.nup`, `.nsp`, or `.xci` directly and does not decrypt or compile them. Use a matching prepared SwitchRecomp output folder. Direct packaged Switch-game setup is a future compatibility improvement.

## Launch outside RecompLauncher

Start `AobRecompLauncher.exe`; it asks for the prepared output folder once and stores its working copy in your local application data. To configure settings, edit `Aob-Audio-Update.ini` next to `Aob-Audio-Update.exe`.

## Compatibility

The bundled runtime is a Windows x64 build. Linux/Proton and other operating systems have not been tested. Full-game completion and every level are not verified.

