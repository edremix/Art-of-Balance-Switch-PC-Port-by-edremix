param(
  [Parameter(Mandatory = $true)][string]$Compiler,
  [string]$GccToolchain,
  [string]$ArchivePath,
  [string]$OutputPath = (Join-Path $PSScriptRoot 'artifacts\opus\libopus.a')
)

$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath($PSScriptRoot)
$compilerPath = [IO.Path]::GetFullPath($Compiler)
$output = [IO.Path]::GetFullPath($OutputPath)
if (-not (Test-Path -LiteralPath $compilerPath -PathType Leaf)) { throw "Compiler was not found: $compilerPath" }
$cmake = Get-Command cmake -ErrorAction Stop
$ninja = Get-Command ninja -ErrorAction Stop
$version = '1.5.2'
$expectedHash = '65c1d2f78b9f2fb20082c38cbe47c951ad5839345876e46941612ee87f9a7ce1'
$url = 'https://downloads.xiph.org/releases/opus/opus-1.5.2.tar.gz'
$tempRoot = Join-Path ([IO.Path]::GetTempPath()) ('aob-opus-' + [Guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($tempRoot) | Out-Null
try {
  if ([string]::IsNullOrWhiteSpace($ArchivePath)) {
    $archive = Join-Path $tempRoot "opus-$version.tar.gz"
    Invoke-WebRequest -Uri $url -OutFile $archive
  } else {
    $archive = [IO.Path]::GetFullPath($ArchivePath)
  }
  if (-not (Test-Path -LiteralPath $archive -PathType Leaf)) { throw "Opus source archive was not found: $archive" }
  $hash = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant()
  if ($hash -ne $expectedHash) { throw "Opus source archive SHA-256 mismatch: expected $expectedHash, got $hash" }
  $sourceRoot = Join-Path $tempRoot 'source'
  [IO.Directory]::CreateDirectory($sourceRoot) | Out-Null
  & tar.exe -xzf $archive -C $sourceRoot
  if ($LASTEXITCODE -ne 0) { throw "Extracting Opus source failed with exit code $LASTEXITCODE" }
  $source = Join-Path $sourceRoot "opus-$version"
  if (-not (Test-Path -LiteralPath (Join-Path $source 'CMakeLists.txt') -PathType Leaf)) { throw 'The verified Opus archive has an unexpected layout.' }
  $build = Join-Path $tempRoot 'build'
  $toolchainArgs = @()
  if (-not [string]::IsNullOrWhiteSpace($GccToolchain)) {
    $gccRoot = [IO.Path]::GetFullPath($GccToolchain)
    $sysroot = Join-Path $gccRoot 'x86_64-w64-mingw32\sysroot'
    $versionRoot = Join-Path $gccRoot 'lib\gcc\x86_64-w64-mingw32'
    $gccVersion = Get-ChildItem -LiteralPath $versionRoot -Directory | Sort-Object Name | Select-Object -Last 1
    if (-not $gccVersion -or -not (Test-Path -LiteralPath (Join-Path $sysroot 'usr\include'))) { throw 'The MinGW GCC toolchain is incomplete.' }
    $gccVersionPath = $gccVersion.FullName
    $toolchainArgs = @('-DCMAKE_C_COMPILER_TARGET=x86_64-w64-windows-gnu', "-DCMAKE_C_COMPILER_EXTERNAL_TOOLCHAIN=$gccRoot", "-DCMAKE_SYSROOT=$sysroot", "-DCMAKE_C_FLAGS=-isystem $((Join-Path $sysroot 'usr\include'))", "-DCMAKE_EXE_LINKER_FLAGS=-L$gccVersionPath -L$((Join-Path $sysroot 'usr\lib'))")
  }
  & $cmake.Source -S $source -B $build -G Ninja `
    "-DCMAKE_MAKE_PROGRAM=$($ninja.Source)" `
    "-DCMAKE_C_COMPILER=$compilerPath" `
    '-DCMAKE_SYSTEM_NAME=Windows' '-DCMAKE_SYSTEM_PROCESSOR=x86_64' `
    @toolchainArgs `
    '-DCMAKE_BUILD_TYPE=Release' '-DBUILD_SHARED_LIBS=OFF' `
    '-DOPUS_BUILD_SHARED_LIBRARY=OFF' '-DOPUS_BUILD_TESTING=OFF' '-DOPUS_BUILD_PROGRAMS=OFF' `
    '-DOPUS_DISABLE_INTRINSICS=ON'
  if ($LASTEXITCODE -ne 0) { throw "Configuring Opus failed with exit code $LASTEXITCODE" }
  & $cmake.Source --build $build --config Release --parallel
  if ($LASTEXITCODE -ne 0) { throw "Building Opus failed with exit code $LASTEXITCODE" }
  $library = Get-ChildItem -LiteralPath $build -Recurse -File -Filter libopus.a | Select-Object -First 1
  if (-not $library) { $library = Get-ChildItem -LiteralPath $build -Recurse -File -Filter opus.lib | Select-Object -First 1 }
  if (-not $library) { throw 'CMake did not produce a static Opus archive (libopus.a or opus.lib).' }
  [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($output)) | Out-Null
  Copy-Item -LiteralPath $library.FullName -Destination $output -Force
  Write-Output "Built Opus $version from verified source archive ($hash)."
  Write-Output "Static library: $output"
  Write-Output "Library SHA-256: $((Get-FileHash -LiteralPath $output -Algorithm SHA256).Hash.ToLowerInvariant())"
} finally {
  $resolved = [IO.Path]::GetFullPath($tempRoot)
  $tempBase = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\') + '\'
  if (-not $resolved.StartsWith($tempBase, [StringComparison]::OrdinalIgnoreCase) -or
      -not [IO.Path]::GetFileName($resolved).StartsWith('aob-opus-', [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Refusing to remove an unexpected Opus build directory.'
  }
  if (Test-Path -LiteralPath $tempRoot) { Remove-Item -LiteralPath $tempRoot -Recurse -Force }
}
