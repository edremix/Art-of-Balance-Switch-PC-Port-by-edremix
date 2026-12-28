param(
  [Parameter(Mandatory = $true)][string]$NupPath,
  [Parameter(Mandatory = $true)][string]$Python
)

$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath($PSScriptRoot)
$nup = [IO.Path]::GetFullPath($NupPath)
$pythonPath = [IO.Path]::GetFullPath($Python)
foreach ($path in @($nup, $pythonPath)) { if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "Required input not found: $path" } }
$tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$stage = Join-Path $tempRoot ('aob-import-test-' + [Guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($stage) | Out-Null
try {
  $importer = Join-Path $root 'vendor\SwitchRecomp\nup_import.py'
  $previousBytecodeSetting = $env:PYTHONDONTWRITEBYTECODE
  $env:PYTHONDONTWRITEBYTECODE = '1'
  try { & $pythonPath $importer $nup $stage }
  finally { $env:PYTHONDONTWRITEBYTECODE = $previousBytecodeSetting }
  if ($LASTEXITCODE -ne 0) { throw 'NUP validation/import failed.' }
  if (-not (Test-Path -LiteralPath (Join-Path $stage 'exefs\main') -PathType Leaf) -or
      -not (Test-Path -LiteralPath (Join-Path $stage 'romfs') -PathType Container)) {
    throw 'Imported output did not contain ExeFS/main and RomFS.'
  }

  $launcher = Join-Path $stage 'AobRecompLauncher.exe'
  & (Join-Path $root 'Build-RecompLauncher.ps1') -OutputPath $launcher
  if ($LASTEXITCODE -ne 0) { throw 'Could not compile the launcher source for folder-input tests.' }
  $assembly = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($launcher))
  $type = $assembly.GetType('AobRecompLauncher', $true)
  $method = $type.GetMethod('TryResolveExtractedGameFolder', [Reflection.BindingFlags]'NonPublic,Static')
  $data = Join-Path $stage 'folder-test-data'
  [IO.Directory]::CreateDirectory($data) | Out-Null
  $tests = @(
    [pscustomobject]@{ Name = 'combined parent'; Path = $stage; Romfs = $null },
    [pscustomobject]@{ Name = 'select ExeFS directly'; Path = (Join-Path $stage 'exefs'); Romfs = $null },
    [pscustomobject]@{ Name = 'select RomFS directly'; Path = (Join-Path $stage 'romfs'); Romfs = $null },
    [pscustomobject]@{ Name = 'separate ExeFS and RomFS'; Path = (Join-Path $stage 'exefs'); Romfs = (Join-Path $stage 'romfs') }
  )
  foreach ($test in $tests) {
    $args = [object[]]@([string]$test.Path, [string]$test.Romfs, [string]$data, [string]$null)
    $ok = $method.Invoke($null, $args)
    if (-not $ok) { throw "Folder input failed: $($test.Name)" }
    Write-Output "PASS: $($test.Name) -> $($args[3])"
  }
} finally {
  $resolvedStage = [IO.Path]::GetFullPath($stage)
  if ([IO.Path]::GetDirectoryName($resolvedStage).TrimEnd('\') -ne $tempRoot.TrimEnd('\') -or
      -not [IO.Path]::GetFileName($resolvedStage).StartsWith('aob-import-test-', [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Refusing to remove an unexpected test staging folder.'
  }
  if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
}
