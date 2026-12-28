Attempting to perform the InitializeDefaultDrives operation on the 'FileSystem' provider failed.
# SwitchRECOMP source pin and local changes

## Upstream pin

- Repository: <https://github.com/SwitchRECOMP-Dev/SwitchRECOMP>
- Release tag: `v190`
- Resolved commit: `713c8618689afb26b904673a0f2f9901eb6baf7b`
- Pinned source tree: <https://github.com/SwitchRECOMP-Dev/SwitchRECOMP/tree/713c8618689afb26b904673a0f2f9901eb6baf7b>
- License and notices: preserve the upstream AGPL-3.0 license, copyright notice, and `vendor/SwitchRecomp/NOTICE.txt` when redistributing source or binaries.

The project vendors the CLI/runtime source subset needed for this port. It does not vendor upstream GUI/application projects or test content that is not used by the build. The subset is under `vendor/SwitchRecomp`. Port-specific edits are recorded in `patches/switchrecomp-v190-aob.patch` and the incremental `patches/aob-v190-runtime-fixes.patch`; port-only files include `nup_import.py` and `runtime/switchrecomp_win_compat.c`.

## Public patch and format references

The two port patches are authored for this project and are applied in this order to the pinned v190 source:

1. [`switchrecomp-v190-aob.patch`](https://github.com/edremix/Art-of-Balance-Switch-PC-Port-by-edremix/blob/4f6f6bdbb76895bfeb0b88af8d8cefc2f535f772/patches/switchrecomp-v190-aob.patch)
2. [`aob-v190-runtime-fixes.patch`](https://github.com/edremix/Art-of-Balance-Switch-PC-Port-by-edremix/blob/4f6f6bdbb76895bfeb0b88af8d8cefc2f535f772/patches/aob-v190-runtime-fixes.patch)

The NUP importer is a project-written parser of the public [NUP v1 format specification](https://github.com/a55uka/nup/blob/a4840f06c94ddeb414eea5b33c9704ffe995f11c/SPEC.md), pinned at commit `a4840f06c94ddeb414eea5b33c9704ffe995f11c`. That specification's repository carries an [MIT license](https://github.com/a55uka/nup/blob/a4840f06c94ddeb414eea5b33c9704ffe995f11c/LICENSE). The importer does not use or copy a decryptor and does not accept encrypted NSP/XCI input.

The incremental runtime patch includes two original Art of Balance fragment-shader translations used by the deferred framebuffer passes, plus removal of an unused uniform declaration that crashes the AMD OpenGL compiler. It also supplies a generated neutral JPEG for the PC profile-image service, which the game queries during startup. The JPEG contains no game assets. These source changes are built into the runtime by `Build-Runtime.ps1`.

## Runtime build target

`Build-Runtime.ps1` invokes the pinned `switchrecomp.py` with these arguments:

```text
--build-runtime --target win64 --backend win32 --cc <absolute-path-to-x86_64-w64-mingw32-gcc.exe>
```

The command uses Python 3.14 with its standard-library `compression.zstd` module and an x86_64-w64-mingw32 GCC compiler. Python and compiler executable paths are explicit inputs. The build writes a local runtime and a `Build-Provenance.json` containing the tool versions, compiler hash, and output hash. Do not treat a runtime as reproducible unless those recorded values and the output hash match.

The generated build wrappers are compiled with the Windows .NET Framework 4.x `csc.exe`, `/target:winexe`, `/optimize+`, Windows Forms and Drawing references, and the checked-in `ArtOfBalance.ico`. `Build-Release.ps1` creates the local runtime, themed setup, portable RecompLauncher archive, and a source-only archive in that order. It does not upload files.

## v1.2.8 runtime provenance finding

The `Aob-Audio-Update.exe` inside the v1.2.8 source and portable archives is 1,451,008 bytes with SHA-256 `cba3c6588478adb9e72309429cd150e59db98854c83083262784fd472ecf44aa`. The v190 `runtime_win64_win32.exe` found in the pre-existing local vendor tree is 978,944 bytes with SHA-256 `217f1d8dbec8b9ce810531594990c05c7dbff96bd3fdee9658a4533fb601a1b4`. They are not byte-identical. This establishes that the v1.2.8 executable was not a direct rename/copy of that exact runtime file. It does not establish which source revision or build options produced the v1.2.8 executable. Therefore that executable's historical source provenance remains unverified; this source branch excludes it and builds a new runtime only from the pinned source target above.

## Security review boundary

The separate RecompLauncher security review for the v1.2.8 package is **OPEN** until the RecompLauncher team clears it. Source/build provenance and local import validation do not count as that review or as a release approval.
