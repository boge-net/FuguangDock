@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "fx=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%fx%\csc.exe" exit /b 2
set "out=%~1"
if not defined out set "out=%~dp0dist"
if not exist "%out%" mkdir "%out%"
"%fx%\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /out:"%out%\Apply.exe" ^
  /r:System.Windows.Forms.dll /r:Microsoft.CSharp.dll /win32manifest:src\FuguangDock.manifest ^
  /win32icon:assets\FuguangDock.ico packaging\Apply.cs src\UpdateFiles.cs src\InstallPaths.cs
if errorlevel 1 exit /b 3
"%fx%\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /out:"%out%\FuguangDock.exe" ^
  /r:System.Net.Http.dll /r:System.Runtime.Serialization.dll ^
  /resource:"%out%\Apply.exe",Apply.exe /resource:src\UpdateWindow.xaml,UpdateWindow.xaml ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xaml.dll /r:Microsoft.CSharp.dll ^
  /r:"%fx%\WPF\PresentationCore.dll" /r:"%fx%\WPF\PresentationFramework.dll" /r:"%fx%\WPF\WindowsBase.dll" ^
  /win32manifest:src\FuguangDock.manifest /win32icon:assets\FuguangDock.ico ^
  /resource:assets\Polar.png,Wallpapers.Polar.png /resource:assets\Dusk.png,Wallpapers.Dusk.png ^
  /resource:assets\CloudSea.png,Wallpapers.CloudSea.png /resource:assets\Jade.png,Wallpapers.Jade.png ^
  /resource:assets\Orbit.png,Wallpapers.Orbit.png src\*.cs tests\Smoke.cs tests\UpdateSmoke.cs
if errorlevel 1 exit /b 3
echo Built "%out%\FuguangDock.exe"
popd
exit /b 0
