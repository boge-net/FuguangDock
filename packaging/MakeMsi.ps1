# Windows PowerShell 5.1, 64-bit. Builds a per-user MSI with declarative property actions only.
[CmdletBinding()]
param([string]$OutputDirectory = (Join-Path $PSScriptRoot '..\dist'))
$ErrorActionPreference = 'Stop'
$out = (Resolve-Path -LiteralPath $OutputDirectory).Path
$exe = Get-Item -LiteralPath (Join-Path $out 'FuguangDock.exe')
$version = [version]$exe.VersionInfo.FileVersion
$v = $version.ToString(3)
if ($v -ne '2.5.0') { throw 'Update ProductCode and the version check for a new release.' }
$product = '{67163BAD-059C-4ABB-9E97-88EFBF2365DA}'
$upgrade = '{E4EDEB59-C50D-4F55-9BED-790DB1772330}'
$msiName = "FuguangDock-$v-x64.msi"
$stage = [IO.Directory]::CreateDirectory((Join-Path $out ('msi-' + [guid]::NewGuid().ToString('N')))).FullName
$cabPath = Join-Path $stage 'Files.cab'
$msi = Join-Path $stage $msiName
Push-Location -LiteralPath $out
try {
    & "$env:WINDIR\System32\makecab.exe" /V0 /D CompressionType=MSZIP FuguangDock.exe $cabPath | Out-Null
    if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $cabPath)) { throw 'makecab failed' }
} finally { Pop-Location }

$installer = New-Object -ComObject WindowsInstaller.Installer
$db = $installer.OpenDatabase($msi, 3)
function Invoke-MsiStatement([string]$Query, $Record = $null) {
    $view = $db.OpenView($Query.Replace('~',[char]96))
    try {
        if ($null -eq $Record) { $view.Execute() } else { $view.Execute($Record) }
    } catch { throw "MSI query failed $Query $($_.Exception.Message)" }
    finally { $view.Close(); [void][Runtime.InteropServices.Marshal]::ReleaseComObject($view) }
}
function New-MsiTable([string]$Name, [string]$Columns, [string]$Keys) {
    Invoke-MsiStatement "CREATE TABLE ~$Name~ ($Columns PRIMARY KEY $Keys)"
}
function Add-MsiRow([string]$Table, [string]$Columns, [string]$Values) {
    $fields = ($Columns.Split(',') | ForEach-Object { '~' + $_ + '~' }) -join ','
    Invoke-MsiStatement "INSERT INTO ~$Table~ ($fields) VALUES ($Values)"
}

New-MsiTable Property '~Property~ CHAR(72) NOT NULL, ~Value~ CHAR(0) NOT NULL LOCALIZABLE' '~Property~'
$props = [ordered]@{
    ProductName='FuguangDock'; Manufacturer='FuguangDock contributors'; ProductVersion=$v
    ProductCode=$product; ProductLanguage='1033'; UpgradeCode=$upgrade
    ARPNOMODIFY='1'; ARPPRODUCTICON='Dock.ico'; SecureCustomProperties='PREVIOUSVERSIONS;NEWERVERSION;INSTALLDIR'
}
foreach($item in $props.GetEnumerator()) {
    Add-MsiRow Property 'Property,Value' "'$($item.Key)','$($item.Value)'"
}

New-MsiTable Directory '~Directory~ CHAR(72) NOT NULL, ~Directory_Parent~ CHAR(72), ~DefaultDir~ CHAR(255) NOT NULL LOCALIZABLE' '~Directory~'
Add-MsiRow Directory 'Directory,DefaultDir' "'TARGETDIR','SourceDir'"
Add-MsiRow Directory 'Directory,Directory_Parent,DefaultDir' "'LocalAppDataFolder','TARGETDIR','.'"
Add-MsiRow Directory 'Directory,Directory_Parent,DefaultDir' "'Programs','LocalAppDataFolder','Programs'"
Add-MsiRow Directory 'Directory,Directory_Parent,DefaultDir' "'INSTALLDIR','Programs','FGDOCK|FuguangDock'"
Add-MsiRow Directory 'Directory,Directory_Parent,DefaultDir' "'ProgramMenuFolder','TARGETDIR','.'"

New-MsiTable Component '~Component~ CHAR(72) NOT NULL, ~ComponentId~ CHAR(38), ~Directory_~ CHAR(72) NOT NULL, ~Attributes~ SHORT NOT NULL, ~Condition~ CHAR(255), ~KeyPath~ CHAR(72)' '~Component~'
Add-MsiRow Component 'Component,ComponentId,Directory_,Attributes,KeyPath' "'Dock','{5C059A22-6292-413F-BC7A-733755F46464}','INSTALLDIR',260,'UserComponent'"
New-MsiTable Registry '~Registry~ CHAR(72) NOT NULL, ~Root~ SHORT NOT NULL, ~Key~ CHAR(255) NOT NULL LOCALIZABLE, ~Name~ CHAR(255) LOCALIZABLE, ~Value~ CHAR(0) LOCALIZABLE, ~Component_~ CHAR(72) NOT NULL' '~Registry~'
Add-MsiRow Registry 'Registry,Root,Key,Name,Value,Component_' "'UserComponent',1,'Software\FuguangDock','InstallDir','[INSTALLDIR]','Dock'"
New-MsiTable File '~File~ CHAR(72) NOT NULL, ~Component_~ CHAR(72) NOT NULL, ~FileName~ CHAR(255) NOT NULL LOCALIZABLE, ~FileSize~ LONG NOT NULL, ~Version~ CHAR(72), ~Language~ CHAR(20), ~Attributes~ SHORT, ~Sequence~ SHORT NOT NULL' '~File~'
Add-MsiRow File 'File,Component_,FileName,FileSize,Version,Attributes,Sequence' "'FuguangDock.exe','Dock','FGDOCK.EXE|FuguangDock.exe',$($exe.Length),'$version',16384,1"
New-MsiTable Media '~DiskId~ SHORT NOT NULL, ~LastSequence~ SHORT NOT NULL, ~DiskPrompt~ CHAR(64) LOCALIZABLE, ~Cabinet~ CHAR(255), ~VolumeLabel~ CHAR(32), ~Source~ CHAR(72)' '~DiskId~'
Add-MsiRow Media 'DiskId,LastSequence,Cabinet' "1,1,'#Files.cab'"
New-MsiTable Feature '~Feature~ CHAR(38) NOT NULL, ~Feature_Parent~ CHAR(38), ~Title~ CHAR(64) LOCALIZABLE, ~Description~ CHAR(255) LOCALIZABLE, ~Display~ SHORT, ~Level~ SHORT NOT NULL, ~Directory_~ CHAR(72), ~Attributes~ SHORT NOT NULL' '~Feature~'
Add-MsiRow Feature 'Feature,Title,Display,Level,Directory_,Attributes' "'Main','FuguangDock',1,1,'INSTALLDIR',8"
New-MsiTable FeatureComponents '~Feature_~ CHAR(38) NOT NULL, ~Component_~ CHAR(72) NOT NULL' '~Feature_~,~Component_~'
Add-MsiRow FeatureComponents 'Feature_,Component_' "'Main','Dock'"
New-MsiTable Shortcut '~Shortcut~ CHAR(72) NOT NULL, ~Directory_~ CHAR(72) NOT NULL, ~Name~ CHAR(128) NOT NULL LOCALIZABLE, ~Component_~ CHAR(72) NOT NULL, ~Target~ CHAR(72) NOT NULL, ~Arguments~ CHAR(255), ~Description~ CHAR(255) LOCALIZABLE, ~Hotkey~ SHORT, ~Icon_~ CHAR(72), ~IconIndex~ SHORT, ~ShowCmd~ SHORT, ~WkDir~ CHAR(72)' '~Shortcut~'
Add-MsiRow Shortcut 'Shortcut,Directory_,Name,Component_,Target,Description,ShowCmd,WkDir' "'Launch','ProgramMenuFolder','FGDOCK|FuguangDock','Dock','[#FuguangDock.exe]','FuguangDock',1,'INSTALLDIR'"
New-MsiTable Upgrade '~UpgradeCode~ CHAR(38) NOT NULL, ~VersionMin~ CHAR(20), ~VersionMax~ CHAR(20), ~Language~ CHAR(255), ~Attributes~ LONG NOT NULL, ~Remove~ CHAR(255), ~ActionProperty~ CHAR(72) NOT NULL' '~UpgradeCode~,~VersionMin~,~VersionMax~,~Language~,~Attributes~'
Add-MsiRow Upgrade 'UpgradeCode,VersionMax,Attributes,ActionProperty' "'$upgrade','$v',0,'PREVIOUSVERSIONS'"
Add-MsiRow Upgrade 'UpgradeCode,VersionMin,Attributes,ActionProperty' "'$upgrade','$v',2,'NEWERVERSION'"
New-MsiTable LaunchCondition '~Condition~ CHAR(255) NOT NULL, ~Description~ CHAR(255) NOT NULL LOCALIZABLE' '~Condition~'
Add-MsiRow LaunchCondition 'Condition,Description' "'Installed OR NOT NEWERVERSION','A newer version of FuguangDock is installed.'"

# Read before RemoveExistingProducts. An explicit INSTALLDIR takes precedence
# on upgrades. During repair/uninstall the installed location is authoritative.
# AppSearch queries Signature even for a raw registry value. No file signature is needed.
New-MsiTable Signature '~Signature~ CHAR(72) NOT NULL, ~FileName~ CHAR(255) NOT NULL LOCALIZABLE, ~MinVersion~ CHAR(20), ~MaxVersion~ CHAR(20), ~MinSize~ LONG, ~MaxSize~ LONG, ~MinDate~ LONG, ~MaxDate~ LONG, ~Languages~ CHAR(255)' '~Signature~'
New-MsiTable AppSearch '~Property~ CHAR(72) NOT NULL, ~Signature_~ CHAR(72) NOT NULL' '~Property~,~Signature_~'
New-MsiTable RegLocator '~Signature_~ CHAR(72) NOT NULL, ~Root~ SHORT NOT NULL, ~Key~ CHAR(255) NOT NULL, ~Name~ CHAR(255), ~Type~ SHORT' '~Signature_~'
Add-MsiRow RegLocator 'Signature_,Root,Key,Name,Type' "'DockPath',1,'Software\FuguangDock','InstallDir',18"
Add-MsiRow AppSearch 'Property,Signature_' "'PREVIOUSDIRECTORY','DockPath'"
New-MsiTable CustomAction '~Action~ CHAR(72) NOT NULL, ~Type~ SHORT NOT NULL, ~Source~ CHAR(72), ~Target~ CHAR(255)' '~Action~'
Add-MsiRow CustomAction 'Action,Type,Source,Target' "'UsePreviousLocation',51,'INSTALLDIR','[PREVIOUSDIRECTORY]'"
Add-MsiRow CustomAction 'Action,Type,Source,Target' "'RecordLocation',51,'ARPINSTALLLOCATION','[INSTALLDIR]'"

$install = [ordered]@{
    FindRelatedProducts=25; AppSearch=50; LaunchConditions=100; CostInitialize=800; FileCost=900; CostFinalize=1000
    RecordLocation=1100; InstallValidate=1400; InstallInitialize=1500; RemoveExistingProducts=1520; ProcessComponents=1600
    UnpublishFeatures=1800; RemoveShortcuts=3200; RemoveRegistryValues=3300; RemoveFiles=3500
    RemoveFolders=3600; CreateFolders=3700; InstallFiles=4000; CreateShortcuts=4500
    WriteRegistryValues=5000; RegisterUser=6000; RegisterProduct=6100; PublishFeatures=6300
    PublishProduct=6400; InstallFinalize=6600
}
$admin = [ordered]@{
    CostInitialize=800; FileCost=900; CostFinalize=1000; InstallValidate=1400; InstallInitialize=1500
    InstallAdminPackage=3900; InstallFiles=4000; InstallFinalize=6600
}
foreach ($table in 'InstallExecuteSequence','AdminExecuteSequence') {
    New-MsiTable $table '~Action~ CHAR(72) NOT NULL, ~Condition~ CHAR(255), ~Sequence~ SHORT' '~Action~'
    $seq = if ($table -eq 'InstallExecuteSequence') { $install } else { $admin }
    foreach ($item in $seq.GetEnumerator()) {
        Add-MsiRow $table 'Action,Sequence' "'$($item.Key)',$($item.Value)"
    }
}
Add-MsiRow InstallExecuteSequence 'Action,Condition,Sequence' "'UsePreviousLocation','PREVIOUSDIRECTORY AND (Installed OR (PREVIOUSVERSIONS AND NOT INSTALLDIR))',90"
New-MsiTable Icon '~Name~ CHAR(72) NOT NULL, ~Data~ OBJECT NOT NULL' '~Name~'
function Add-MsiStream([string]$Table,[string]$Name,[string]$File) {
    $row = $installer.CreateRecord(2)
    $row.StringData(1) = $Name
    $row.SetStream(2, $File)
    Invoke-MsiStatement "INSERT INTO ~$Table~ (~Name~,~Data~) VALUES (?,?)" $row
    [void][Runtime.InteropServices.Marshal]::ReleaseComObject($row)
}
Add-MsiStream '_Streams' 'Files.cab' $cabPath
Add-MsiStream 'Icon' 'Dock.ico' (Resolve-Path "$PSScriptRoot\..\assets\FuguangDock.ico").Path

$info = $db.SummaryInformation(20)
$info.Property(1) = 1252
$info.Property(2) = 'Installation Database'
$info.Property(3) = 'FuguangDock'
$info.Property(4) = 'FuguangDock contributors'
$info.Property(7) = 'x64;1033'
$info.Property(9) = [guid]::NewGuid().ToString('B').ToUpperInvariant()
$info.Property(14) = 500
$info.Property(15) = 10
$info.Property(18) = 'FuguangDock'
$info.Persist()
$db.Commit()
foreach ($obj in $info,$db,$installer) { [void][Runtime.InteropServices.Marshal]::ReleaseComObject($obj) }
Copy-Item -LiteralPath $msi -Destination (Join-Path $out $msiName) -Force
Remove-Item -LiteralPath $cabPath,$msi
[IO.Directory]::Delete($stage, $false)
Write-Host "Built $msiName"
