# Installation Guide

## Requirements

- Windows 10 or 11, 64-bit.
- The `Art-of-Balance-PC-Port-v1.2.8-Windows-x64-Setup.exe` release asset.
- Your own legally obtained unencrypted Art of Balance NUP containing the base game and its update, or extracted ExeFS and updated RomFS folders. For extracted input, merge the update into RomFS before setup.

The release installer contains no game ROM, extracted game content, or keys. Version 1.2.8 accepts unencrypted `.nup` or extracted ExeFS and updated RomFS folders. Encrypted `.nsp` and `.xci` are not directly supported. Verify the SHA-256 sidecar from [v1.2.8](https://github.com/edremix/Art-of-Balance-Switch-PC-Port-by-edremix/releases/tag/v1.2.8). The installer is unsigned; a checksum does not certify safety.

## Install

1. Start the Setup installer.
2. Select the unencrypted NUP file (base and update are validated and merged locally), or the ExeFS folder containing `main` and the RomFS folder with the update already merged.
3. Choose the install folder and select **Start**. Setup compiles the game locally. Before the first build it asks permission to download portable Python/GCC and verifies their checksums. The tools and selected source folders are removed from the install folder after a successful build.
4. Start **Art of Balance Switch PC-Port by edremix** from the Start Menu shortcut or installation folder.

## Remove

Close the game and launcher, delete the installation folder, then remove the Start Menu shortcut if it remains.

