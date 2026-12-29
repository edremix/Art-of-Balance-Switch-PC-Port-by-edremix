# v1.2.9 combined candidate local validation

This draft combines the startup and shader fixes from PR #4 with the Windows title fix from PR #3. It is not a release approval. No game dump, prepared game data, game-code DLL, save data, or rebuilt executable is included in Git.

## Source and build

- Upstream: SwitchRECOMP v190, commit `713c8618689afb26b904673a0f2f9901eb6baf7b`.
- Project patches, in order: `patches/switchrecomp-v190-aob.patch`, `patches/aob-v190-runtime-fixes.patch`, then `patches/aob-v190-music-sharpen-cursor.patch`. The complete chain applies to a fresh copy of the pinned source. The patched files were compared with the checked-in vendor source; they match after normalizing Windows line endings.
- Runtime: `Art-of-Balance.exe`, Windows x64, OpenGL.
- Python: 3.12.10. Compiler: llvm-mingw `x86_64-w64-mingw32-clang.exe`, Clang 23.1.7, SHA-256 `52d71f40514a420c7f3aca15cd8ab9e3f61a31e7b942e82fcf0378fa1d3dea58`.
- Opus source: official 1.5.2 archive, SHA-256 `65c1d2f78b9f2fb20082c38cbe47c951ad5839345876e46941612ee87f9a7ce1`; static Release build with `OPUS_DISABLE_INTRINSICS=ON`.
- Current test runtime SHA-256: `74e834154d28bd75a7374390774b9ebcfdea51d318b6daa9e0e4dfc176e87a85`.
- Generated build details are in the local, ignored `artifacts/Build-Provenance.json`. The executable was copied byte-for-byte to a separate test folder and renamed only to match the available prepared game sidecars. Those sidecars remain outside Git.

## Regression fixes in the current source

- OpenGL now parses `sharpen` from the INI and applies the CAS output filter. The INI and RecompLauncher both default it to 40%. A duplicated `sharpen=0` entry had overridden the value, so the launcher's fresh-install default also kept the filter off; both sources now have a single 40% default.
- Windows hides the desktop cursor while the focused game window is under the pointer, while the controls window and unfocused desktop still show the Windows cursor. The game's own hand remains visible.
- Opus is built from the checksum-verified public source and linked into the runtime. No generated static library is committed.

## Current local gameplay test

The current build was started against the developer's existing prepared game output and remained running for over four minutes. The log shows about 60 FPS throughout, no failed shaders, no missing shader programs, and successful Opus decoder initialization. One unsupported texture-format report is logged as ignored; it did not prevent rendering or the observed level transition. The user confirmed that music is audible, the level-selection background is sharp, and only one in-game hand cursor is visible.

On this exact test binary, the user also confirmed Xbox-controller input in the menu, moving and releasing a wooden block with expected physics, and returning to the level selector to load an adjacent level. The window title displayed `Art of Balance`. This is a local gameplay smoke test, not a crash-free guarantee across long sessions, levels, machines, or drivers.

## Diagnostic history

The first local runtime linked an Opus build with the upstream default SIMD options and exited during startup after about four seconds. A diagnostic runtime with Opus disabled and sharpening set to 0 ran for 12 seconds. The same no-Opus runtime with sharpening at 40% also ran for 12 seconds. The current runtime built with Opus intrinsics disabled remained running for over four minutes and logged successful decoder creation. This isolates the observed startup exit to the initial Opus build variant; it does not prove that the scalar library will remain crash-free in longer sessions.

## Still open

- Longer gameplay, long-session stability, every level, and other GPUs/drivers.
- Migration from an actual older save file; no old save was available for this test.
- Historical source provenance for the published v1.2.8 runtime.
- RecompLauncher security review, which remains open until its team clears the package.

The v1.2.8 release assets remain unchanged. Do not treat this candidate as release-ready or create a release from this local smoke test.
