# Run only on a clean per-user installation target. Never remove an existing install.
[CmdletBinding()]
param([string]$OutputDirectory=(Join-Path $PSScriptRoot '..\dist'), [string]$LogDirectory=$env:TEMP)
$ErrorActionPreference='Stop'
# The default contains tests\..\dist. Shell links store the resolved target.
$OutputDirectory=(Resolve-Path -LiteralPath $OutputDirectory).Path
$msi=(Resolve-Path -LiteralPath (Join-Path $OutputDirectory 'FuguangDock-2.5.0-x64.msi')).Path
$expected=(Get-FileHash -LiteralPath (Join-Path $OutputDirectory 'FuguangDock.exe')).Hash
$product='{67163BAD-059C-4ABB-9E97-88EFBF2365DA}'
$upgrade='{E4EDEB59-C50D-4F55-9BED-790DB1772330}'
$default=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Programs\FuguangDock'
$custom=Join-Path $OutputDirectory ('App Folder '+[char]0x6d6e+[char]0x5149+[char]0x575e+' '+[char]0x0915+' '+[guid]::NewGuid().ToString('N').Substring(0,8))
$shortcut=Join-Path ([Environment]::GetFolderPath('Programs')) 'FuguangDock.lnk'
$marker='HKCU:\Software\FuguangDock'
$wi=New-Object -ComObject WindowsInstaller.Installer
$related=@($wi.RelatedProducts($upgrade) | Where-Object { $null -ne $_ })
if ($wi.ProductState($product) -ne -1 -or $related.Length -ne 0) { throw 'A related product is installed.' }
foreach ($check in $default,$custom,$shortcut,$marker) {
    if (Test-Path -LiteralPath $check) { throw 'Installation target already in use. Test stopped.' }
}
$logBase=Join-Path (Resolve-Path -LiteralPath $LogDirectory).Path ('FuguangDock-test-'+[guid]::NewGuid().ToString('N'))
function Invoke-TestInstaller([string]$Arguments, [string]$Phase) {
    $arg=$Arguments+' /qn /norestart /L*v "'+$logBase+'-'+$Phase+'.log"'
    $p=Start-Process -FilePath "$env:windir\System32\msiexec.exe" -ArgumentList $arg -PassThru -Wait -WindowStyle Hidden
    if($p.ExitCode -ne 0){ throw "MSI $Phase failed with code $($p.ExitCode). See $logBase-$Phase.log" }
}
$flags=[Reflection.BindingFlags]'NonPublic,Static'
$setup=[Reflection.Assembly]::LoadFile((Resolve-Path -LiteralPath "$OutputDirectory\FuguangDock-Setup-2.5.0-x64.exe").Path).GetType('Setup')
$paths=[Reflection.Assembly]::LoadFile((Resolve-Path -LiteralPath "$OutputDirectory\Apply.exe").Path).GetType('InstallPaths')
$links=$setup.Assembly.GetType('DockShortcut')
$readLink=$links.GetMethod('Target',$flags)
$saveLink=$links.GetMethod('Save',$flags)
$normalize=$paths.GetMethod('Normalize',$flags)
if($normalize.Invoke($null,[object[]]@([string]($custom+'\'))) -ne $custom){throw 'Path normalization failed'}
foreach ($invalid in 'C:\','.\Portable','\\server\share','C:\App\..\Dock','C:\NUL','C:\App" MODE=other','C:\App.'){
    try {
        [void]$normalize.Invoke($null,[object[]]@([string]$invalid))
        throw "Unexpectedly accepted $invalid"
    }catch [System.Management.Automation.MethodInvocationException]{
        if($_.Exception.GetBaseException() -isnot [IO.InvalidDataException]){throw}
    }
}
$portable=Join-Path $OutputDirectory 'FuguangDock.exe'
try{
    $setup.GetMethod('Validate',$flags).Invoke($null,[object[]]@([string]$OutputDirectory,$null))
    throw 'Existing portable file was not protected'
}catch [System.Management.Automation.MethodInvocationException]{
    if($_.Exception.GetBaseException() -isnot [IO.IOException]){throw}
}
if((Get-FileHash -LiteralPath $portable).Hash -ne $expected){throw 'Portable application changed'}
Write-Host 'PASS path checks and duplicate file protection'
foreach($target in $default,$custom){
    $app=Join-Path $target 'FuguangDock.exe'
    $phase=if($target -eq $default){'default'}else{'custom'}
    try {
        if($target -eq $default){
            Invoke-TestInstaller ('/i "'+$msi+'"') 'install'
        }else{
            # Run the same preflight and embedded package as the interactive wizard.
            $setup.GetMethod('Validate',$flags).Invoke($null,[object[]]@([string]$target,$null))
            $result=$setup.GetMethod('InstallPackage',$flags).Invoke($null,[object[]]@([string]$target))
            if($result -ne 0){throw "Setup failed with code $result"}
            if(Test-Path -LiteralPath (Join-Path $default 'FuguangDock.exe')){throw 'Duplicate installation.'}
        }
        if ($wi.ProductState($product) -ne 5) { throw 'Windows Installer did not register the product.' }
        if ((Get-FileHash -LiteralPath $app).Hash -ne $expected) { throw 'Installed file mismatch.' }
        if (!(Test-Path -LiteralPath $shortcut)) { throw 'No Start Menu shortcut.' }
        $actual=$readLink.Invoke($null,[object[]]@([string]$shortcut))
        if ($actual -ne $app) { throw "Start Menu shortcut target mismatch. Expected [$app], found [$actual]." }
        if (!$setup.GetMethod('MatchLink',$flags).Invoke($null,[object[]]@([string]$shortcut,[string]$target,$null))) { throw 'Setup did not recognize its own shortcut.' }
        if($phase -eq 'custom'){
            # Test a login link outside Startup, including a path not representable in CP936 or CP1252.
            $mock=$logBase+'-'+[char]0x6d6e+[char]0x0915+'.lnk'
            if(Test-Path -LiteralPath $mock){throw 'Test link already exists.'}
            try{
                if(!$saveLink.Invoke($null,[object[]]@([string]$mock,$null,[string]$portable))){throw 'Test link not created.'}
                if($saveLink.Invoke($null,[object[]]@([string]$mock,[string]$app,[string]$portable))){throw 'Unrelated link modified.'}
                if(!$saveLink.Invoke($null,[object[]]@([string]$mock,[string]$portable,[string]$app))){throw 'Test link migration failed.'}
                if($readLink.Invoke($null,[object[]]@([string]$mock)) -ne $app){throw 'Login shortcut target mismatch.'}
            }finally{
                if(Test-Path -LiteralPath $mock){[IO.File]::Delete($mock)}
            }
        }
        if ((Get-ItemPropertyValue -LiteralPath $marker -Name InstallDir).TrimEnd('\') -ne $target) { throw 'Wrong InstallDir.' }
        if ($wi.ProductInfo($product,'InstallLocation').TrimEnd('\') -ne $target) { throw 'Wrong MSI location.' }
        if (!$paths.GetMethod('Installed',$flags).Invoke($null,[object[]]@([string]$app))) { throw 'Updater missed MSI install.' }
        if ($paths.GetMethod('Installed',$flags).Invoke($null,[object[]]@([string]$portable))) { throw 'Portable misidentified.' }
        Write-Host "PASS $phase install, registration, SHA-256, shortcut and update routing"
    } finally {
        if ($wi.ProductState($product) -eq 5) { Invoke-TestInstaller ('/x '+$product) ('remove-'+$phase) }
    }
    if ($wi.ProductState($product) -ne -1) { throw 'Product not unregistered.' }
    foreach ($check in $app,$shortcut,$marker) {
        if (Test-Path -LiteralPath $check) { throw 'Uninstall left managed items.' }
    }
    Write-Host "PASS $phase uninstall"
}
