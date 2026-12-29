param(
  [Parameter(Mandatory = $true)][string]$Python,
  [Parameter(Mandatory = $true)][string]$Compiler,
  [string]$GccToolchain,
  [string]$OpusArchivePath
)

$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath($PSScriptRoot)
& (Join-Path $root 'Build-Runtime.ps1') -Python $Python -Compiler $Compiler -GccToolchain $GccToolchain -OpusArchivePath $OpusArchivePath
if ($LASTEXITCODE -ne 0) { throw 'Runtime build failed.' }
Copy-Item -LiteralPath (Join-Path $root 'Build-Provenance.json') -Destination (Join-Path $root 'docs\runtime-build-provenance-v1.2.9.json') -Force
& (Join-Path $root 'Build-Installer.ps1')
if ($LASTEXITCODE -ne 0) { throw 'Installer build failed.' }
& (Join-Path $root 'Build-PortableZip.ps1')
if ($LASTEXITCODE -ne 0) { throw 'Portable archive build failed.' }
& (Join-Path $root 'Build-SourceZip.ps1')
if ($LASTEXITCODE -ne 0) { throw 'Source archive build failed.' }
Write-Output 'Release targets completed. Review the generated SHA-256 files and Build-Provenance.json before publishing.'
