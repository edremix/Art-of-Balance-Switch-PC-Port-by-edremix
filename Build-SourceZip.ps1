param(
  [string]$OutputPath = (Join-Path $PSScriptRoot 'artifacts\Art-of-Balance-PC-Port-v1.2.9-Source.zip')
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$root = [IO.Path]::GetFullPath($PSScriptRoot)
$output = [IO.Path]::GetFullPath($OutputPath)
$outputDir = [IO.Path]::GetDirectoryName($output)
if (-not (Test-Path -LiteralPath $outputDir -PathType Container)) { [IO.Directory]::CreateDirectory($outputDir) | Out-Null }

$files = @(
  '.gitignore', 'AobRecompLauncher.cs', 'ArtOfBalance.ico',
  'Art-of-Balance.ini', 'Aob-Launcher.ps1', 'Aob-Launcher.cmd', 'Build-Installer.ps1', 'Build-PortableZip.ps1', 'Build-RecompLauncher.ps1', 'Build-Runtime.ps1', 'Build-SourceZip.ps1', 'Copy-SwitchRecompSources.ps1', 'Build-Release.ps1', 'Test-GameImport.ps1',
  'CHANGELOG.md', 'Installation Guide.md', 'InstallerSource-Bootstrapper.cs', 'LICENSE.txt', 'NOTICE.txt', 'README.md',
  'RecompLauncher Setup.md', 'SECURITY.md', 'Setup Guide.md', 'libopus-LICENSE.txt', 'recomplauncher.json', 'UPSTREAM-SWITCHRECOMP.md'
)
$stage = Join-Path ([IO.Path]::GetTempPath()) ('aob-source-' + [Guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($stage) | Out-Null
try {
  foreach ($relative in $files) {
    $source = Join-Path $root $relative
    if (-not (Test-Path -LiteralPath $source -PathType Leaf)) { throw "Required source file is missing: $relative" }
    $target = Join-Path $stage $relative
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target)) | Out-Null
    Copy-Item -LiteralPath $source -Destination $target
  }
  foreach ($folder in @('docs', 'patches', 'vendor\SwitchRecomp')) {
    $source = Join-Path $root $folder
    if (-not (Test-Path -LiteralPath $source -PathType Container)) { throw "Required source folder is missing: $folder" }
    $target = Join-Path $stage $folder
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target)) | Out-Null
    if ($folder -eq 'vendor\SwitchRecomp') {
      & (Join-Path $root 'Copy-SwitchRecompSources.ps1') -SourcePath $source -DestinationPath $target
    } else {
      Copy-Item -LiteralPath $source -Destination $target -Recurse
    }
  }
  $binary = Get-ChildItem -LiteralPath $stage -File -Recurse | Where-Object { $_.Extension -match '^(?i)\.(exe|dll|nup|nsp|xci|nca|nro|sav|pyc|pyo|o|obj|a|lib)$' }
  if ($binary) { throw "Source archive contains a generated or game-specific binary: $($binary[0].FullName)" }
  if (Test-Path -LiteralPath $output) { Remove-Item -LiteralPath $output -Force }
  [IO.Compression.ZipFile]::CreateFromDirectory($stage, $output, [IO.Compression.CompressionLevel]::Optimal, $false)
  $hash = (Get-FileHash -LiteralPath $output -Algorithm SHA256).Hash.ToLowerInvariant()
  Set-Content -LiteralPath ($output + '.sha256') -Value ($hash + '  ' + [IO.Path]::GetFileName($output)) -Encoding ascii
  Write-Output "Created source archive: $output"
  Write-Output "SHA-256: $hash"
} finally {
  $resolvedStage = [IO.Path]::GetFullPath($stage)
  $tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
  if ([IO.Path]::GetDirectoryName($resolvedStage).TrimEnd('\') -ne $tempRoot.TrimEnd('\') -or
      -not [IO.Path]::GetFileName($resolvedStage).StartsWith('aob-source-', [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Refusing to remove an unexpected staging path.'
  }
  if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
}
