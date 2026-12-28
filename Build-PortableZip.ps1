param(
  [string]$OutputPath = (Join-Path $PSScriptRoot 'artifacts\Art-of-Balance-PC-Port-v1.2.9-Windows-x64.zip')
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$root = [IO.Path]::GetFullPath($PSScriptRoot)
$output = [IO.Path]::GetFullPath($OutputPath)
$outputDir = [IO.Path]::GetDirectoryName($output)
if (-not (Test-Path -LiteralPath $outputDir -PathType Container)) { [IO.Directory]::CreateDirectory($outputDir) | Out-Null }
$required = @('Art-of-Balance.exe','Art-of-Balance.ini','Aob-Launcher.ps1','Aob-Launcher.cmd','ArtOfBalance.ico','recomplauncher.json','RecompLauncher Setup.md','LICENSE.txt','NOTICE.txt','libopus-LICENSE.txt')
foreach ($relative in $required) { if (-not (Test-Path -LiteralPath (Join-Path $root $relative) -PathType Leaf)) { throw "Required build input is missing: $relative" } }

$stage = Join-Path ([IO.Path]::GetTempPath()) ('aob-portable-' + [Guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($stage) | Out-Null
try {
  foreach ($relative in $required) { Copy-Item -LiteralPath (Join-Path $root $relative) -Destination (Join-Path $stage $relative) }
  Copy-Item -LiteralPath (Join-Path $root 'RecompLauncher Setup.md') -Destination (Join-Path $stage 'README.md')
  & (Join-Path $root 'Build-RecompLauncher.ps1') -OutputPath (Join-Path $stage 'AobRecompLauncher.exe')
  & (Join-Path $root 'Copy-SwitchRecompSources.ps1') -SourcePath (Join-Path $root 'vendor\SwitchRecomp') -DestinationPath (Join-Path $stage 'SwitchRecomp')
  if (Test-Path -LiteralPath $output) { Remove-Item -LiteralPath $output -Force }
  [IO.Compression.ZipFile]::CreateFromDirectory($stage, $output, [IO.Compression.CompressionLevel]::Optimal, $false)
  $hash = (Get-FileHash -LiteralPath $output -Algorithm SHA256).Hash.ToLowerInvariant()
  Set-Content -LiteralPath ($output + '.sha256') -Value ($hash + '  ' + [IO.Path]::GetFileName($output)) -Encoding ascii
  Write-Output "Built source-traceable portable archive: $output"
  Write-Output "SHA-256: $hash"
} finally {
  $resolvedStage = [IO.Path]::GetFullPath($stage)
  $tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
  if ([IO.Path]::GetDirectoryName($resolvedStage).TrimEnd('\') -ne $tempRoot.TrimEnd('\') -or -not [IO.Path]::GetFileName($resolvedStage).StartsWith('aob-portable-', [StringComparison]::OrdinalIgnoreCase)) { throw 'Refusing to remove an unexpected staging path.' }
  if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
}
