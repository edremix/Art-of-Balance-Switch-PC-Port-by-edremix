# Setup Guide

Open the Start Menu shortcut to configure the game before launch. The launcher saves settings to `Art-of-Balance.ini`. Existing installs migrate settings from `Aob-Audio-Update.ini` on first launch.

For a fresh install, choose either your unencrypted `.nup` containing the base game and its update, or the extracted ExeFS and updated RomFS folders. Setup checks and unpacks NUP locally before compiling. Encrypted `.nsp` and `.xci` files are not decrypted or supported.

## Recommended profile

- Renderer: **OpenGL**
- Window: **1920×1080**
- Aspect: **Fit** to preserve the original image proportions
- Internal resolution: **75%**
- Frame generation: **Off**

Higher internal resolution values improve rendering detail at a higher GPU cost. The 150% and 200% options can be demanding. Use Fit for undistorted output; Stretch fills an ultrawide screen but distorts the image, while Crop trims the top/bottom or sides as needed.

## Ultrawide

Select **3440×1440** for 21:9 or **5120×1440** for 32:9. Choose Fit, Crop, or Stretch to set how the original 16:9 image is presented.

## Controller

Connect the controller before starting the game. Xbox controller input over Bluetooth was confirmed on the development PC.

## Frame generation

Lossless Scaling frame generation requires the separately installed Lossless Scaling app and its `Lossless.dll`. Set the DLL path in the launcher if automatic detection does not find it. Leave this option disabled if it adds stutter, latency, or instability. DLSS and FSR are not part of this release.

## Troubleshooting

- If you import an existing SwitchRecomp output, select the `*_code.dll` file with its matching `*_data` folder. RecompLauncher copies both into its managed folder as `Art-of-Balance_code.dll` and `Art-of-Balance_data`.
- If rendering flickers or the game slows down, restore OpenGL, 75% internal resolution, and frame generation off.
- Review `Art-of-Balance.log` in the installation folder if startup fails.
