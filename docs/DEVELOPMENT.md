# 从一处小改动开始

[返回项目首页](../README.md)　·　[相处指南](GUIDE.md)　·　[协作约定](../AGENTS.md)

行为、存档和播放均在本机完成。Windows v1.6.1 使用 [111 段动作清单](../assets/library.txt)。M 系列 Mac v1.1 使用 [43 段动作清单](../macos/library-v1.1.txt)和原版睡姿 `assets/clips/sleep-v11.webm`。本文介绍 Windows 版的 C# 代码和 WPF（Windows 桌面界面框架），Mac 请看 [Mac 构建指南](MAC.md#自行构建)。

## 在 Windows 上构建

准备 64 位 Windows、.NET Framework 4.8（含系统自带的 C# 编译器）、PowerShell 和带 `libvpx-vp9` 解码器的 [FFmpeg](https://ffmpeg.org/download.html)。让 `ffmpeg.exe` 可以从命令行直接调用。开发时使用 PowerShell 7 和 FFmpeg 8.1 验证。

解压源码，进入含有 `Build.ps1` 的目录。在 PowerShell 中执行下面两行。

```powershell
ffmpeg -hide_banner -decoders | Select-String libvpx-vp9
.\Build.ps1 -Test
```

第一行应能找到解码器。第二行会打包动画、编译单文件程序，再启动隔离测试。看到 `PASS` 后，双击 `build\LuluDay.exe` 即可使用。它可以单独复制到其他电脑。编译不要求安装 Visual Studio，也不用连接生成模型。

如果 PowerShell 阻止运行从网上下载的脚本，先在编辑器里检查脚本内容，确认来源可信后，再按本机策略解除相应文件的下载标记。无需修改全局执行策略。

## 从哪一层开始

Windows 程序在 [src](../src)，玩具的运动与反馈在 [src/kernel](../src/kernel)。[assets](../assets) 保存动作、台词和服装资源。[tests](../tests) 放自检和性能测试，[scripts](../scripts) 放打包和展示工具。Mac 的实现保留在 [macos](../macos)。编译入口仍是仓库根目录的 `Build.ps1`。

## 让 AI 编程助手添加一个功能

用支持读写项目文件的 AI 编程助手打开这个目录，告诉它你想加什么、哪些行为要保留。下面这段可以直接复制。

> 请先读 AGENTS.md。在现有「专注」里加一个 10 分钟的选项，保留 5、15、25、45 分钟和「卡住了」的五分钟入口。让五个按钮在小窗口中也能看清。补一个 10 分钟计时、暂停、恢复和结束的测试。运行 Build.ps1 -Test，完成后给我程序位置和测试结果。

| 想改的地方 | 从这里读 |
| --- | --- |
| 相处手册 | [Guide.cs](../src/Guide.cs) 定义步骤与按钮，[GuideStage.cs](../src/GuideStage.cs) 驱动独立演示，[GuideChecks.cs](../tests/GuideChecks.cs) 检查动画、暂停和存档隔离 |
| 百宝箱和桌面拖动 | [PlayDeck.cs](../src/PlayDeck.cs)、[kernel/Court.cs](../src/kernel/Court.cs)、[kernel/Games.cs](../src/kernel/Games.cs) 和 [PlayBridge.cs](../src/PlayBridge.cs) |
| 牵手、拥抱与投喂 | [HandWalk.cs](../src/HandWalk.cs)、[Cuddle.cs](../src/Cuddle.cs)、[Delivery.cs](../src/Delivery.cs) 和 [PointerVisit.cs](../src/PointerVisit.cs) |
| 衣橱和自动陪工 | [House.cs](../src/House.cs)、[Dressing.cs](../src/Dressing.cs)、[Pajamas.cs](../src/Pajamas.cs) 和 [kernel/Mind.cs](../src/kernel/Mind.cs) |
| 自己玩、偷吃与陪伴习惯 | [OwnLife.cs](../src/OwnLife.cs) 和 [OwnChecks.cs](../tests/OwnChecks.cs) |
| 饱腹、疲劳、作息与奇遇 | [Daily.cs](../src/Daily.cs)、[Rhythm.cs](../src/Rhythm.cs)、[Moments.cs](../src/Moments.cs) 和 [dialogue.txt](../assets/dialogue.txt) |
| 版本提醒 | [Updates.cs](../src/Updates.cs) 读取原仓库的最新正式发行。制作个人分支时，请同步调整仓库地址、版本号和更新设置。 |
| 称呼、动作台词、随机故事 | [Together.cs](../src/Together.cs) 中的 `Tap`、`Surprise`、`Launch` 和 `Answer` |
| 频率、离席反应、安静模式 | [Life.cs](../src/Life.cs) 中的 `Schedule`、`SetAway` 和 `Tick` |
| 计时和便签 | [Together.cs](../src/Together.cs) 处理状态，[Panel.cs](../src/Panel.cs) 渲染小屋 |
| 窗口、鼠标、托盘和多屏 | [Desktop.cs](../src/Desktop.cs) 中的 `Desktop` 和 `Grab` |
| 动画和图标 | [Pack.cs](../scripts/Pack.cs) 打包，[Art.cs](../src/Art.cs) 解码，[Build.ps1](../Build.ps1) 提取图标 |
| 测试与动图 | [Checks.cs](../tests/Checks.cs) 验证行为，[Demo.cs](../scripts/Demo.cs) 导出程序帧 |

如果改了存档字段，保留旧版字段名和默认值。需要迁移时，用项目自己构造的示例存档写测试。本机存档路径和旧版兼容范围见[迁移存档](GUIDE.md#迁移存档)。

## 理解一段动作

以 [library.txt](../assets/library.txt) 中的躲猫猫为例，一行对应一个视频。

```text
peek|躲猫猫|story|64|57|69|59
```

| 列 | 这里的含义 |
| --- | --- |
| 1、2 | `peek` 对应 `assets/clips/peek.webm`，菜单里显示「躲猫猫」。 |
| 3 | `play` 找你玩、`work` 一起忙、`rest` 歇一歇、`story` 小剧场。 |
| 4 | 第 64 帧用作缩略图。所有帧号从 0 开始，以打包后为准。 |
| 5、6 | 需要延长停留时，可在第 57 至 69 帧之间往返播放。 |
| 7 | 播到第 59 帧时可停下来等回应。填 0 表示不等待。 |
| 8 | 可选的 FFmpeg 画面处理参数。改变裁切或选帧后，要重新检查前面的帧号。 |

新手可以先替换一个已有动作，保留原来的英文标识。使用带透明通道的 WebM（视频容器）文件，编码选 VP9，每秒 24 帧。常规动作使用正方形输入，打包时缩放到 224 × 224，再裁成 192 × 208。让角色的脚贴近其他动作的落脚线，为头顶和道具留出空间。

`pine`、`peek`、`grin`、`yam` 的原片有专用处理，见 `scripts/Pack.cs`。清单第八列会覆盖这部分默认处理。替换 `wave` 时，图标要能取到原视频的第 44 帧。只使用可信的本地素材与滤镜参数。

想增加新动作时，在 `assets/clips` 放入新视频，向清单增加一行即可点播。要进入随机池，再改 `Surprise`。如果需要等待用户回应，还要在 `Launch` 和 `Answer` 中补上邀请与回复，验证用户没有点击时能回到日常状态。

## 验证和导出

```powershell
.\Build.ps1 -Pack -Test
.\scripts\Export-Gallery.ps1
```

- **常规编译**会根据动作清单、视频和打包代码的内容决定是否复用缓存。`-Pack` 强制重打包。只改台词或界面时，通常直接用 `-Test` 即可。
- **隔离测试**将临时存档放入 `build\tests\` 下的独立目录。检查覆盖逐帧解码、邀请和超时、专注恢复、损坏存档回退和拖动。测试会故意破坏测试存档来验证备份恢复，勿指向真实目录。
- **动图导出**从程序实际解码的画面取帧。临时帧位于 `build\preview\`，动图写入 `docs\motion\`。其中三张重现偷吃被发现、闹脾气后和好与自己玩积木的过程。首帧选取动作中的代表性画面，方便关闭自动播放的读者查看。
- **窗口测试**会短暂显示窗口，仅在需要检查桌面行为时运行。下面的命令使用新的测试目录，结束后在该目录检查 `window-passed.txt` 及界面截图。

```powershell
$dir = Join-Path (Resolve-Path .\build) ([guid]::NewGuid().ToString('N'))
Start-Process .\build\LuluDay.exe -ArgumentList @('--window-test', ('"' + $dir + '"')) -Wait
Get-Content -LiteralPath (Join-Path $dir 'window-passed.txt')
```

打包后角色使用程序内置的逐帧数据。发行时只需 `LuluDay.exe`。程序代码按 MIT 许可提供，发布带角色的衍生版本前请阅读[素材说明](ASSETS.md)。
