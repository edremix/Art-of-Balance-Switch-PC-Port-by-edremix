param(
  [string]$SourceInstaller = (Join-Path $PSScriptRoot 'Art-of-Balance-PC-Port-v1.0-Bring-Your-Own-Game-Files.exe'),
  [string]$OutputPath = (Join-Path $PSScriptRoot 'artifacts\Art-of-Balance-PC-Port-v1.2.6-Windows-x64-Setup.exe')
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$root = [IO.Path]::GetFullPath($PSScriptRoot)
$source = [IO.Path]::GetFullPath($SourceInstaller)
$output = [IO.Path]::GetFullPath($OutputPath)
$outputDir = [IO.Path]::GetDirectoryName($output)
if (-not (Test-Path -LiteralPath $source -PathType Leaf)) { throw "Source BYO installer not found: $source" }
if (-not (Test-Path -LiteralPath $outputDir -PathType Container)) { [IO.Directory]::CreateDirectory($outputDir) | Out-Null }
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) { $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path -LiteralPath $compiler)) { throw 'The Windows .NET Framework C# compiler is required.' }

$stage = Join-Path ([IO.Path]::GetTempPath()) ('aob-installer-' + [Guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($stage) | Out-Null
$payload = Join-Path ([IO.Path]::GetTempPath()) ('aob-installer-payload-' + [Guid]::NewGuid().ToString('N') + '.zip')
try {
  $assembly = [Reflection.Assembly]::LoadFile($source)
  $resourceName = $assembly.GetManifestResourceNames() | Where-Object { $_ -eq 'payload.zip' } | Select-Object -First 1
  if (-not $resourceName) { throw 'Source installer does not contain its portable payload.' }
  $stream = $assembly.GetManifestResourceStream($resourceName)
  try {
    $archive = [IO.Compression.ZipArchive]::new($stream, [IO.Compression.ZipArchiveMode]::Read)
    try {
      $allowed = @('Aob-Audio-Update.exe','Aob-Audio-Update.ini','Aob-Launcher.ps1','Aob-Launcher.cmd','ArtOfBalance.ico','LICENSE.txt','NOTICE.txt','libopus-LICENSE.txt')
      foreach ($entry in $archive.Entries) {
        if ($entry.FullName -match '^Assets/' -or $entry.FullName -match '^(README|Installation Guide|Setup Guide)') { continue }
        if ($allowed -notcontains $entry.FullName) { throw "Refusing unexpected installer payload entry: $($entry.FullName)" }
        $target = Join-Path $stage $entry.FullName
        [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target)) | Out-Null
        [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $target, $true)
      }
    } finally { $archive.Dispose() }
  } finally { $stream.Dispose() }
  foreach ($notice in @('LICENSE.txt', 'NOTICE.txt', 'libopus-LICENSE.txt')) {
    Copy-Item -LiteralPath (Join-Path $root $notice) -Destination (Join-Path $stage $notice) -Force
  }
  & (Join-Path $root 'Build-RecompLauncher.ps1') -OutputPath (Join-Path $stage 'AobRecompLauncher.exe')
  $vendor = Join-Path $root 'vendor\SwitchRecomp'
  if (-not (Test-Path -LiteralPath $vendor -PathType Container)) { throw "SwitchRecomp source tree not found: $vendor" }
  $vendorFiles = Get-ChildItem -LiteralPath $vendor -File -Recurse
  $gameObjects = @($vendorFiles | Where-Object { $_.Extension -in @('.o', '.obj') })
  if ($gameObjects.Count -gt 0) {
    Write-Output "Excluded $($gameObjects.Count) cached object files; generated game code must be compiled from the user's own dump."
  }
  foreach ($file in $vendorFiles) {
    if ($file.Extension -in @('.o', '.obj', '.pyc') -or $file.FullName -match '[\\/]__pycache__[\\/]') { continue }
    if (($file.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { throw "Refusing a linked vendor file: $($file.FullName)" }
    $relative = $file.FullName.Substring($vendor.Length).TrimStart('\')
    $target = Join-Path (Join-Path $stage 'SwitchRecomp') $relative
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target)) | Out-Null
    Copy-Item -LiteralPath $file.FullName -Destination $target
  }
  $currentRuntime = Join-Path $vendor 'bin\runtime_win64_win32.exe'
  if (-not (Test-Path -LiteralPath $currentRuntime -PathType Leaf)) { throw "Current SwitchRecomp runtime not found: $currentRuntime" }
  $expectedRuntimeHash = '217f1d8dbec8b9ce810531594990c05c7dbff96bd3fdee9658a4533fb601a1b4'
  $runtimeHash = (Get-FileHash -LiteralPath $currentRuntime -Algorithm SHA256).Hash.ToLowerInvariant()
  if ($runtimeHash -ne $expectedRuntimeHash) { throw "Unexpected SwitchRecomp runtime hash: $runtimeHash" }
  Copy-Item -LiteralPath $currentRuntime -Destination (Join-Path $stage 'Aob-Audio-Update.exe') -Force
  Write-Output "Using current path-aware SwitchRecomp runtime (SHA-256 $runtimeHash)."
  [IO.Compression.ZipFile]::CreateFromDirectory($stage, $payload, [IO.Compression.CompressionLevel]::Optimal, $false)
  $icon = Join-Path $root 'ArtOfBalance.ico'
  & $compiler /nologo /target:winexe /optimize+ /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll /reference:Microsoft.CSharp.dll "/win32icon:$icon" "/resource:$payload,payload.zip" "/out:$output" (Join-Path $root 'InstallerSource-Bootstrapper.cs')
  if ($LASTEXITCODE -ne 0) { throw "csc.exe failed with exit code $LASTEXITCODE" }
  $hash = (Get-FileHash -LiteralPath $output -Algorithm SHA256).Hash.ToLowerInvariant()
  Set-Content -LiteralPath ($output + '.sha256') -Value ($hash + '  ' + [IO.Path]::GetFileName($output)) -Encoding ascii
  Write-Output "Built themed ROM-free setup: $output"
  Write-Output "SHA-256: $hash"
} finally {
  $resolvedStage = [IO.Path]::GetFullPath($stage)
  $tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
  if ([IO.Path]::GetDirectoryName($resolvedStage).TrimEnd('\') -ne $tempRoot.TrimEnd('\') -or
      -not [IO.Path]::GetFileName($resolvedStage).StartsWith('aob-installer-', [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Refusing to remove an unexpected staging path.'
  }
  if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
  if (Test-Path -LiteralPath $payload) { Remove-Item -LiteralPath $payload -Force }
}

