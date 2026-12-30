# 维护与发布

## 从源文件到安装程序

| 目录或文件 | 作用 |
| --- | --- |
| `src/CapeDock.cs` | 主窗口、单实例、右键菜单、主屏布局和偏好 |
| `src/Shelf.cs`、`src/Scenes.cs`、`src/Aurora.cs` | 五种外观、图标动画、壁纸资源和设置 |
| `src/Native.cs`、`src/Logo.cs` | 查找本机软件、识别快捷方式、加载系统图标和处理拖放 |
| `src/AppWindows.cs`、`src/RunningApps.cs`、`src/RunningLight.cs` | 识别可见窗口、分组、切换、临时应用区和状态光条 |
| `src/Icons.cs`、`src/DesktopLayer.cs` | 桌面图标显示状态和窗口层级 |
| `src/TaskbarGlass.cs`、`src/TransparencyMenu.cs` | 任务栏透明度、鼠标移入和原状态恢复 |
| `assets` | 主程序图标和五张 PNG 壁纸 |
| `src/GitHubUpdate.cs`、`src/UpdateWindow.*`、`src/UpdateFiles.cs`、`packaging/Apply.cs` | 手动检查正式版、更新界面、文件校验和退出后的安装与重启 |
| `src/InstallPaths.cs`、`packaging/FolderPicker.cs` | 校验路径、核对安装记录、构造 MSI 参数及选择本地文件夹 |
| `packaging` | 生成按用户安装的 MSI，构建带有嵌入式 MSI 的 WPF 向导 |
| `tests` | 渲染检查与安装卸载测试 |
| `.github/workflows/release.yml` | Windows 构建、测试和按标签发布 |

仓库不保存用户的应用路径、快捷方式或系统主题配置。请勿提交本地的 `CapeDusk` 目录。公开示例通过 `/self-test` 生成，只使用 Windows 内置项目。`/proof` 使用当前账户的固定项，会生成包含本机应用信息的诊断图和报告，请仅在单独的本机临时目录运行。

## 安装目录与升级

安装向导在没有安装记录时使用 `%LOCALAPPDATA%\Programs\FuguangDock`。它把所选文件夹作为 `INSTALLDIR` 传给 MSI。升级时，显式指定的路径优先。没有传入路径时，MSI 会在删除旧版之前通过 AppSearch 读取 `HKCU\Software\FuguangDock\InstallDir`。维护或卸载始终沿用原路径。类型 51 的操作只设置属性，不运行外部程序。

MSI 记录 InstallDir 和 ARPINSTALLLOCATION。主程序与更新助手共用 InstallPaths，通过 UpgradeCode 找到安装记录，核对运行文件路径。助手从原路径升级、校验文件并重启。保留版本间一致的 UpgradeCode、EXE 文件名和应用数据目录。请勿在安装组件中加入 `%LOCALAPPDATA%\CapeDusk` 或用户固定应用的配置文件。

## 发布 2.5.0

1. 检查仓库、许可证和待提交文件。仓库根目录应包含 `src`、`packaging` 和 `.github` 等目录。
2. 推送主分支。可先从 Actions 页手动运行 **Build and release Windows packages**，手动运行仅产生构建文件。
3. 确认主分支内容后，推送标记为 `v2.5.0` 的标签。工作流会在 Windows 上重新编译、测试安装与卸载，随后通过 GitHub Releases 发布安装向导、MSI、免安装程序和 SHA-256 校验文件。
4. 在 Releases 页面核对四份附件和版本号。源码归档由 GitHub 生成。若已在网页手工创建同版本 Release，请直接为它上传本地四件套，避免创建重名发布。

本地打包与云端打包会使用各自的程序集构建标识和 MSI 包标识。请始终提供同一次构建的校验文件。

## 一键更新的发布要求

- 发布到 `boge-net/FuguangDock`。标签采用 `v主版本.次版本.修订号` 格式，设为最新正式版。草稿、预发布、相同版本和低版本不会触发升级。
- 保留 `FuguangDock.exe` 和 `FuguangDock-版本号-x64.msi` 的命名。两者必须来自同一次构建，MSI 内的程序与免安装程序应逐字节一致。更新器会验证 GitHub Releases 元数据中的文件名、HTTPS 地址、大小及 SHA-256 摘要。该校验依赖仓库及 GitHub 发布记录的可信性，安装包目前没有独立的代码签名。
- 保持主程序与 `packaging/Apply.cs` 的程序集版本一致，保留安装位置、UpgradeCode、配置目录、单实例互斥量和启动确认协议。更新助手嵌入主程序，无需单独发布。
- 开发者自行分发其他仓库的分支时，请同步替换更新源与下载地址验证规则，避免用户收到上游项目的二进制包。

## 发布下一版本

更新程序集版本、安装向导的版本标签与产品标识、MSI 的产品代码与版本检查、测试脚本、产物名称、文档及工作流标签。升级时保留 MSI 的 UpgradeCode，更新 ProductCode。发布前在干净的 Windows 环境验证全新安装、旧版升级、卸载和偏好保留。
