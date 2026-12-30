<div align="center">

[简体中文](README.md) | [English](README.en.md)

# 浮光坞 · FuguangDock

Windows 桌面程序坞，支持拖放固定、运行中的应用、五种悬停动效和五张内置壁纸。

<img src="docs/Running.png" width="820" alt="极光流彩主题下的运行光条和右侧临时应用区" />

**Windows x64**　·　**2.4.0**　·　**C# / WPF**　·　**MIT**

</div>

## 下载和启动

下载适用于 Windows x64 的 v2.4.0。也可访问 [最新发布](https://github.com/boge-net/FuguangDock/releases/latest) 或 [v2.4.0 发布页](https://github.com/boge-net/FuguangDock/releases/tag/v2.4.0)。

| 下载 | 用途 |
| --- | --- |
| [安装向导（Setup EXE）](https://github.com/boge-net/FuguangDock/releases/download/v2.4.0/FuguangDock-Setup-2.4.0-x64.exe) | 首次使用时，双击并选择「安装浮光坞」。 |
| [免安装程序（EXE）](https://github.com/boge-net/FuguangDock/releases/download/v2.4.0/FuguangDock.exe) | 放在固定目录中，双击运行。 |
| [Windows Installer（MSI）](https://github.com/boge-net/FuguangDock/releases/download/v2.4.0/FuguangDock-2.4.0-x64.msi) | 安装后从开始菜单打开 FuguangDock。 |
| [SHA-256 校验文件](https://github.com/boge-net/FuguangDock/releases/download/v2.4.0/SHA256SUMS.txt) | 用于核对下载文件的哈希值。 |

目标环境为 Windows 10 22H2 或 Windows 11 的 64 位系统，需要 .NET Framework 4.8 和 Windows 资源管理器。当前版本在 Windows 11 x64 上测试。安装目录为 `%LOCALAPPDATA%\Programs\FuguangDock`。

安装包尚未进行代码签名。可用 PowerShell 中的 `Get-FileHash .\FuguangDock-Setup-2.4.0-x64.exe -Algorithm SHA256` 与同次发布的 `SHA256SUMS.txt` 核对。请先确认来源再运行。

<details>
<summary>查看中文安装界面</summary>

![安装界面](docs/Setup.png)

</details>

## 检查更新

从 **2.4.0** 起，右键程序坞选择 **检查更新**。有新正式版时，点击 **立即更新** 即可下载并校验文件。下载期间可以取消。完成后浮光坞会自动重启，保留固定应用及顺序、主题、壁纸、透明度和登录启动设置。

![浮光坞检查更新](docs/Updates.png)

- **安装版** 通过 Windows Installer 升级，继续使用原有的开始菜单入口。
- **免安装版** 在原位置替换程序，保留当前文件名。目录需要可写权限。若替换后新版在确认启动前退出，更新助手会尝试恢复原版本。
- **从 2.3.0 或更早版本升级** 请先退出旧版。安装版运行新版安装向导，免安装版用新文件替换原文件并保持文件名不变。完成这一次手动升级后，就可以从右键菜单更新。

## 让壁纸和程序坞配成一套

按 **Win + D** 回到桌面，右键单击主屏幕底部的程序坞，打开 **切换壁纸**。菜单中带有缩略图。默认会搭配同一行的动效。想保留自己的壁纸，可以直接选择 **程序坞效果**。两者也可以自由组合，只需取消「切换壁纸时搭配对应效果」。

| 壁纸 | 效果与动作 |
| --- | --- |
| <img src="assets/Polar.png" width="260" alt="极光夜航"/> | **极光夜航 · 极光流彩**<br>青紫色光晕跟随指针移动。<br><img src="docs/Polar-dock.png" width="430" alt="极光流彩"/> |
| <img src="assets/Dusk.png" width="260" alt="海岬薄暮"/> | **海岬薄暮 · 海盐玻璃**<br>浅色半透明底板，相邻图标依次起伏。<br><img src="docs/Dusk-dock.png" width="430" alt="海盐玻璃"/> |
| <img src="assets/CloudSea.png" width="260" alt="云海初晴"/> | **云海初晴 · 云朵弹跳**<br>暖色圆角底板，悬停图标轻弹后回落。<br><img src="docs/CloudSea-dock.png" width="430" alt="云朵弹跳"/> |
| <img src="assets/Jade.png" width="260" alt="竹影听雨"/> | **竹影听雨 · 竹影清风**<br>墨绿细边，图标轻抬，底部短线平滑移动。<br><img src="docs/Jade-dock.png" width="430" alt="竹影清风"/> |
| <img src="assets/Orbit.png" width="260" alt="星环漫游"/> | **星环漫游 · 星环引力**<br>每枚图标都有独立底座，悬停时相邻图标倾斜展开。<br><img src="docs/Orbit-dock.png" width="430" alt="星环引力"/> |

## 日常使用

- **正在运行**　程序坞下方的光条表示应用仍有窗口。当前窗口对应的光条最亮、最长，后台应用稍短，所有窗口最小化后光条会收窄变暗。配色跟随程序坞主题。
- **临时应用区**　两条分隔线之间显示已打开但未固定的应用。同一软件的多个窗口合并到一个图标。点击图标切回窗口，右键可以选择具体窗口。有可用的本机快捷方式或独立程序时，还能直接固定。关闭最后一个窗口后，临时项会自动移除。可以在右键菜单中取消「显示未固定的运行中应用」。
- **切换窗口**　点击正在运行的固定应用优先切回已有窗口。需要重新启动程序时，可在右键菜单选择「再次启动」。部分单实例应用会直接激活已有窗口。
- **添加应用**　拖入一个本机 `.lnk` 快捷方式或 `.exe` 文件，或右键打开「选择固定的软件 → 从电脑添加应用…」。最多支持 20 个自选软件。应用和图标来自使用者自己的 Windows 电脑。
- **排列与移除**　右键自选应用，可向左移、向右移或从程序坞移除。移除后原文件仍在。
- **调节动效**　可单独关闭「悬停放大」或「光效与高亮」。通过「图标大小」选择小、中、大。
- **任务栏透明**　右键选择「开启任务栏透明」。提供 20%、35% 和 55% 三档。整条任务栏连同图标、时钟一起变淡，指针移入时恢复清晰。关闭开关或正常退出会还原。若与其他任务栏美化软件冲突，请只启用一处透明效果。
- **退出和重启**　右键选择「退出浮光坞」。安装版从开始菜单搜索 **FuguangDock**，免安装版再次打开原文件。可在菜单中选择「登录时启动浮光坞」。

首次运行保留现有壁纸、桌面图标、任务栏位置和透明度。浮光坞显示在主屏幕工作区底部。显示桌面时自动回到前面，回到应用后让出窗口区域。系统任务栏的位置由 Windows 控制。

## 恢复和卸载

1. 需要恢复壁纸时，打开「切换壁纸 → 还原上次使用的外部壁纸」。该选项只在曾记录到原图片路径时出现。原图要仍然存在。Windows 聚焦、幻灯片、分屏壁纸可在 Windows 背景设置中恢复。
2. 若选过登录启动，先取消「登录时启动浮光坞」。正常退出会还原程序代为隐藏的桌面图标及临时透明效果。异常结束后若图标仍隐藏，可右键 Windows 桌面，在「查看」中勾选「显示桌面图标」。
3. 安装版可从「设置 → 应用 → 已安装的应用」卸载 FuguangDock。免安装版退出后移除原程序文件即可。偏好和壁纸缓存在 `%LOCALAPPDATA%\CapeDusk`，以兼容旧版本。卸载时保留这些文件，避免移除仍被 Windows 使用的壁纸。

## 构建与测试

在 64 位 Windows PowerShell 5.1 中进入仓库根目录。使用系统自带的 .NET Framework 编译器、WPF、MakeCab 和 Windows Installer，构建过程无需下载依赖。

```powershell
.\build.cmd
.\package.ps1
```

第一条命令编译主程序及内嵌的更新助手。第二条会重新构建，检查版本比较、更新文件选择、SHA-256 校验、五种动效、五份壁纸、图标悬停和菜单，打包 MSI 与安装向导，并写入 `dist\SHA256SUMS.txt`。预览与测试报告位于 `dist\checks`。

仅在空闲测试环境中运行 `.\tests\InstallRoundtrip.ps1`。它会实际安装本次构建，核对文件哈希、注册信息、开始菜单快捷方式，再卸载该测试副本。若发现已有安装或同名文件，测试会停止。

- [项目结构与发布流程](docs/Development.md)
- [壁纸原图与生成提示词](docs/Wallpapers.md)
- [MIT 许可证](LICENSE)

只有手动检查更新和下载新版时，更新模块才会连接 GitHub。它使用此仓库的公开 Releases 接口，无需账号，不上传固定列表或设置。程序不收集使用统计。示例中的 Windows 图标只用于展示，相关商标与图标权利归各自权利人。
