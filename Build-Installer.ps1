param(
  [string]$OutputPath = (Join-Path $PSScriptRoot 'artifacts\Art-of-Balance-PC-Port-v1.2.9-Windows-x64-Setup.exe')
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$root = [IO.Path]::GetFullPath($PSScriptRoot)
$output = [IO.Path]::GetFullPath($OutputPath)
$outputDir = [IO.Path]::GetDirectoryName($output)
if (-not (Test-Path -LiteralPath $outputDir -PathType Container)) { [IO.Directory]::CreateDirectory($outputDir) | Out-Null }
$runtime = Join-Path $root 'Art-of-Balance.exe'
if (-not (Test-Path -LiteralPath $runtime -PathType Leaf)) { throw 'Build the runtime from the pinned source first with Build-Runtime.ps1.' }
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) { $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path -LiteralPath $compiler)) { throw 'The Windows .NET Framework C# compiler is required.' }

$stage = Join-Path ([IO.Path]::GetTempPath()) ('aob-installer-' + [Guid]::NewGuid().ToString('N'))
$payload = Join-Path ([IO.Path]::GetTempPath()) ('aob-installer-payload-' + [Guid]::NewGuid().ToString('N') + '.zip')
[IO.Directory]::CreateDirectory($stage) | Out-Null
try {
  $files = @('Art-of-Balance.exe','Art-of-Balance.ini','Aob-Launcher.ps1','Aob-Launcher.cmd','ArtOfBalance.ico','LICENSE.txt','NOTICE.txt','libopus-LICENSE.txt','Installation Guide.md','Setup Guide.md')
  foreach ($relative in $files) {
    $source = Join-Path $root $relative
    if (-not (Test-Path -LiteralPath $source -PathType Leaf)) { throw "Required build input is missing: $relative" }
    Copy-Item -LiteralPath $source -Destination (Join-Path $stage $relative)
  }
  & (Join-Path $root 'Build-RecompLauncher.ps1') -OutputPath (Join-Path $stage 'AobRecompLauncher.exe')
  & (Join-Path $root 'Copy-SwitchRecompSources.ps1') -SourcePath (Join-Path $root 'vendor\SwitchRecomp') -DestinationPath (Join-Path $stage 'SwitchRecomp')
  [IO.Compression.ZipFile]::CreateFromDirectory($stage, $payload, [IO.Compression.CompressionLevel]::Optimal, $false)
  $icon = Join-Path $root 'ArtOfBalance.ico'
  & $compiler /nologo /target:winexe /optimize+ /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll /reference:Microsoft.CSharp.dll "/win32icon:$icon" "/resource:$payload,payload.zip" "/out:$output" (Join-Path $root 'InstallerSource-Bootstrapper.cs')
  if ($LASTEXITCODE -ne 0) { throw "csc.exe failed with exit code $LASTEXITCODE" }
  $hash = (Get-FileHash -LiteralPath $output -Algorithm SHA256).Hash.ToLowerInvariant()
  Set-Content -LiteralPath ($output + '.sha256') -Value ($hash + '  ' + [IO.Path]::GetFileName($output)) -Encoding ascii
  Write-Output "Built source-traceable, ROM-free setup: $output"
  Write-Output "SHA-256: $hash"
} finally {
  $resolvedStage = [IO.Path]::GetFullPath($stage)
  $tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
  if ([IO.Path]::GetDirectoryName($resolvedStage).TrimEnd('\') -ne $tempRoot.TrimEnd('\') -or -not [IO.Path]::GetFileName($resolvedStage).StartsWith('aob-installer-', [StringComparison]::OrdinalIgnoreCase)) { throw 'Refusing to remove an unexpected staging path.' }
  if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
  if (Test-Path -LiteralPath $payload) { Remove-Item -LiteralPath $payload -Force }
}
