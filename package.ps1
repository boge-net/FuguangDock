# Use Windows PowerShell 5.1 (x64). No downloads or third-party modules are needed.
[CmdletBinding()]
param([string]$OutputDirectory=(Join-Path $PSScriptRoot 'dist'))
$ErrorActionPreference='Stop'
$out=[IO.Directory]::CreateDirectory($OutputDirectory).FullName
$checks=[IO.Directory]::CreateDirectory((Join-Path $out 'checks')).FullName
& "$PSScriptRoot\build.cmd" $out
if ($LASTEXITCODE -ne 0) { throw 'App compilation failed' }
function Invoke-VisualCheck([string]$File, [string]$Switch) {
    $p=Start-Process -FilePath (Join-Path $out $File) -WorkingDirectory $checks -WindowStyle Hidden -ArgumentList $Switch -PassThru -Wait
    if ($p.ExitCode -ne 0) { throw "Check failed for $File. Inspect $checks." }
}
Invoke-VisualCheck 'FuguangDock.exe' '/self-test'
if (!(Test-Path -LiteralPath "$checks\dock-test.txt")) { throw 'No smoke test report' }
Get-Content -LiteralPath "$checks\dock-test.txt" -Encoding UTF8
& "$PSScriptRoot\packaging\MakeMsi.ps1" -OutputDirectory $out
& "$PSScriptRoot\packaging\Setup.cmd" $out
if ($LASTEXITCODE -ne 0) { throw 'Setup compilation failed' }
Invoke-VisualCheck 'FuguangDock-Setup-2.3.0-x64.exe' '/preview'
$files=@('FuguangDock-Setup-2.3.0-x64.exe','FuguangDock-2.3.0-x64.msi','FuguangDock.exe')
$lines=foreach ($file in $files) {
    $hash=(Get-FileHash -LiteralPath (Join-Path $out $file) -Algorithm SHA256).Hash.ToLowerInvariant()
    $hash+'  '+$file
}
[IO.File]::WriteAllLines((Join-Path $out 'SHA256SUMS.txt'),[string[]]$lines,[Text.Encoding]::ASCII)
Write-Host "Verified releases in $out"
