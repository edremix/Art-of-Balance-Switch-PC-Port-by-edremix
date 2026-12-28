# Installation Guide

## Requirements

- Windows 10 or 11, 64-bit.
- The `Art-of-Balance-PC-Port-v1.2.8-Windows-x64-Setup.exe` release asset.
- Either a personal dump extracted to ExeFS and updated RomFS folders, or an unencrypted `.nup` containing the base game and its update.

The release installer contains no game ROM, extracted game content, or keys. NUP files are checked and unpacked locally during setup. Encrypted `.NSP` and `.XCI` files are not decrypted or accepted.

## Install

1. Start the Setup installer.
2. Select either the ExeFS folder containing `main` and the updated RomFS folder, or choose your unencrypted `.nup` package. A NUP must contain the base game and update.
3. Choose the install folder and select **Start**. Setup compiles the game locally. Before the first build it asks permission to download portable Python/GCC and verifies their checksums. The tools and selected source folders are removed from the install folder after a successful build.
4. Start **Art of Balance Switch PC-Port by edremix** from the Start Menu shortcut or installation folder.

## Remove

Close the game and launcher, delete the installation folder, then remove the Start Menu shortcut if it remains.
