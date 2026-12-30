# FuguangDock

[简体中文](README.md) | English

FuguangDock is a Windows desktop dock for pinned and running applications. It supports drag-and-drop, five hover effects, and five built-in wallpapers.

![FuguangDock with the Polar effect](docs/Running.png)

Windows x64 · v2.5.0 · C# / WPF · [MIT License](LICENSE)

## Download and launch

Visit [the latest public release](https://github.com/boge-net/FuguangDock/releases/latest) for downloads. For a local v2.5.0 build, choose one of the files below.

| File | Use |
| --- | --- |
| `FuguangDock-Setup-2.5.0-x64.exe` | Run the wizard to choose an installation folder. |
| `FuguangDock.exe` | Place the portable app in a permanent folder and double-click to run. |
| `FuguangDock-2.5.0-x64.msi` | Windows Installer package for deployment. |
| `SHA256SUMS.txt` | Verify the file hashes for this build. |

The target environment is 64-bit Windows 10 22H2 or Windows 11, with .NET Framework 4.8 and Windows Explorer. This release was tested on Windows 11 x64. The installer defaults to `%LOCALAPPDATA%\Programs\FuguangDock`.

The v2.5.0 installer and application menus are in Chinese. The packages are unsigned. Verify their source and compare the SHA-256 hash with the published checksum before running.

## Installation folder

Enter a writable local folder or click **浏览…** (Browse) to select one. The wizard installs directly into that folder. **恢复默认** restores the default path. For command-line deployment, use `msiexec /i "FuguangDock-2.5.0-x64.msi" INSTALLDIR="D:\Apps\FuguangDock" /qn /norestart`.

To move an older installation, quit the dock and run the newer setup wizard. Change the prefilled folder before upgrading. The Start menu entry and any login shortcut pointing to the old installation follow the move. If that version is already installed, the wizard shows its location. To relocate the same version, disable login startup, quit, uninstall and reinstall. Preferences and pins stay in `%LOCALAPPDATA%\CapeDusk`.

## Check for updates

Starting with **2.4.0**, right-click the dock and choose **检查更新** (Check for updates). When a newer stable GitHub release is available, select **立即更新** (Update now). You can cancel while the package downloads. The dock verifies the download, installs it and restarts. Pins, their order, preferences and login shortcuts are preserved.

The installed edition checks the current executable against the Windows Installer registration. Updates keep the same installation folder, including custom paths supported since v2.5.0. The portable edition keeps its existing path and filename and needs write access to that folder. If the new portable build exits before it confirms startup, the helper attempts to restore the previous build.

**Coming from 2.3.0 or earlier?** Exit the old dock first. Run the new setup wizard or replace the portable executable using its existing filename. Future releases can then be installed through the dock.

## Wallpapers and effects

Press Win+D, right-click the dock at the bottom of the primary screen, and open “切换壁纸” (Switch wallpaper). Each wallpaper is paired with an effect by default. To keep your own wallpaper, choose “程序坞效果” (Dock effects); to mix them freely, uncheck “切换壁纸时搭配对应效果”.

Preview the five dock effects: [Polar](docs/Polar-dock.png), [Dusk](docs/Dusk-dock.png), [Cloud Sea](docs/CloudSea-dock.png), [Jade](docs/Jade-dock.png), and [Orbit](docs/Orbit-dock.png). The corresponding wallpapers are included in the `assets` directory.

## Everyday use

A light below each running app shows its state. The foreground app has the longest, brightest light. Background and minimized apps have shorter lights. The colors follow the selected theme.

Unpinned apps appear between two dividers. Multiple windows of the same app share a single icon. Click to return to a window or right-click to choose one. The icon stays when minimized and disappears after the last window closes. Turn off “显示未固定的运行中应用” to hide this section. Version 2.3.0 also reduces flicker when switching windows.

Add a local `.lnk` shortcut or `.exe` by dragging it onto the dock, or use “选择固定的软件 → 从电脑添加应用…”. Up to 20 custom applications are supported. Right-click a custom item to move it left or right or remove it from the dock; the original file is not deleted.

The right-click menu can turn hover magnification or glow on and off and set icon size. Taskbar transparency offers 20%, 35%, and 55%; turning it off or exiting normally restores the previous state. Avoid enabling another taskbar transparency tool at the same time.

Choose “退出浮光坞” to exit. The installed version can be reopened from Start; the portable version is reopened from its file. The menu can also enable launch at sign-in. The dock sits at the bottom of the primary work area and yields to application windows.

## Restore and uninstall

To restore a previously used external wallpaper, open “切换壁纸 → 还原上次使用的外部壁纸”; it appears when a previous image path was recorded. Windows Spotlight, slideshow and solid colours can be restored in Windows background settings.

Disable launch at sign-in if enabled, then exit normally. Uninstall the installed version through Windows Settings → Apps → Installed apps; for the portable version, exit and remove the executable. Preferences and wallpaper cache are retained in `%LOCALAPPDATA%\CapeDusk` for compatibility and to avoid removing a wallpaper still in use.

## Build and test

From the repository root in 64-bit Windows PowerShell 5.1, run `.\build.cmd` to compile the application and `.\package.ps1` to rebuild, check the assets and effects, package the MSI and setup executable, and write `dist\SHA256SUMS.txt`. The build uses Windows' .NET Framework compiler, WPF, MakeCab and Windows Installer.

Run `.\tests\InstallRoundtrip.ps1` only in a clean test environment: it installs the build, checks hashes, registration and the Start menu shortcut, then uninstalls the test copy. See [development and release details](docs/Development.md) and [wallpaper sources](docs/Wallpapers.md).

## Privacy and license

The updater contacts this repository’s public GitHub Releases endpoint only when requested. Updates require no login. Pins and settings stay on the device. The application has no usage analytics. Windows icons shown in examples are for illustration; their trademarks and icon rights belong to their respective owners. FuguangDock is distributed under the [MIT License](LICENSE).
