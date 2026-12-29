# SwitchRECOMP source pin and local changes

## Upstream pin

- Upstream repository: [SwitchRECOMP](https://github.com/SwitchRECOMP-Dev/SwitchRECOMP)
- Release tag: `v190`
- Resolved source commit: [`713c8618689afb26b904673a0f2f9901eb6baf7b`](https://github.com/SwitchRECOMP-Dev/SwitchRECOMP/tree/713c8618689afb26b904673a0f2f9901eb6baf7b)
- Upstream license at that exact commit: [`LICENSE.txt`](https://github.com/SwitchRECOMP-Dev/SwitchRECOMP/blob/713c8618689afb26b904673a0f2f9901eb6baf7b/LICENSE.txt)
- Additional terms and attribution: [upstream `NOTICE.txt`](https://github.com/SwitchRECOMP-Dev/SwitchRECOMP/blob/713c8618689afb26b904673a0f2f9901eb6baf7b/NOTICE.txt), also retained as [`vendor/SwitchRecomp/NOTICE.txt`](vendor/SwitchRecomp/NOTICE.txt).

The project vendors the CLI/runtime source subset needed for this port at [`vendor/SwitchRecomp`](vendor/SwitchRecomp). It does not vendor upstream GUI/application projects or test content that is not used by the build. The build source is described by three ordered patches: [`patches/switchrecomp-v190-aob.patch`](patches/switchrecomp-v190-aob.patch), [`patches/aob-v190-runtime-fixes.patch`](patches/aob-v190-runtime-fixes.patch), then [`patches/aob-v190-music-sharpen-cursor.patch`](patches/aob-v190-music-sharpen-cursor.patch). Port-only files include [`nup_import.py`](vendor/SwitchRecomp/nup_import.py) and [`runtime/switchrecomp_win_compat.c`](vendor/SwitchRecomp/runtime/switchrecomp_win_compat.c).

## Runtime build target

`Build-Runtime.ps1` invokes the pinned `switchrecomp.py` with these arguments:

```text
--build-runtime --target win64 --backend win32 --cc <absolute-path-to-x86_64-w64-mingw32-clang.exe>
```

The verified local candidate used Python 3.12.10 and llvm-mingw's `x86_64-w64-mingw32-clang.exe` (Clang 23.1.7; SHA-256 `52d71f40514a420c7f3aca15cd8ab9e3f61a31e7b942e82fcf0378fa1d3dea58`). Python and compiler executable paths are explicit inputs. The build writes a local runtime and a `Build-Provenance.json` containing the tool versions, compiler hash, and output hash. Do not treat a runtime as reproducible unless those recorded values and the output hash match.

The source subset does not include prebuilt third-party runtime archives. `Build-Opus.ps1` downloads or accepts the official Opus 1.5.2 source archive, verifies SHA-256 `65c1d2f78b9f2fb20082c38cbe47c951ad5839345876e46941612ee87f9a7ce1`, then builds a static Windows library with CMake/Ninja and `OPUS_DISABLE_INTRINSICS=ON`. The runtime build temporarily places that generated `libopus.a` at SwitchRecomp's expected path and removes it afterward. The source archive, build script, license, options, and runtime/library hashes are recorded; no `.a` library is checked in. Disabling intrinsics was selected after the first local Opus build with default SIMD options exited during startup; the scalar build initialized the decoder, ran for over four minutes, and the user confirmed audible background music. This is still a local smoke test, not a long-session stability guarantee.

Optional `runtime/snxvk/libsnxvk.a`, `runtime/spvc/win/libspvc.a`, OpenH264, and VP9 archives remain absent. The candidate therefore builds without its native Vulkan renderer, uses the LSFG stub, and disables those optional video decoders. This source candidate is not feature-equivalent to the historical v1.2.8 runtime, and no new release is approved.

The generated build wrappers are compiled with the Windows .NET Framework 4.x `csc.exe`, `/target:winexe`, `/optimize+`, Windows Forms and Drawing references, and the checked-in `ArtOfBalance.ico`. `Build-Release.ps1` creates the local runtime, themed setup, portable RecompLauncher archive, and a source-only archive in that order. It does not upload files.

## v1.2.8 runtime provenance finding

The `Aob-Audio-Update.exe` inside the v1.2.8 source and portable archives is 1,451,008 bytes with SHA-256 `cba3c6588478adb9e72309429cd150e59db98854c83083262784fd472ecf44aa`. The v190 `runtime_win64_win32.exe` found in the pre-existing local vendor tree is 978,944 bytes with SHA-256 `217f1d8dbec8b9ce810531594990c05c7dbff96bd3fdee9658a4533fb601a1b4`. They are not byte-identical. This establishes that the v1.2.8 executable was not a direct rename/copy of that exact runtime file. It does not establish which source revision or build options produced the v1.2.8 executable. Therefore that executable's historical source provenance remains unverified; this source branch excludes it and builds a new runtime only from the pinned source target above.

## Security review boundary

The separate RecompLauncher security review for the v1.2.8 package is **OPEN** until the RecompLauncher team clears it. Source/build provenance and local import validation do not count as that review or as a release approval.


## Source subset and notices

The checked-in vendor tree is a source subset, not a complete copy of the upstream repository. The upstream notice also points to license material under `tool/audio_decode` and `tool/deps`; those directories are not included in this subset and are not inputs to the documented runtime build. License and notice files for dependencies that are included in the vendored runtime subset remain in the repository. If a future source or binary package adds any of the omitted upstream components, its corresponding license and notice materials must be included as well.

The README now includes the required visible credit **“SwitchRecomp by MZ Labs.”** The upstream notice separately requires the startup screen to show the SwitchRECOMP logo and the unchanged readable text `SwitchRECOMP (c) 2026 MZ Labs`. The source-built candidate reaches rendered gameplay, but the required logo and exact startup notice have not yet been visually verified. Preserve this requirement and do not treat the title/menu/gameplay test as proof that the startup notice is present.
