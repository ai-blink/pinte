# Pinte

<p align="center">
  <img src="src/Magnifier.App/Assets/Pinte.png" width="96" alt="Pinte 标志">
</p>

<p align="center">面向鼠标操作的 Windows 精确点击与拖动放大工具</p>

<p align="center">
  <a href="README.md">English</a> ·
  <a href="README.ko.md">한국어</a> ·
  <a href="README.zh-CN.md">简体中文</a> ·
  <a href="README.ja.md">日本語</a>
</p>

> **正式版 — v0.3.2。** 此版本适合日常实际使用，但仍需持续验证与各类 Windows 应用的兼容性。

Pinte 帮助主要使用鼠标的用户放大 Windows 桌面的指定区域，通过独立的放大镜窗口进行精确点击或拖动，并且无需键盘即可返回原始屏幕。

## 功能

1. 在原始屏幕上选择一个矩形源区域。
2. 在独立的实时放大镜中打开该区域。
3. 像平常一样在放大镜中点击和拖动。
4. 使用可见的放大镜控件返回原始屏幕。

源区域边框和放大镜窗口可以分别移动和调整大小。支持普通/紧凑布局、顶部/底部工具栏、缩放、手形工具平移、重新编辑源区域以及记住布局偏好。应用内界面语言可在设置中切换为韩语、English、简体中文或日本語，也可跟随系统语言自动选择。

## 下载与运行

1. 从 [v0.3.2 发布页](https://github.com/ai-blink/pinte/releases/tag/v0.3.2)下载 `Pinte-v0.3.2-win-x64.zip`。
2. 将 ZIP 解压到可写入的文件夹。
3. 运行 `Magnifier.App.exe`。
4. 选择 **Screen area**，调整源区域边框，然后打开放大镜。

发布包适用于 64 位 Windows 10 或 Windows 11，且为自包含版本，不需要另行安装 .NET 运行时。

## 安全与兼容性

- 屏幕捕获隐藏默认关闭，可在设置中更改。关闭时，被放大镜自身遮住的源区域会显示为空白提示，而不会出现“镜中镜”。开启后也能看到被遮住的部分，但 Pinte 窗口不会出现在屏幕录制和共享中。
- 编辑源区域、调整放大镜大小、捕获失败、返回或关闭之前，输入转发都会暂停。短暂的捕获失败会自动重试；只有收到新的画面后才会自动恢复操作。如果手动返回或关闭，则不会恢复。
- 安全桌面、受保护内容、以管理员权限运行的应用、远程会话及各应用的输入策略都可能阻止捕获或输入转发。请先在目标应用中验证，再用于重要操作。
- Pinte 是本地实时放大工具，不会上传或保存屏幕捕获内容。

## 从源代码构建

要求：Windows 和 .NET 9 SDK。

```powershell
dotnet build Magnifier.slnx --nologo
dotnet test Magnifier.slnx --nologo
```

有关多显示器、DPI、紧凑放大镜、捕获恢复和拖动的手动验证，请参阅[验证指南](doc/manual-validation.md)和[紧凑放大镜场景](doc/compact-lens-validation.md)。

## 当前状态

`v0.3.0` 增加了应用内界面多语言支持——所有窗口的韩语文本都可在设置中切换为 English、简体中文或日本語，也可跟随系统语言。中文与日文字符串目前只经过一轮自动检收，尚未经过母语者检收，也未逐窗口做过实际画面确认。`v0.3.1` 修复了将镜头收起为隐藏图标后再展开时位置会跳动的问题。`v0.3.2` 修复了镜头与源区域重叠时映出自身的问题，在输入连接中断后会持续重连，并显示操作关闭的原因以及一键重新开启的按钮。核心点击与拖动流程已有自动回归测试，但真实目标应用中的行为仍需在您使用的 Windows 环境中持续验证。可复现的问题请提交至 [GitHub Issues](https://github.com/ai-blink/pinte/issues)。

## 许可证

**个人使用免费。** 个人出于非商业目的使用本软件免费。

公司、组织或客户业务中的使用、任何商业用途、再分发或销售，以及修改或发布衍生作品，均需获得作者许可。请发送邮件至 [ikseon@blinklabs.co.kr](mailto:ikseon@blinklabs.co.kr) 协商。源代码仅供参考查看。

Copyright © 2026 Ikseon Jang (BlinkLabs). All rights reserved. 详见 [LICENSE](LICENSE)(以英文原文为准)。 2026-10-15 之前以 MIT License 发布的版本，仍按收到时的条款有效。
