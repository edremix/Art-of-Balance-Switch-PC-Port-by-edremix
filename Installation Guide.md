Attempting to perform the InitializeDefaultDrives operation on the 'FileSystem' provider failed.
# Installation Guide

## Requirements

- Windows 10 or 11, 64-bit.
- The `Art-of-Balance-PC-Port-v1.2.2-Windows-x64-Setup.exe` release asset.
- A personal dump of *Art of Balance* extracted to an ExeFS folder and an updated RomFS folder. Merge the game update into RomFS before setup.

The release installer contains no game ROM, extracted game content, or keys. It accepts extracted ExeFS and RomFS folders; direct `.NUP`, `.NSP`, and `.XCI` ingestion is not supported in this installer.

## Install

1. Start the Setup installer.
2. Select the ExeFS folder containing `main` and the RomFS folder with the update already merged.
3. Choose the install folder and select **Start**. Setup compiles the game locally. Before the first build it asks permission to download portable Python/GCC and verifies their checksums. The tools and selected source folders are removed from the install folder after a successful build.
4. Start **Art of Balance Switch PC-Port by edremix** from the Start Menu shortcut or installation folder.

## Remove

Close the game and launcher, delete the installation folder, then remove the Start Menu shortcut if it remains.

