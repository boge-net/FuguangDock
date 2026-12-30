# Run only on a clean per-user installation target. Never remove an existing install.
[CmdletBinding()]
param([string]$OutputDirectory=(Join-Path $PSScriptRoot '..\dist'), [string]$LogDirectory=$env:TEMP)
$ErrorActionPreference='Stop'
$msi=(Resolve-Path -LiteralPath (Join-Path $OutputDirectory 'FuguangDock-2.2.0-x64.msi')).Path
$expected=(Get-FileHash -LiteralPath (Join-Path $OutputDirectory 'FuguangDock.exe')).Hash
$product='{0F10054C-7BC2-456D-B76A-757A09F50F64}'
$upgrade='{E4EDEB59-C50D-4F55-9BED-790DB1772330}'
$target=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Programs\FuguangDock'
$app=Join-Path $target 'FuguangDock.exe'
$shortcut=Join-Path ([Environment]::GetFolderPath('Programs')) 'FuguangDock.lnk'
$marker='HKCU:\Software\FuguangDock'
$wi=New-Object -ComObject WindowsInstaller.Installer
$related=@($wi.RelatedProducts($upgrade) | Where-Object { $null -ne $_ })
if ($wi.ProductState($product) -ne -1 -or $related.Length -ne 0) { throw 'A related product is installed.' }
foreach ($check in $target,$shortcut,$marker) {
    if (Test-Path -LiteralPath $check) { throw 'Installation target already in use. Test stopped.' }
}
$logBase=Join-Path (Resolve-Path -LiteralPath $LogDirectory).Path ('FuguangDock-test-'+[guid]::NewGuid().ToString('N'))
function Invoke-TestInstaller([string]$Arguments, [string]$Phase) {
    $arg=$Arguments+' /qn /norestart /L*v "'+$logBase+'-'+$Phase+'.log"'
    $p=Start-Process -FilePath "$env:windir\System32\msiexec.exe" -ArgumentList $arg -PassThru -Wait -WindowStyle Hidden
    if($p.ExitCode -ne 0){ throw "MSI $Phase failed with code $($p.ExitCode). See $logBase-$Phase.log" }
}
try {
    Invoke-TestInstaller ('/i "'+$msi+'"') 'install'
    if ($wi.ProductState($product) -ne 5) { throw 'Windows Installer did not register the product.' }
    if ((Get-FileHash -LiteralPath $app).Hash -ne $expected) { throw 'Installed file mismatch.' }
    if (!(Test-Path -LiteralPath $shortcut)) { throw 'No Start Menu shortcut.' }
    $ws=New-Object -ComObject WScript.Shell
    if ($ws.CreateShortcut($shortcut).TargetPath -ne $app) { throw 'Start Menu shortcut target mismatch.' }
    if ((Get-ItemPropertyValue -LiteralPath $marker -Name InstallDir).TrimEnd('\') -ne $target) { throw 'Wrong InstallDir.' }
    Write-Host 'PASS install, registration, SHA-256 and Start Menu shortcut'
} finally {
    if ($wi.ProductState($product) -eq 5) { Invoke-TestInstaller ('/x '+$product) 'remove' }
}
if ($wi.ProductState($product) -ne -1) { throw 'Product not unregistered.' }
foreach ($check in $app,$shortcut,$marker) {
    if (Test-Path -LiteralPath $check) { throw 'Uninstall left managed items.' }
}
Write-Host 'PASS uninstall'
