param(
  [Parameter(Mandatory = $true)][string]$Python,
  [Parameter(Mandatory = $true)][string]$Compiler,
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
$compilerVersion = (& $compilerPath --version 2>&1 | Select-Object -First 1 | Out-String).Trim()
if (-not $compilerVersion) { throw 'Could not identify the selected C compiler.' }
$pythonVersion = (& $pythonPath --version 2>&1 | Out-String).Trim()
if (-not $pythonVersion) { throw 'Could not identify the selected Python runtime.' }
$previousBytecodeSetting = $env:PYTHONDONTWRITEBYTECODE
$env:PYTHONDONTWRITEBYTECODE = '1'
try { & $pythonPath $script --build-runtime --target win64 --backend win32 --cc $compilerPath }
finally { $env:PYTHONDONTWRITEBYTECODE = $previousBytecodeSetting }
if ($LASTEXITCODE -ne 0) { throw "SwitchRecomp runtime build failed with exit code $LASTEXITCODE" }
if (-not (Test-Path -LiteralPath $runtime -PathType Leaf)) { throw "Runtime build did not produce: $runtime" }
Copy-Item -LiteralPath $runtime -Destination $output -Force
$runtimeHash = (Get-FileHash -LiteralPath $output -Algorithm SHA256).Hash.ToLowerInvariant()
$compilerHash = (Get-FileHash -LiteralPath $compilerPath -Algorithm SHA256).Hash.ToLowerInvariant()
$provenance = [ordered]@{
  product = 'Art of Balance Switch PC Port by edremix'
  sourceBase = 'SwitchRECOMP-Dev/SwitchRECOMP v190, commit 713c8618689afb26b904673a0f2f9901eb6baf7b plus patches/switchrecomp-v190-aob.patch and patches/aob-v190-runtime-fixes.patch'
  command = 'python switchrecomp.py --build-runtime --target win64 --backend win32 --cc <compiler-path>'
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
