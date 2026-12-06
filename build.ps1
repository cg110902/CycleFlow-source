$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw 'Building from source requires the official .NET 10 SDK. The provided release EXE does not require an SDK.'
}
$sdks = dotnet --list-sdks
if (-not ($sdks -match '^10\.')) { throw 'Install the official .NET 10 SDK before building.' }
$out = Join-Path $PSScriptRoot 'release'
New-Item -ItemType Directory -Force $out | Out-Null
dotnet publish CycleFlow.csproj -c Release -r win-x64 --self-contained true -o $out
if ($LASTEXITCODE -ne 0) { throw 'Windows publish failed.' }
$vendorOut = Join-Path $env:TEMP ('CycleKey-driver-' + [guid]::NewGuid().ToString('N'))
try {
    Expand-Archive -LiteralPath 'vendor\Interception.zip' -DestinationPath $vendorOut
    New-Item -ItemType Directory -Force (Join-Path $out 'Drivers') | Out-Null
    Copy-Item (Join-Path $vendorOut 'Interception\library\x64\interception.dll') $out -Force
    Copy-Item (Join-Path $vendorOut 'Interception\command line installer\install-interception.exe') (Join-Path $out 'Drivers') -Force
} finally { if (Test-Path $vendorOut) { Remove-Item $vendorOut -Recurse -Force } }
Copy-Item 'docs\*' $out -Recurse -Force
New-Item -ItemType Directory -Force (Join-Path $out 'third-party') | Out-Null
Copy-Item 'vendor\Interception-source.zip' (Join-Path $out 'third-party') -Force
New-Item -ItemType Directory -Force (Join-Path $out 'licenses') | Out-Null
Copy-Item 'LICENSE' (Join-Path $out 'licenses\CycleKey-MIT.txt') -Force
Get-FileHash (Join-Path $out 'CycleFlow.exe') -Algorithm SHA256 | Format-List
Write-Host 'Build complete: release\CycleFlow.exe (self-contained Windows x64)'
