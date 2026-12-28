# Security and release verification

## VirusTotal report for RecompLauncher Edition 1.1.1

The previously published ZIP (`Art-of-Balance-PC-Port-v1.1.1-Windows-x64.zip`, SHA-256 `2b1bb5fde4fc48f53be7053e257d2da10f3193d9d0e14e5cdd2985acd2e3a906`) was reported by VirusTotal as 4/61 detections. The listed names were Elastic (moderate confidence), MaxSecure generic Trojan, SentinelOne Static ML suspicious archive, and Tamiza generic ML. Microsoft, Kaspersky, Bitdefender, ESET, and most other listed engines reported undetected. VirusTotal also showed a generic Sysmon rule for executable file creation and heuristic tags. This is consistent with a compressed package containing a Windows executable, but it does not prove either that the file is malicious or that it is safe.

The RecompLauncher bridge source is available in this repository. It uses standard Windows Forms dialogs, copies the player's own files into RecompLauncher's data folder, starts the bundled game runtime, and in v1.2.0 offers a user-confirmed setup of portable Python/GCC for local recompilation. It contains no WMI queries, debugger checks, credential access, or network code. The SwitchRecomp setup script performs downloads only after the user confirms and verifies pinned SHA-256 checksums before extracting tools into that game's data folder.

Release packaging excludes generated per-game `.c` and `.o` translation outputs and refuses game ROM containers, extracted game folders, prepared game data, and recompiled code DLLs. The known-good tested game runtime is included as a separate, inspectable release component; it is not packed or obfuscated. The Windows executables are unsigned, so generic reputation detections may still occur. SHA-256 checksums let users verify the exact published bytes but do not replace a code-signing certificate or antivirus analysis.

## Release checks

- Rebuild the portable ZIP with `Build-PortableZip.ps1`; the script writes a `.sha256` sidecar.
- Compare the downloaded ZIP's SHA-256 with that sidecar before extracting it. This checks file integrity against the sidecar; it is not an author signature.
- No Authenticode signing certificate is used for these builds. Windows may therefore show an unknown publisher warning.
- Do not disable antivirus to run the package. If a security product blocks it, keep the file quarantined and submit the hash to that vendor for review.
- No Nintendo game dump, extracted game content, keys, or generated game-code DLL is part of the release archive.
