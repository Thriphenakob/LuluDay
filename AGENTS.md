# 协助修改 LuluDay

先用中文确认这次要改的可见行为，已有明确要求时直接动手。运行在用户电脑上的版本可能有真实便签、手帐和旧版存档。开发和验收均使用新建的测试目录。

## 从哪里开始

Windows 程序在 `src/`，自检在 `tests/`，打包和演示工具在 `scripts/`。Mac 端在 `macos/`，先看 `docs/MAC.md`。Windows 的清单为 `assets/library.txt`。Mac v1.1 使用 `macos/library-v1.1.txt` 和原版睡姿 `assets/clips/sleep-v11.webm`，修改共用动作时核对两个系统的事件时机。

- 想改台词、点击反馈、随机事件、专注和便签，先读 `src/Together.cs`。时间推进、空闲状态、频率和存档在 `src/Life.cs`。
- 想改小屋界面，读 `src/Panel.cs`。桌面透明窗口、拖动和托盘在 `src/Desktop.cs`。
- 想改相处手册，先看 `src/Guide.cs`、`src/GuideStage.cs` 和 `tests/GuideChecks.cs`。
- 想换动作，先读 `docs/DEVELOPMENT.md`。动作清单是 `assets/library.txt`。缩略图、循环和互动帧都从零计数。

## 修改时

保留本地离线运行、可关闭的主动邀请和安静模式。不要随意清空或重命名存档字段。新字段给旧存档可用的默认值。修改计时或互动时，覆盖点了邀请、没有回应、暂停及恢复的相关路径。

角色画面由 `assets/clips/` 中的透明视频提供。保持既有动作的视觉一致性和拖动手感。没有用户要求时，别增加鼠标追视、持续弹窗、联网或开机自启。脚本面向 PowerShell，程序使用 Windows 自带的 .NET Framework C# 编译器，保持 C# 5 兼容。

## 交付前

Mac 端仅支持 M 系列芯片。运行 `bash macos/build.sh`，测试解压后的 `LuluDay.app`，检查 Apple Silicon 工作流结果。Mac 端改动需在 `macos/test.cjs` 或原生自检中覆盖。保存个人资料时避免覆盖真实存档。下列构建命令适用于 Windows。

1. 为本次行为在 `tests/Checks.cs` 补上能暴露问题的测试。执行 `.\Build.ps1 -Test`。若更改打包、视频或帧处理，再执行 `.\Build.ps1 -Pack -Test` 并检查画面。
2. 测试会在 `build/tests/` 使用独立目录，不要把 `--test` 或 `--window-test` 指向用户目录。不要启动一只长驻桌宠替用户验收。
3. 如果更改首页的动作，执行 `.\scripts\Export-Gallery.ps1`，检查静止首帧、循环衔接和人物边缘。普通功能修改无需重导动图。
4. 明确列出行为变化、测试结果、未验证的情况和 `build\LuluDay.exe` 的位置。不要把个人存档、生成工作流、参考原片、凭据或构建目录加入版本控制。

代码采用 MIT 许可。角色与视频等素材的权利范围见 `docs/ASSETS.md`。
