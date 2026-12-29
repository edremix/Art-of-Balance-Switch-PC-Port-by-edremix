# Local validation for v1.2.8 source build

These results describe local checks on the developer PC. They do not represent a RecompLauncher team review or a cross-machine compatibility claim. No game dump, extracted game content, save data, or recompiled game DLL is included in this repository.

The developer reports that the **published v1.2.8 build installed through RecompLauncher starts**. That is a separate, user-confirmed result from the source-runtime smoke test below; it does not demonstrate that the newly source-built runtime works.

## Passed checks

| Check | Result |
|---|---|
| Pinned source patch | The port patch applies to SwitchRECOMP v190 commit `713c8618689afb26b904673a0f2f9901eb6baf7b`. |
| NUP import and recompile | Freshly tested from the developer-provided local NUP: title ID `01008EC006BE2000`, base version 0, update version 65536; SwitchRecomp generated and linked the game-code DLL. The NUP and generated code are not part of this repository. |
| Folder input | The combined parent folder, direct ExeFS folder, direct RomFS folder, and separate ExeFS/RomFS selections passed the local input checks. |
| Runtime build | The pinned source runtime built with Python 3.14.11 and the recorded llvm-mingw GCC wrapper. See [runtime provenance](runtime-build-provenance-v1.2.8.json). |
| Game-code translation | A local compile from the developer's extracted game files completed and produced a code DLL. Those files and output were kept out of Git and removed from the temporary test directory. |


## Fresh NUP runtime smoke test

On 2026-12-28, the supplied local NUP was imported into a new isolated folder, then recompiled with the pinned SwitchRECOMP v190 source and the recorded Windows toolchain. The newly generated game-code DLL was run with the exact local runtime whose SHA-256 matches the published v1.2.8 runtime. It rendered 124 frames at 6.70 seconds and 425 frames at 11.70 seconds. The runtime log also reported non-silent stereo PCM with music active. This confirms that the provided NUP is accepted, recompiles successfully, and runs with the known-good v1.2.8 runtime on this PC.

This test does not establish a byte-for-byte match between the NUP and the earlier extracted folder because that folder is not currently available for comparison. It does show that the NUP itself is not the reason this build fails with the source-built runtime: the same NUP-generated code reaches gameplay rendering with the v1.2.8 runtime. No NUP, game-code DLL, generated C, or runtime log was added to Git.


## Input chronology and interpretation

The developer clarified that early development used extracted ExeFS/RomFS folders. Their personal NUP was created from an NSP later, after that work was already well underway. Therefore, the earlier folder-based development was not performed from that NUP. The current local comparison confirms the two extracted data folders used in the runtime checks match, but the original NUP is unavailable for a fresh byte-for-byte comparison. The first-frame failure cannot currently be attributed to NUP versus folder input.

## Failed source-runtime smoke test

The newly source-built runtime did not reach its first frame on the local Windows test PC:

- With a newly generated code DLL, the log initialized the modules and RomFS, then reported `frames=0`, `submits=1`, and `draws=0` after roughly 12 seconds.
- The same source-built runtime was tested separately with the previously used local game-code DLL and matching local game data. It also stayed at `frames=0` and displayed no game image.
- A controlled comparison then replaced only the runtime in an isolated copy, using the same game-code DLL, hints, INI, and data. The local runtime whose SHA-256 matches the v1.2.8 published binary (`cba3c6588478adb9e72309429cd150e59db98854c83083262784fd472ecf44aa`) reached 135 frames at 6.72 seconds and 436 frames at 11.72 seconds. The source-built runtime stayed at zero frames with those same inputs.
- The unmodified prebuilt v190 runtime (`217f1d8dbec8b9ce810531594990c05c7dbff96bd3fdee9658a4533fb601a1b4`) was then run with the same files: it also stayed at `frames=0`, `submits=1`, and `draws=0` at 6.93 and 11.96 seconds.
- Afterward, the extracted folder used for the source build and the data folder from the previously used local test were compared locally: both had the same `exefs/main` and all 1,697 RomFS files matched by path and content. The original NUP file is not currently mounted, so a byte-for-byte NUP-import-versus-folder comparison could not be repeated.
- Changing the local test renderer setting to the native Vulkan path did not change the result.

The controlled tests show that both the current source build and the unmodified prebuilt v190 runtime stall, while the v1.2.8-matching runtime renders with the same game files. This points to a behavioral difference between the historical v1.2.8 runtime and the available v190 baseline. The exact missing/changed code or build condition remains unknown.

## Isolated stall reproduction

The source-built runtime was launched again from a fresh temporary folder with copies of the local game-code DLL and prepared data. After 14 seconds it was still running but had produced no image. Its log reported `frames=0`, `submits=1`, and `draws=0`; at 6.71 seconds both the GPU worker and GL worker were idle. The log had reached the first 3D report-semaphore release before the stall. This is a repeatable startup stall, not a slow first shader compile or an input-format rejection. The temporary test folder is local only; no game data or log containing game content was added to Git.

Follow-up local debugger sampling showed the guest main thread entering a terminal game-side error/abort loop during this startup stall. The exact failing condition and message have not been identified. The earlier semaphore release happens before the stall, but that timing alone does not establish a GPU-synchronization defect. No safe source correction is known yet. Do not add a timeout or alter semaphore semantics speculatively: that could conceal a synchronization bug and create hangs or incorrect rendering later in the game.

## Historical project note

The prior v1.2.8 project README says that the release used the known-good runtime and deliberately left out `Build-Runtime.ps1` because rebuilding with the then-available local compiler output reproduced the black-screen regression. The v1.2.7 changelog also records resolving RecompLauncher’s black screen by staging the known-good v190 runtime beside the prepared game files. These historical notes agree with the controlled runtime comparison above. The later source branch reintroduced runtime rebuilding as a release step without a passing first-frame test; that release path must remain blocked until the runtime source/build is corrected and validated. The pinned-source runtime is **not ready for a replacement release** until its first-frame issue is fixed and retested. The previously published v1.2.8 files were not changed.

## User-confirmed gameplay smoke test

On the installed RecompLauncher build, the user confirmed these Windows gameplay checks:

| Check | Result |
|---|---|
| Xbox controller over Bluetooth | Windows joy.cpl detected the controller; LB + RB entered the game's menu. |
| Physics interaction | A wooden block could be picked up, moved over the basin, released, and then fell/rested as expected. |
| Level transition | B returned to the level selection screen; selecting a neighboring level loaded it correctly. |

This is a user-confirmed smoke test on the user's PC, not a full-game or cross-machine test. Compatibility with an actual older save remains unverified because no old save was available for migration testing.

## Windows window-title correction

The draft PR changes the Win32 backend to show the fixed title `Art of Balance`, independent of the executable filename. This addresses RecompLauncher installations that stage the runtime under a name such as `Aob-Audio-Update.exe`.

The changed source has not yet been built and exercised in a game window. The known source-runtime first-frame stall described above remains a blocker for validating that change in a newly built executable. The already-installed build's successful gameplay smoke test does not verify this source edit.

## Not verified

- Full-game completion or testing on another PC.
- Migration from an actual older save file.
- A successful first-frame/gameplay run from the newly source-built runtime, including verification of the new window title. The source-built runtime and the unmodified prebuilt v190 runtime still stall at zero frames in the documented test.
- A reproducible source-to-binary mapping for the published v1.2.8 assets.
- Clearance of the separate RecompLauncher security review.

Keep the v1.2.8 security review marked open until the RecompLauncher team clears it.
