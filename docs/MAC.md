# 在 Mac 上和噜噜一起工作

[返回首页](../README.md)　·　[下载 M 系列版 v1.1](https://github.com/Thriphenakob/LuluDay/releases/download/v1.1.0/LuluDay-macOS-arm64.zip)　·　[相处指南](GUIDE.md)

仅支持配备 Apple M 系列芯片、运行 macOS 12 或更高版本的 Mac。点左上角的苹果菜单 →「关于本机」即可查看芯片型号。43 段动作已经放进应用，运行时无需联网、安装播放器或登录账号。

## 第一次打开

1. 从[Mac v1.1 发行页](https://github.com/Thriphenakob/LuluDay/releases/tag/v1.1.0)下载 `LuluDay-macOS-arm64.zip`。双击解压，把 `LuluDay.app` 拖进「应用程序」。
2. 双击打开。噜噜会出现在桌角，屏幕顶部菜单栏也会多一个小头像。程序常驻菜单栏，Dock 里没有单独的图标。
3. 在噜噜身上右键，或按住 Control 再点一下，打开小屋。试试「陪伴 → 小剧场 → 躲猫猫」。等它躲好，再点一下回应。

<p align="center">
  <img width="46%" src="images/mac-focus.png" alt="Mac 小屋里的专注页">
  <img width="46%" src="images/mac-story.png" alt="Mac 小屋里的小剧场">
</p>

以上为 Apple 芯片 Mac 上的界面截图。目标系统为 macOS 12 及以上，本次自动运行测试使用 macOS 15.8.3。

**关于首次打开时的提示**　这个版本只有本地临时签名，未经 Apple 开发者身份签名和公证。系统可能提示无法验证开发者。先确认下载来源和下方校验值。如果你信任这份应用，请按照 [Apple 的安全打开指南](https://support.apple.com/zh-cn/102445)处理单个应用的提示。如果提示应用已损坏、包含恶意软件，或校验不符，请停止运行。

打开「终端」，执行下面这行来计算下载包的 SHA-256（用于核对文件是否一致的校验值）。与发行页 `SHA256SUMS.txt` 中同名文件的值比对。如果浏览器自动解压，请先保留原始压缩包。

```bash
shasum -a 256 ~/Downloads/LuluDay-macOS-arm64.zip
```

## 找回噜噜

| 想做什么 | 在哪里操作 |
| --- | --- |
| 抱抱它 | 空闲时在原地按住约一秒再松开。按住并拖动可换位置。 |
| 安静工作 | 右键打开「偏好」，开启「安静模式」。已经开始的计时仍会提醒。 |
| 暂时藏起 | 在小屋底部点「暂时藏起」。恢复时点菜单栏小头像，选择「找回噜噜」。 |
| 断开外接屏后找不到 | 菜单栏小头像 → 回到主屏右下角。 |
| 完全退出 | 菜单栏小头像 → 保存并退出，或在小屋底部选择同名按钮。 |

离席功能用系统报告的输入空闲时长判断。程序不录制屏幕、不读取键入内容，不需要开启辅助功能或屏幕录制权限。

## 备份与更新

先「保存并退出」。在访达中按 ⇧⌘G，粘贴下面的路径并回车。

```text
~/Library/Application Support/LuluDay/
```

`companion.json` 保存昵称、便签、计时和手帐，`companion.json.bak` 是上次存档的备份，`position.json` 保存窗口位置。请备份整个目录。存档是明文，分享截图或反馈问题时请留意个人信息。

更新只需替换「应用程序」中的 `LuluDay.app`。Windows 和 Mac 分别保存数据，目前不支持跨系统同步或直接互换存档。

## 自行构建

需要 Mac、Xcode 命令行工具、Node.js 20 或更新版，以及支持 `libvpx-vp9` 的 FFmpeg（视频处理工具）。在源码根目录运行以下命令。

```bash
bash macos/build.sh
```

成品在 `build/mac/LuluDay-macOS-arm64.zip`。脚本编译 arm64（M 系列芯片的原生架构），检查架构并做本地临时签名。应用的自检使用新目录，不会读写实际存档。

在 Mac 上还可以对刚解压的程序运行界面测试。它会短暂打开测试窗口，生成小屋截图后退出。

```bash
result="$(mktemp -d)"
ditto -x -k build/mac/LuluDay-macOS-arm64.zip "$result"
"$result/LuluDay.app/Contents/MacOS/LuluDay" --ui-test "$result/screens"
```

| 文件 | 用途 |
| --- | --- |
| [App.swift](../macos/App.swift) | 原生透明窗口、菜单栏、拖动、显示器边界和小屋。 |
| [Frames.swift](../macos/Frames.swift) | 按时间解码每秒 24 帧的透明动画。 |
| [Engine.swift](../macos/Engine.swift) 与 [engine.js](../macos/engine.js) | 本地存档、邀请、计时、便签和事件。 |
| [小屋页面](../macos/ui/home.html) | 由系统 WebKit（网页显示组件）加载应用内界面。 |
| [assets.cjs](../macos/assets.cjs) | 读取 [Mac v1.1 动作清单](../macos/library-v1.1.txt)和透明视频，生成帧包、缩略图及图标。 |

Windows 和 Mac 共用部分动作素材，行为代码与动作清单分开维护。Mac 的睡姿使用 `assets/clips/sleep-v11.webm`。改动共用素材时请同时检查两边的裁切、缩略帧和互动时间。发布衍生作品前请阅读[代码许可和角色素材说明](ASSETS.md)。
