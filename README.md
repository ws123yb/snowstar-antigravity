# Snowstar · 星雪

在 Google Antigravity 的输入框上养一只会散步的伙伴。窗口缩放、侧栏变化、输入多行文字时，伙伴跟着输入框上沿移动。八套纯色外观可以单独选择，桌宠也能配你自己的主题。

**[下载 Windows 主题套装](https://github.com/ws123yb/snowstar-antigravity/releases/download/v3.0.3/Snowstar-v3.0.3-Windows.zip)**　·　[只要桌宠 EXE](https://github.com/ws123yb/snowstar-antigravity/releases/download/v3.0.3/Snowstar-Pet.exe)　·　[独立桌宠插件 ZIP](https://github.com/ws123yb/snowstar-antigravity/releases/download/v3.0.3/Snowstar-Pet-v3.0.3-Plugin.zip)

![亚麻白主题和星雪猫娘的本地预览](docs/snowstar-v3.png)

*上图来自本地预览。下载源码后打开 `preview.html` 就能切换颜色和角色，输入不会发送。桌面插件使用 Antigravity 自己的聊天框，角色切换和大小调节在系统托盘。*

## 快速安装

适用于 Windows 10 / 11 x64、.NET Framework 4.8 和 Antigravity App 2.42.0。原生主题和 Windows 桌宠可以分开用。

| 想怎么用 | 安装方式 |
| --- | --- |
| 主题和伙伴一起用 | 将主题套装 ZIP 解压到 `%USERPROFILE%\.gemini\config\plugins\snowstar-antigravity\`，启用插件并在 **Themes** 下选择 **Apply**。 |
| 保留自己的背景 | 双击独立 EXE，或把独立插件 ZIP 解压到 `%USERPROFILE%\.gemini\config\plugins\snowstar-pet\` 随客户端启动。 |
| 只换配色 | 应用主题后，从托盘菜单隐藏或退出伙伴。 |

文件夹内第一层应直接包含 `plugin.json`。也可以在终端用以下命令安装套装。

```sh
agy plugin install https://github.com/ws123yb/snowstar-antigravity
```

只装独立插件用 `agy plugin install https://github.com/ws123yb/snowstar-antigravity/tree/main/pet`。两个版本共用一个托盘实例，选择一个就够了。覆盖升级前先退出旧版。EXE 未签名，支持从源码构建。

## 四位伙伴

右键任务栏通知区的星星切换。星雪内置，其他三个角色首次选择时经确认从作者的 GitHub 仓库读取，校验 SHA-256 后保存在本机。以后可以离线使用。

| 角色 | 看动作 | 特征 |
| --- | --- | --- |
| 星雪 | [原版互动](docs/portable.gif) | 蓝发、猫耳、星形发夹 |
| DeepSeek · 鲸鱼娘 | [动作 GIF](https://github.com/yfcyy889-ops/codex-ai-anime-girl-pets/blob/main/DeepSeek娘/deepseek-maiden-v2/previews/all-states.gif) | 蓝白女仆裙、鲸尾 |
| Claude · 大小姐 | [动作 GIF](https://github.com/yfcyy889-ops/codex-ai-anime-girl-pets/blob/main/Claude娘/claude-maiden-v2/previews/all-states.gif) | 橙发、花饰、书本 |
| ChatGPT · 白龙娘 | [动作 GIF](https://github.com/yfcyy889-ops/codex-ai-anime-girl-pets/blob/main/GPT龙娘/gpt-dragon-girl-v2/previews/all-states.gif) | 白发、紫角、龙翼 |

三款可选伙伴使用作者的透明动画图集，支持左右独立步态、待机、招呼、悬停注视等。按原帧播放时，举书、挥手或眨眼会随角色不同而变化。需要系统能解码 WebP。也可用 **导入本地角色** 打开 GIF、PNG、WebP 或包含单张 `spritesheet.webp` / `spritesheet.png` 的 ZIP，最大 24 MB。图集要求 8 列、9 行或 11 行，单帧比例 192 × 208。GIF 按帧时长循环，只有一个动作。首次导入前请确认你可以使用这份素材。

## 互动与主题

- 左键单击伙伴跳跃，轻扫头顶互动，按住拖动。右键打盹，再按一次唤醒。
- 左键点星星加速追逐。**单击模型右边的「思考强度」** 或右键伙伴旁的小星星，打开滑块。
- 托盘可调大小、速度、安静阅读和脚下薄雪，默认不下雪。设置、图集和缓存保存在 `%LOCALAPPDATA%\Snowstar\`。
- 在 **Settings → Appearance** 里分别选择浅色与深色预设。沿用旧版 `snowstar` ID 的预设现在为石墨黑。[旧版星空套装](https://github.com/ws123yb/snowstar-antigravity/releases/tag/v2.0.0) 仍可单独下载。

| 浅色 | 深色 |
| --- | --- |
| 亚麻白 | 石墨黑 |
| 雾蓝 | 峡湾蓝 |
| 鼠尾草 | 松针绿 |
| 樱灰 | 鸢尾紫 |

## 调节思考强度

![Windows 版的 Medium、High 与 XHigh 档位动画演示](docs/effort.gif)

将 Antigravity 聊天页放在前台。点击输入框底部模型名右边的 **思考强度** 按钮。底栏空间不足时，按钮移到输入框的右上方。也可以右键点伙伴身旁的小星星。向左拖动偏向速度，向右偏向更深入的思考。直接点刻度也可以。白色圆钮在松手时吸附到最近的档位，右上角显示档名。高档位的蓝紫渐变滑轨上会出现流动星点。档位取自当前模型的原生菜单，`XHigh` 对应 `Extra High`。

- 桌面版会展开原生模型菜单，短暂移动鼠标以展开子菜单，再将鼠标移回原位。期间移动鼠标会中止自动归位。请等滑块出现后再拖动。
- 松手后插件会核对模型名和实际档位，读回目标档位才显示「已应用」。如果未能确认，请查看原生模型菜单。操作不会发送消息。
- 在 Antigravity 2.42.0 的 Gemini Helium 上实测过低 → 中 → 低。其他模型的可用选项以客户端为准。
- 网页预览可以点「思考强度」、点模型名或右键小星星。档位在本地保存，箭头按钮按所选档位演示思考时长。网页不会连接桌面客户端。

![石墨黑主题的思考强度滑块预览](docs/snowstar-dark.png)

## 运行范围

桌宠通过 Windows UI Automation 定位前台 Antigravity 输入卡片。切到其他应用、窗口最小化或无法识别输入框时自动隐藏。常驻按钮根据输入框底栏各按钮的位置寻找空位。仅在你主动打开或使用滑块时读取模型名称与档位。程序不获取输入框的值，不截屏，不读取聊天记录，不修改客户端安装文件。角色请求只访问固定版本的 GitHub 资源。打开网页预览时，选择第三方角色才会发起下载。

卸载套装前先切回默认主题，然后运行 `agy plugin uninstall snowstar-antigravity`。独立插件用 `agy plugin uninstall snowstar-pet`。手动运行的 EXE 可直接从托盘退出。缓存和导入的角色会保留在本机。

## 构建与验证

在 Windows PowerShell 下运行，需 Node.js 18+、Python 3.10+、.NET Framework 4.8 和 agy。

```powershell
node build.mjs
.\windows\build.ps1 -Test
python tools/check.py
python tools/package.py
python tools/package_pet.py
agy plugin validate --strict dist/Snowstar-v3.0.3-Windows.zip
agy plugin validate --strict dist/Snowstar-Pet-v3.0.3-Plugin.zip
```

安装 Playwright 和 Chromium 后，`python tools/render_test.py` 检查预览页。构建命令加 `-Live` 可在已解锁的 Windows 桌面测试透明点穿和输入框锚点。运行时请展开 Antigravity 聊天窗口。将经验证的三个角色包按 `deepseek.zip`、`claude.zip`、`gpt.zip` 放在 `.work/companions/` 后，可执行 `python tools/local_preview.py` 生成供本机使用的离线预览。

## 来源与说明

可选角色包来自 [yfcyy889-ops / Codex AI 娘桌宠合集](https://github.com/yfcyy889-ops/codex-ai-anime-girl-pets/tree/0b8f2dc035d9645684dcb291888a21d53920a36d)。角色设计参考 [上善无形与 ZipZipPipe 等人的社区作品](https://github.com/HABAI182/ai-girls-atlas)。图集归各自作者，未打入公开发行包，使用与再分发请遵循原作者说明。项目与相关模型品牌无官方关联。

星雪的冬日灵感来自 [Eliza Huang 的主题展示](https://x.com/eliza_huang/status/2134387819594551398)。思考强度滑块采用 [AGY Claude Style](https://github.com/0DNANCY/agy-claude-style) 的 [Codex 滑块](https://github.com/Microqian2th/dsh-codex-effort-slider) 视觉组件。网页预览使用其中的样式和动画代码，Windows 版使用原生绘制。详见[第三方许可](THIRD_PARTY_NOTICES.txt)。[Antigravity 主题说明](https://antigravity.google/docs/themes/) · [Sidecar 说明](https://antigravity.google/docs/sidecars/)
