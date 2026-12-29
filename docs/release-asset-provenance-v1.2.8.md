# v1.2.8 release asset provenance

This record identifies the exact public v1.2.8 assets and the source state currently available in Git. It does not claim that the historical release binaries can be reproduced from that source state.

## Public release

- Release: [v1.2.8](https://github.com/edremix/Art-of-Balance-Switch-PC-Port-by-edremix/releases/tag/v1.2.8)
- Release tag commit: `548b0c3684f675bdf22fa23fb2fc7dbc5d4b3097`
- Source/build commit added for review: [`1876575ea910fd917bcda0a46bf32b4cc192d001`](https://github.com/edremix/Art-of-Balance-Switch-PC-Port-by-edremix/commit/1876575ea910fd917bcda0a46bf32b4cc192d001)

## Published asset checksums

The SHA-256 values below are GitHub's published release-asset digests:

| Asset | SHA-256 |
|---|---|
| [`Art-of-Balance-PC-Port-v1.2.8-Source.zip`](https://github.com/edremix/Art-of-Balance-Switch-PC-Port-by-edremix/releases/download/v1.2.8/Art-of-Balance-PC-Port-v1.2.8-Source.zip) | `eb8d36d4e2aec199628191049a95f8fc0e7e5cbf8e7ec8e05eb7f341a976b2d6` |
| [`Art-of-Balance-PC-Port-v1.2.8-Windows-x64-Setup.exe`](https://github.com/edremix/Art-of-Balance-Switch-PC-Port-by-edremix/releases/download/v1.2.8/Art-of-Balance-PC-Port-v1.2.8-Windows-x64-Setup.exe) | `1a7572165454926f3e81e3f1753009062ce47295b19a925df16e60d4b5e3d1bc` |
| [`Art-of-Balance-PC-Port-v1.2.8-Windows-x64.zip`](https://github.com/edremix/Art-of-Balance-Switch-PC-Port-by-edremix/releases/download/v1.2.8/Art-of-Balance-PC-Port-v1.2.8-Windows-x64.zip) | `b9e3803f120770995f9efa970e51076b915f78566406f07aebeb68ac2f34b94e` |

The release tag and source/build commit are different Git commits. The v1.2.8 assets predate the source/build record, and no build log or immutable artifact manifest ties those exact asset bytes to commit `1876575ea910fd917bcda0a46bf32b4cc192d001`. Their source-to-binary mapping is therefore **unverified**. The existing assets are left unchanged.

### Development-history clarification

The developer reports that early development used extracted ExeFS/RomFS folders, and that the personal NUP was created from an NSP later, after that work was already well underway. The developer also reports that build and release files were mixed during repeated RecompLauncher iterations. This history explains why the exact historical asset lineage is difficult to establish; it does not identify which file produced each v1.2.8 asset. The reported mixing could have contributed to confusing or inconsistent security-scan results, but no causal link to any specific VirusTotal detection has been established.

## Source-built runtime evidence

A local runtime built from the pinned SwitchRECOMP v190 source and the recorded toolchain has SHA-256 `10d3fbd8a6a08dcf6938e38abec4969b0da81f2e013683a543af6a05155997b5`. This hash identifies a local build result; it is not the digest of a v1.2.8 release asset and must not be used to claim that the historical setup or portable archive contains that runtime.

See [runtime build provenance](runtime-build-provenance-v1.2.8.json) and [local validation results](validation-v1.2.8.md).
