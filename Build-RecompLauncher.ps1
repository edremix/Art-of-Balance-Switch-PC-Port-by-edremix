Attempting to perform the InitializeDefaultDrives operation on the 'FileSystem' provider failed.
param(
  [string]$OutputPath = (Join-Path $PSScriptRoot 'AobRecompLauncher.exe')
)

$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
  $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (-not (Test-Path -LiteralPath $compiler)) {
  throw 'The Windows .NET Framework C# compiler (csc.exe) is required to build the portable launcher.'
}

& $compiler /nologo /target:winexe /optimize+ /reference:System.Windows.Forms.dll /reference:System.Drawing.dll "/out:$OutputPath" (Join-Path $PSScriptRoot 'AobRecompLauncher.cs')
if ($LASTEXITCODE -ne 0) { throw "csc.exe failed with exit code $LASTEXITCODE" }
Write-Output "Built $OutputPath"

