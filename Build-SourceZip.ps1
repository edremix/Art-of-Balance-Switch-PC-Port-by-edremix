param(
  [string]$OutputPath = (Join-Path $PSScriptRoot 'artifacts\Art-of-Balance-PC-Port-v1.2.6-Source.zip')
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$root = [IO.Path]::GetFullPath($PSScriptRoot)
$output = [IO.Path]::GetFullPath($OutputPath)
$outputDir = [IO.Path]::GetDirectoryName($output)
$vendor = Join-Path $root 'vendor\SwitchRecomp'
if (-not (Test-Path -LiteralPath $vendor -PathType Container)) { throw "SwitchRecomp source tree not found: $vendor" }
if (-not (Test-Path -LiteralPath $outputDir -PathType Container)) { [IO.Directory]::CreateDirectory($outputDir) | Out-Null }

$stage = Join-Path ([IO.Path]::GetTempPath()) ('aob-source-' + [Guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($stage) | Out-Null
try {
  $tracked = @(& git -C $root ls-files)
  if ($LASTEXITCODE -ne 0 -or $tracked.Count -eq 0) { throw 'Could not enumerate tracked project source files.' }
  foreach ($relative in $tracked) {
    if ([string]::IsNullOrWhiteSpace($relative) -or $relative -match '(^|[\\/])\.git([\\/]|$)|(^|[\\/])artifacts([\\/]|$)|(^|[\\/])audit([\\/]|$)|(^|[\\/])__pycache__([\\/]|$)') { continue }
    if ([IO.Path]::GetExtension($relative) -in @('.o', '.obj', '.pyc', '.nup', '.nsp', '.xci', '.nca', '.sav')) { continue }
    if ($relative -match '(^|[\\/])romfs([\\/]|$)|(^|[\\/])exefs([\\/]|$)|_code\.dll$|_data([\\/]|$)') { continue }
    $source = Join-Path $root $relative
    if (-not (Test-Path -LiteralPath $source -PathType Leaf)) { throw "Tracked source file is missing: $relative" }
    $item = Get-Item -LiteralPath $source -Force
    if (($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { throw "Refusing a linked project file: $relative" }
    $target = Join-Path $stage $relative
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target)) | Out-Null
    Copy-Item -LiteralPath $source -Destination $target
  }

  $vendorFiles = Get-ChildItem -LiteralPath $vendor -File -Recurse
  foreach ($file in $vendorFiles) {
    $relative = $file.FullName.Substring($vendor.Length).TrimStart('\')
    if ($file.Extension -in @('.o', '.obj', '.pyc', '.nup', '.nsp', '.xci', '.nca', '.sav') -or
        $relative -match '(^|[\\/])romfs([\\/]|$)|(^|[\\/])exefs([\\/]|$)|(^|[\\/])__pycache__([\\/]|$)|_code\.dll$|_data([\\/]|$)') { continue }
    if (($file.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { throw "Refusing a linked vendor file: $($file.FullName)" }
    $target = Join-Path (Join-Path $stage 'vendor\SwitchRecomp') $relative
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target)) | Out-Null
    Copy-Item -LiteralPath $file.FullName -Destination $target
  }

  if (Test-Path -LiteralPath $output) { Remove-Item -LiteralPath $output -Force }
  [IO.Compression.ZipFile]::CreateFromDirectory($stage, $output, [IO.Compression.CompressionLevel]::Optimal, $false)
  $hash = (Get-FileHash -LiteralPath $output -Algorithm SHA256).Hash.ToLowerInvariant()
  Set-Content -LiteralPath ($output + '.sha256') -Value ($hash + '  ' + [IO.Path]::GetFileName($output)) -Encoding ascii
  Write-Output "Created source archive without generated game-code objects: $output"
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
