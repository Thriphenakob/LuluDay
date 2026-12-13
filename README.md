<p align="center">
  <img src="docs/images/cover.png" alt="噜噜陪你 · 窗边的噜噜举着一只纸鹤，旁边放着薄荷绿的小电脑" width="100%">
</p>

<p align="center"><strong>你忙你的，桌角留给噜噜。</strong></p>

<p align="center">
  Windows 和 macOS 桌宠 · 43 段动作 · 离线运行 · 非官方同人
</p>

<p align="center">
  <a href="https://github.com/Thriphenakob/LuluDay/releases/latest/download/LuluDay.exe"><strong>下载 Windows 版</strong></a>　·　<a href="https://github.com/Thriphenakob/LuluDay/releases/latest/download/LuluDay-macOS-arm64.zip"><strong>下载 Mac 版（M 系列）</strong></a><br>
  <a href="docs/day.mp4">看 35 秒演示</a> · <a href="docs/GUIDE.md">相处指南</a> · <a href="docs/DEVELOPMENT.md">AI 定制</a>
</p>

## 和噜噜一起过一天

你敲键盘时，噜噜会搬出自己的小电脑。今天每完成两轮专注，它就折一只纸鹤，放进你们的手帐里。

<table>
  <tr>
    <td align="center" width="33%"><img src="docs/motion/grin.gif" alt="噜噜歪头，睁着眼笑起来"><br><strong>再摸一下</strong><br><sub>忍不住笑了</sub></td>
    <td align="center" width="33%"><img src="docs/motion/desk.gif" alt="噜噜坐下，打开薄荷绿的小电脑"><br><strong>一起开工</strong><br><sub>我也有小电脑</sub></td>
    <td align="center" width="33%"><img src="docs/motion/focusbird.gif" alt="噜噜把一只蓝色纸鹤捧到面前"><br><strong>第二轮结束</strong><br><sub>这只纸鹤送给你</sub></td>
  </tr>
  <tr>
    <td align="center"><img src="docs/motion/peek.gif" alt="噜噜从绿色小门后探出头来"><br><strong>躲猫猫</strong><br><sub>找到我就点一下</sub></td>
    <td align="center"><img src="docs/motion/melon.gif" alt="噜噜坐下捧起一片西瓜"><br><strong>分点零食</strong><br><sub>中间那口最甜</sub></td>
    <td align="center"><img src="docs/motion/sleep.gif" alt="噜噜打个哈欠，歪倒在桌上睡着了"><br><strong>等你回来</strong><br><sub>先在这儿睡会儿</sub></td>
  </tr>
</table>

动图取自程序实际播放的片段。桌面上背景透明，噜噜不会跟着鼠标转头。想安静一会儿，可以把「主动邀请」调到「偶尔」，或打开「安静模式」。

## 下载与启动

| 选择系统 | 怎么打开 |
| --- | --- |
| [Windows 64 位](https://github.com/Thriphenakob/LuluDay/releases/latest/download/LuluDay.exe) | 双击 `LuluDay.exe`，需要 .NET Framework 4.8（微软的桌面运行环境）。 |
| [Mac · M 系列芯片](https://github.com/Thriphenakob/LuluDay/releases/latest/download/LuluDay-macOS-arm64.zip) | 需要 macOS 12 或以上版本。解压后，把 `LuluDay.app` 拖进「应用程序」再打开。 |

两个版本都内置 43 段动画，可以离线使用，无需播放器、源码或 AI 工具。Windows 版未签名。Mac 版采用本地临时签名，未经 Apple 开发者身份签名或公证，首次打开可能被系统拦截。请核对[发行页](https://github.com/Thriphenakob/LuluDay/releases/latest)的校验值，参阅 [Mac 首次打开说明](docs/MAC.md)。

- **轻点或长按**　空闲时摸摸头，四秒内再点一下看它歪头笑。按住约一秒再松手，给它一个拥抱。
- **右键**　打开小屋。想先玩一下，选「陪伴 → 小剧场 → 躲猫猫」，等它躲到门后再点一下。
- **拖动**　把它放到顺眼的位置。选「暂时藏起」后，Windows 在任务栏托盘找回，Mac 在屏幕顶部菜单栏点噜噜的小头像。

## 试一轮五分钟的专注

右键打开「专注」，写下要做的第一件小事。选 **5 分钟**，点「开始专注」。轻点噜噜就能看剩余时间。到点后它会邀你喝口水，等你亲自勾掉今天的第一张便签，还会捧来一朵花。

<p align="center">
  <img width="31%" src="docs/images/tasks.png" alt="便签页，可设置一次十分钟提醒">
  <img width="31%" src="docs/images/focus.png" alt="专注页，可暂停、结束或标记任务完成">
  <img width="31%" src="docs/images/act3.png" alt="陪伴页的小剧场，可点播躲猫猫等动作">
</p>

**存档留在本机。** 昵称、便签和手帐以明文保存在本机，两个系统的存档格式各自独立。离席判断使用系统空闲时长，可在「偏好」关闭。换电脑前可按 [Windows 存档说明](docs/GUIDE.md#迁移存档)或 [Mac 存档说明](docs/MAC.md)备份。

## 让 AI 帮你优化和扩展自己的版本

想让噜噜少打扰你，或者给它添加新功能？[下载源码](https://github.com/Thriphenakob/LuluDay/archive/refs/heads/main.zip)并解压，用你喜欢的 AI 编程助手打开包含 `Build.ps1` 的文件夹。可以先把下面这段话发给它。

> 请先读 AGENTS.md。把「偶尔」模式改成每 20 到 30 分钟才主动邀请一次，再加一个 10 分钟的专注选项。保留原来的计时选项和安静模式。用独立测试存档验证，告诉我改了哪里，再给我可以双击的程序。

在装有 FFmpeg（视频处理工具）的 Windows 开发环境中，打开 PowerShell（命令行工具）运行下面的命令。程序会生成在 `build\LuluDay.exe`。在 Mac 上请看 [Mac 构建指南](docs/MAC.md#自行构建)。

```powershell
.\Build.ps1 -Test
```

[开发指南](docs/DEVELOPMENT.md)介绍编译、测试、替换透明视频和重新导出动图的方法。[动作清单](library.txt)列出了全部 43 个片段。

## 持续更新

我们会陆续给噜噜添加新动作和新功能，让它在你专注、休息或回到桌前时，有更多和你打招呼的方式。

你最想看到噜噜做什么？欢迎在 [GitHub 上留言](https://github.com/Thriphenakob/LuluDay/issues)。每次更新的内容和新版程序都会放在[发行页](https://github.com/Thriphenakob/LuluDay/releases)。

---

**本项目为水豚噜噜非官方同人作品。** 仅程序代码按 [MIT 许可](LICENSE)开源，允许修改和再分发代码，须保留许可声明。角色、视频、封面、动图和截图均不在这份许可内。详见[素材及权利说明](ASSETS.md)。
