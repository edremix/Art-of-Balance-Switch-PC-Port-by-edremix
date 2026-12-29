param(
  [Parameter(Mandatory = $true)][string]$SourcePath,
  [Parameter(Mandatory = $true)][string]$DestinationPath
)

$ErrorActionPreference = 'Stop'
$source = [IO.Path]::GetFullPath($SourcePath).TrimEnd('\')
$destination = [IO.Path]::GetFullPath($DestinationPath).TrimEnd('\')
if (-not (Test-Path -LiteralPath $source -PathType Container)) { throw "SwitchRecomp source folder not found: $source" }
if ($destination.StartsWith($source + '\', [StringComparison]::OrdinalIgnoreCase)) { throw 'Destination must be outside the source tree.' }
[IO.Directory]::CreateDirectory($destination) | Out-Null

$files = Get-ChildItem -LiteralPath $source -File -Recurse -Force
$copied = 0
$skippedBuildOutput = 0
foreach ($file in $files) {
  $relative = $file.FullName.Substring($source.Length).TrimStart('\')
  $segments = $relative -split '[\\/]'
  if ($segments -match '^(?i:exefs|romfs|[^\\/]+_data)$' -or
      $file.Name -match '(?i)_code\.dll$' -or
      $file.Extension -match '(?i)^\.(nup|nsp|xci|nca|nro|sav)$') {
    throw "Refusing to package game-specific files from SwitchRecomp: $relative"
  }
  if ($segments -match '^(?i:__pycache__)$') {
    $skippedBuildOutput++
    continue
  }
  if ($file.Extension -match '(?i)^\.(exe|dll|pyc|pyo|o|obj|a|lib)$' -or $file.Name -match '(?i)^t\d+\.c$') {
    $skippedBuildOutput++
    continue
  }
  if ($relative -match '^(?i:bin[/\\]runtime_win64_win32\.exe)$') {
    $skippedBuildOutput++
    continue
  }
  $target = Join-Path $destination $relative
  [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target)) | Out-Null
  Copy-Item -LiteralPath $file.FullName -Destination $target -Force
  $copied++
}
Write-Output "Copied $copied SwitchRecomp source/tool files; excluded $skippedBuildOutput generated compiler outputs."
