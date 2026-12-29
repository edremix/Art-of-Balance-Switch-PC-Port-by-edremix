param(
  [Parameter(Mandatory = $true)][string]$Python,
  [Parameter(Mandatory = $true)][string]$Compiler,
  [string]$GccToolchain,
  [string]$OpusArchivePath,
  [string]$OutputPath = (Join-Path $PSScriptRoot 'Art-of-Balance.exe')
)

$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath($PSScriptRoot)
$pythonPath = [IO.Path]::GetFullPath($Python)
$compilerPath = [IO.Path]::GetFullPath($Compiler)
$output = [IO.Path]::GetFullPath($OutputPath)
foreach ($path in @($pythonPath, $compilerPath)) { if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "Required tool was not found: $path" } }
$script = Join-Path $root 'vendor\SwitchRecomp\switchrecomp.py'
$runtime = Join-Path $root 'vendor\SwitchRecomp\bin\runtime_win64_win32.exe'
$opusBuild = Join-Path $root 'Build-Opus.ps1'
$opus = Join-Path $root 'vendor\SwitchRecomp\runtime\opus\win\libopus.a'
$opusOutput = Join-Path $root 'artifacts\opus\libopus.a'
$compilerVersion = (& $compilerPath --version 2>&1 | Select-Object -First 1 | Out-String).Trim()
if (-not $compilerVersion) { throw 'Could not identify the selected C compiler.' }
$pythonVersion = (& $pythonPath --version 2>&1 | Out-String).Trim()
if (-not $pythonVersion) { throw 'Could not identify the selected Python runtime.' }
$previousBytecodeSetting = $env:PYTHONDONTWRITEBYTECODE
$previousGccToolchain = $env:SWR_GCC_TOOLCHAIN
$env:PYTHONDONTWRITEBYTECODE = '1'
try {
  & $opusBuild -Compiler $compilerPath -GccToolchain $GccToolchain -ArchivePath $OpusArchivePath -OutputPath $opusOutput
  if ($LASTEXITCODE -ne 0) { throw "Opus build failed with exit code $LASTEXITCODE" }
  [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($opus)) | Out-Null
  Copy-Item -LiteralPath $opusOutput -Destination $opus -Force
  if (-not [string]::IsNullOrWhiteSpace($GccToolchain)) { $env:SWR_GCC_TOOLCHAIN = [IO.Path]::GetFullPath($GccToolchain) }
  & $pythonPath $script --build-runtime --target win64 --backend win32 --cc $compilerPath
  if ($LASTEXITCODE -ne 0) { throw "SwitchRecomp runtime build failed with exit code $LASTEXITCODE" }
}
finally {
  $env:PYTHONDONTWRITEBYTECODE = $previousBytecodeSetting
  $env:SWR_GCC_TOOLCHAIN = $previousGccToolchain
  if (Test-Path -LiteralPath $opus) { Remove-Item -LiteralPath $opus -Force }
}
if (-not (Test-Path -LiteralPath $runtime -PathType Leaf)) { throw "Runtime build did not produce: $runtime" }
Copy-Item -LiteralPath $runtime -Destination $output -Force
$runtimeHash = (Get-FileHash -LiteralPath $output -Algorithm SHA256).Hash.ToLowerInvariant()
$compilerHash = (Get-FileHash -LiteralPath $compilerPath -Algorithm SHA256).Hash.ToLowerInvariant()
$provenance = [ordered]@{
  product = 'Art of Balance Switch PC Port by edremix'
  sourceBase = 'SwitchRECOMP-Dev/SwitchRECOMP v190, commit 713c8618689afb26b904673a0f2f9901eb6baf7b plus patches/switchrecomp-v190-aob.patch, patches/aob-v190-runtime-fixes.patch, and patches/aob-v190-music-sharpen-cursor.patch'
  command = 'Build-Opus.ps1 (Opus 1.5.2, SHA-256 verified, intrinsics disabled), then python switchrecomp.py --build-runtime --target win64 --backend win32 --cc <compiler-path>'
  opusSource = 'Opus 1.5.2; https://downloads.xiph.org/releases/opus/opus-1.5.2.tar.gz'
  opusSourceSha256 = '65c1d2f78b9f2fb20082c38cbe47c951ad5839345876e46941612ee87f9a7ce1'
  opusBuild = 'Static library, Release, OPUS_DISABLE_INTRINSICS=ON'
  opusLibrarySha256 = (Get-FileHash -LiteralPath $opusOutput -Algorithm SHA256).Hash.ToLowerInvariant()
  opusEnabled = $true
  pythonVersion = $pythonVersion
  compiler = [IO.Path]::GetFileName($compilerPath)
  compilerVersion = $compilerVersion
  compilerSha256 = $compilerHash
  outputSha256 = $runtimeHash
  recompLauncherSecurityReview = 'OPEN - pending RecompLauncher team review'
}
$proofPath = Join-Path ([IO.Path]::GetDirectoryName($output)) 'Build-Provenance.json'
$provenance | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $proofPath -Encoding utf8
Write-Output "Built runtime: $output"
Write-Output "SHA-256: $runtimeHash"
Write-Output "Build proof: $proofPath"
