@echo off
setlocal
pushd "%~dp0.." || exit /b 1
set "out=%~1"
if not defined out set "out=%CD%\dist"
set "fx=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
"%fx%\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /out:"%out%\FuguangDock-Setup-2.5.0-x64.exe" ^
  /r:System.dll /r:System.Core.dll /r:System.Xaml.dll /r:Microsoft.CSharp.dll ^
  /r:"%fx%\WPF\PresentationCore.dll" /r:"%fx%\WPF\PresentationFramework.dll" /r:"%fx%\WPF\WindowsBase.dll" ^
  /win32manifest:src\FuguangDock.manifest /win32icon:assets\FuguangDock.ico ^
  /resource:assets\Polar.png,Polar.png /resource:packaging\Setup.xaml,Setup.xaml ^
  /resource:"%out%\FuguangDock-2.5.0-x64.msi",FuguangDock.msi packaging\Setup.cs packaging\FolderPicker.cs src\InstallPaths.cs src\DockShortcut.cs
if errorlevel 1 exit /b 3
popd
exit /b 0
