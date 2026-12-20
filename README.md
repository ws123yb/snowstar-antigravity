# Snowstar Pet · 星雪猫娘

**[直接下载独立猫娘 EXE](https://github.com/ws123yb/snowstar-antigravity/releases/download/v2.1.0/Snowstar-Pet.exe)** · [独立插件 ZIP](https://github.com/ws123yb/snowstar-antigravity/releases/download/v2.1.0/Snowstar-Pet-v2.1.0-Plugin.zip) · [星空主题套装](https://github.com/ws123yb/snowstar-antigravity/releases/tag/v2.0.0)

她沿着 Google Antigravity 聊天输入框的上沿来回走动，输入多行文字时跟着移动。**独立版无需安装主题，保留你的背景、配色和代码高亮。**

![猫娘适配浅色、深色与多行输入框的离线互动预览](docs/portable.gif)

*动图来自本仓库的互动预览页。桌面版使用 Antigravity 自己的输入框和发送按钮。*

## 只要猫娘

适用于 Windows 10/11 x64，需 .NET Framework 4.8。定位基于 Antigravity 桌面版 2.42.0 的控件结构。请选择下列一种方式。

| 想怎么用 | 操作 |
| --- | --- |
| 下载后双击运行 | 只需 [Snowstar-Pet.exe](https://github.com/ws123yb/snowstar-antigravity/releases/download/v2.1.0/Snowstar-Pet.exe)。无需解压、管理员权限或调用终端。 |
| 随 Antigravity 自动启停 | 将[独立插件 ZIP](https://github.com/ws123yb/snowstar-antigravity/releases/download/v2.1.0/Snowstar-Pet-v2.1.0-Plugin.zip) 解压到 `%USERPROFILE%\.gemini\config\plugins\snowstar-pet\`，确保里面直接包含 `plugin.json`，或用下方命令安装。 |

```sh
agy plugin install https://github.com/ws123yb/snowstar-antigravity/tree/main/pet
```

切回 Antigravity，打开一个聊天输入框。猫娘只在这个窗口位于前台且识别到输入框时出现。右键任务栏通知区域的星星图标，可以切换大小、开关脚下的薄雪、隐藏或退出。默认关闭薄雪，退出后不保存设置。手动启动的 EXE 会驻留在托盘，等待下次切回聊天。插件版如果想长期停用，请关闭 `snowstar-pet` 插件。

独立 EXE、独立插件和 2.0 主题套装共用单实例保护，先启动的版本优先。已有 2.0 套装并只想换壁纸时，可以直接改外观预设。想改用独立版的托盘功能时，请先停用旧套装再启动独立版。

## 想同时安装星空主题

适用于 **Windows 10/11 x64、.NET Framework 4.8、Antigravity App 2.42.0+**。互动功能使用一个随插件启动的 Windows 程序。可先下载源码，用浏览器打开 `preview.html` 试用，不需要联网、启动服务或运行 exe。

[下载 Windows 互动版 ZIP](https://github.com/ws123yb/snowstar-antigravity/releases/download/v2.0.0/Snowstar-v2.0.0-Windows.zip) · [只要壁纸或使用其他系统，查看 1.0 版](https://github.com/ws123yb/snowstar-antigravity/releases/tag/v1.0.0)

1. 解压 Windows ZIP 到 `%USERPROFILE%\.gemini\config\plugins\snowstar-antigravity\`，确认里面直接包含 `plugin.json`。如果旧版本文件被占用，先退出 Antigravity 再替换。也可以用下面的命令从仓库安装。
2. 在桌面版 **Customizations → Installed** 中找到 **Snowstar · 星雪猫娘**，启用插件。插件启用时，Antigravity 会管理互动程序。
3. 在 **Themes** 下点击 **Apply** 应用星空，也可从 **Settings → Appearance → Dark Theme Preset** 选择 Snowstar。
4. 回到新对话或现有聊天。猫娘只在 Antigravity 位于前台且识别到输入框时出现。设置界面、最小化或切到其他应用时会隐藏。

```sh
agy plugin install https://github.com/ws123yb/snowstar-antigravity
```

![星空主题套装的离线互动预览](docs/snowstar.gif)

## 互动

| 操作 | 反应 |
| --- | --- |
| 单击猫娘 | 跳起来，头顶冒爱心 |
| 在头上左右轻扫 | 眯眼笑，举起双手 |
| 左键拖动 | 沿输入框移动，松手后继续散步 |
| 点彩色四角星 | 加速追星，扬起雪花 |
| 右键点猫娘 | 坐下打盹，再点右键唤醒 |

独立 EXE 可从托盘退出。卸载独立插件用 `agy plugin uninstall snowstar-pet`。如果使用主题套装，先切回 **Default** 再执行 `agy plugin uninstall snowstar-antigravity`。

## 如何定位

Windows 伴随程序通过 UI Automation 检查前台 Antigravity 的编辑控件和外层卡片，读取控件类型、样式标识和边界。它用最外层输入卡片的上沿确定跑道，避开右侧搜索框。窄窗口下自动缩小，检测失败时隐藏。布局变化后可能有短暂延迟，未来客户端更改控件类型或样式标识可能影响定位。

程序不读取输入值或聊天正文，不截屏、不联网、不监听键盘、不注入客户端、不修改应用安装文件。透明区域和雪条允许鼠标点穿。互动程序只处理角色所在窗口的鼠标事件。无需管理员权限、调试端口、密钥或额外开机任务。

若星空已出现但没有猫娘，先确认窗口已恢复并打开聊天输入框，再检查插件的 **Automations** 中是否已运行 Snowstar。发行包中的 exe 未签名，可以自行检查并编译源码。

## 源码与验证

- `themes/snowstar.json`、`art/sky.webp` 和 `build.mjs` 提供配色与水彩星空。
- `windows/Anchor.cs` 跟踪输入框。`Motion.cs` 负责状态与步态。`Painter.cs`、`Layer.cs` 和 `Snowstar.cs` 实现绘制、命中区域与鼠标操作。
- `art/walk.png` 和 `art/cat.png` 包含十二个动作帧。`art/star.png` 是星星图标的透明位图。
- `preview.html` 和 `preview.js` 是浏览器演示，输入只留在当前页面。
- `windows/Portable.cs` 实现独立版托盘菜单，`pet/` 是不含主题的完整插件目录。

独立版可用以下命令构建。单文件程序内嵌动作图和图标，不依赖仓库所在目录。打包脚本会同步更新 `pet/` 内的发布文件。

```powershell
.\windows\portable.ps1 -Test
python tools/package_pet.py
agy plugin validate --strict pet
```

在 Windows PowerShell 中运行以下命令。需要 Node.js 18+、Python 3.10+ 和 Windows 自带的 64 位 .NET Framework 编译器。运行测试不会向任何聊天发送内容。

```powershell
node build.mjs
.\windows\build.ps1 -Test
python tools/check.py
python tools/package.py
agy plugin validate --strict dist/Snowstar-v2.0.0-Windows.zip
```

加上 `-Live` 可在已解锁的桌面显示短暂的本地测试窗口，检查鼠标命中、透明点穿和可见输入框定位。先恢复 Antigravity 窗口并打开新对话。运行 `python tools/render_test.py` 需要安装 Playwright 和 Chromium，可验证预览页的鼠标交互和多行输入布局。

## 参考

画面灵感来自 [Eliza Huang 的冬日主题展示](https://x.com/eliza_huang/status/2134387819594551398)。角色动作与水彩星空由 AI 辅助绘制。交互设计调研了 [Hakimi Pet](https://github.com/Atiantis-qq/antigravity-hakimi-pet)、[Gemini-chan](https://github.com/OrangeOrcaDraws/gemini-chan-antigravity-pet) 和 [Physics Clawd](https://github.com/Ramirez0291/physics-clawd-pet) 的公开功能。

[官方主题说明](https://antigravity.google/docs/themes/) · [Sidecar 说明](https://antigravity.google/docs/sidecars/) · [插件安装指南](https://antigravity.google/docs/plugins/)
