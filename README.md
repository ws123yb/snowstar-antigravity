# Snowstar · 星雪猫娘

一款为 **Google Antigravity 桌面版** 制作的深色动态主题。蓝发猫娘会沿着输入框附近的薄雪往返奔跑，偶尔跳起来，身旁跟着一颗会笑的彩色星星。

![Snowstar 聊天页动态预览](docs/snowstar.gif)

*上图用实际壁纸与模拟输入框合成。安装后保留 Antigravity 自己的输入框、按钮和模型名称。*

## 安装

需要 **Antigravity App 2.42.0 或更新版本**。终端和网页版无法显示这套动态壁纸。

如果电脑上已有 `agy`，在终端运行

```sh
agy plugin install https://github.com/ws123yb/snowstar-antigravity
```

也可以直接[下载主题 ZIP](https://github.com/ws123yb/snowstar-antigravity/releases/latest/download/Snowstar-v1.0.0.zip)，解压到下列目录。确认 `plugin.json` 就在该目录内。

- Windows 用 `%USERPROFILE%\.gemini\config\plugins\snowstar-antigravity\`
- macOS 和 Linux 用 `~/.gemini/config/plugins/snowstar-antigravity/`

打开桌面版的 **Customizations → Installed → Snowstar · 星雪猫娘**，在 **Themes** 下点击 **Apply**。也可以在 **Settings → Appearance** 选择深色外观，然后在 **Dark Theme Preset** 选择 **Snowstar · 星雪猫娘**。切回 **Default** 即可恢复默认外观。

## 显示效果

- **首页**的猫娘在问候语上方跑跳，避开界面下部的渐隐区域。
- **聊天**的星空覆盖对话面板，角色跟随阅读列水平居中。薄雪以单行输入框为基准。窗口缩放、附件、多行输入和布局变化都可能让脚下的雪与输入框错开。
- **减少动态效果**在离线预览中跟随系统。部分 Chromium 客户端不会把该设置传给内嵌壁纸。如需关闭动画，请选用[静态安装包](https://github.com/ws123yb/snowstar-antigravity/releases/download/v1.0.0/Snowstar-v1.0.0-still.zip)，按相同步骤安装。两款安装包使用同一个插件名，任选其一。
- **离线预览**可以下载仓库源码后双击 `preview.html`，在右上角切换首页与聊天。发布页的精简 ZIP 只含安装文件。

主题只用本地 SVG、内嵌 WebP 和 CSS 动画。无需密钥、后台进程或修改客户端。把鼠标放在角色上不会触发交互。

## 调整与构建

直接修改已安装目录下 `assets/runner.svg` 开头的 `--ledge:132px`，可上下移动聊天里的整条跑道。增大数值会向上移。若从源码重新打包，请改 `art/scene.css` 中的同一项。

仓库自带编译后的壁纸。重新构建只需要 Node.js 18+。静态检查和打包脚本使用 Python 3.10+ 标准库。

```sh
node build.mjs
python tools/check.py
python tools/package.py
python tools/package.py --still
agy plugin validate --strict dist/Snowstar-v1.0.0.zip
```

可选的 `python tools/render_test.py` 需要 Playwright 和 Chromium。它会验证两种场景在三种窗口尺寸下的动态及静止状态。

角色的四个跑步姿势、腾空和站立收录在 `art/motion.webp`。构建时按脚底位置对齐六个姿势，并将星空、角色和 CSS 动画写入自包含的 SVG。效果灵感来自 [Eliza Huang 展示的冬日桌面](https://x.com/eliza_huang/status/2134387819594551398)，角色与水彩背景使用 AI 辅助重绘。

[Antigravity 自定义主题说明](https://antigravity.google/docs/themes/) · [插件安装指南](https://antigravity.google/docs/plugins/)
