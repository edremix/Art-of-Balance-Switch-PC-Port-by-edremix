# v1.2.9 local runtime validation

## Source and build

- Upstream: SwitchRECOMP v190, commit `713c8618689afb26b904673a0f2f9901eb6baf7b`.
- Project patches: `patches/switchrecomp-v190-aob.patch`, then `patches/aob-v190-runtime-fixes.patch`.
- Runtime: `Art-of-Balance.exe`, Windows x64, OpenGL.
- Toolchain: Python 3.14.11 and x86_64-w64-mingw32-gcc.exe, Clang 23.1.7; compiler SHA-256 `52d71f40514a420c7f3aca15cd8ab9e3f61a31e7b942e82fcf0378fa1d3dea58`.
- Runtime SHA-256: `e4ea1665a86ded7c23a15cc9a9a02ac9a3e865c623c95439b252d925b4afd9fa`.
- The runtime binary, game-code DLL, game dump, and save data are not included in the source archive.

## What changed

The original v190 source returned a zero-sized account profile image, which stopped this game before its first rendered frame. The runtime now returns a small generated neutral JPEG for the profile image request. The source also carries two Art of Balance fragment-shader translations for its deferred framebuffer passes and removes an unused shader uniform declaration that crashed the AMD OpenGL compiler. The image is generated for this PC port and contains no game assets.

## Test performed

The runtime was built from a clean checkout of this source commit and launched against the user's locally compiled SwitchRecomp output produced from their own NUP. No game files were copied into the repository or uploaded.

`Test-GameImport.ps1` also accepted the local NUP and reported title ID `0x01008EC006BE2000`, base version `0`, and merged update version `65536`. Its launcher checks passed for the combined ExeFS/RomFS parent, selecting the ExeFS folder directly, selecting the RomFS folder directly, and selecting separate ExeFS and RomFS folders.

On an AMD Radeon RX 7900 XT with OpenGL 4.6 driver 26.12.1, the default source-package settings (`renderer=opengl`, `driver_exclusive=auto`, `shader_thread=1`, internal resolution 1.0) rendered 1,425 frames over about 30 seconds in the main menu. The log showed no invalid-memory-access crash. The process was stopped after this observation.

This verifies runtime startup and main-menu rendering with this local output. It does not verify controller input, level selection, physics gameplay, other GPUs/drivers, or full-session stability. It is not a RecompLauncher team security review. Do not treat it as release approval.
