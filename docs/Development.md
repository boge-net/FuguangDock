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
| `packaging` | 生成按用户安装的 MSI，构建带有嵌入式 MSI 的 WPF 向导 |
| `tests` | 渲染检查与安装卸载测试 |
| `.github/workflows/release.yml` | Windows 构建、测试和按标签发布 |

仓库不保存用户的应用路径、快捷方式或系统主题配置。请勿提交本地的 `CapeDusk` 目录。公开示例通过 `/self-test` 生成，只使用 Windows 内置项目。`/proof` 使用当前账户的固定项，会生成包含本机应用信息的诊断图和报告，请仅在单独的本机临时目录运行。

## 发布 2.3.0

1. 在准备公开的 GitHub 账号下新建空仓库。检查许可证和待提交文件。仓库根目录应包含 `src`、`packaging` 和 `.github` 等目录。
2. 推送主分支。可先从 Actions 页手动运行 **Build and release Windows packages**，手动运行仅产生构建文件。
3. 确认主分支内容后，推送标记为 `v2.3.0` 的标签。工作流会在 Windows 上重新编译、测试安装与卸载，随后通过 GitHub Releases 发布安装向导、MSI、免安装程序和 SHA-256 校验文件。
4. 在 Releases 页面核对四份附件和版本号。源码归档由 GitHub 生成。若已在网页手工创建同版本 Release，请直接为它上传本地四件套，避免创建重名发布。

本地打包与云端打包会使用各自的程序集构建标识和 MSI 包标识。请始终提供同一次构建的校验文件。

## 发布下一版本

更新程序集版本、安装向导的版本标签与产品标识、MSI 的产品代码与版本检查、测试脚本、产物名称、文档及工作流标签。升级时保留 MSI 的 UpgradeCode，更新 ProductCode。发布前在干净的 Windows 环境验证全新安装、旧版升级、卸载和偏好保留。
