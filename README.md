# Pinte

<p align="center">
  <img src="src/Magnifier.App/Assets/Pinte.png" width="96" alt="Pinte logo">
</p>

<p align="center">A mouse-first Windows magnifier for precise clicks and drags.</p>

<p align="center">
  <a href="README.md">English</a> ·
  <a href="README.ko.md">한국어</a> ·
  <a href="README.zh-CN.md">简体中文</a> ·
  <a href="README.ja.md">日本語</a>
</p>

> **Official release — v0.3.2.** Pinte is available for hands-on use, while compatibility with every Windows application still needs to be verified.

Pinte helps people who work with a mouse to enlarge part of the Windows desktop, make a precise click or drag through an independent lens window, and return to the original screen without relying on a keyboard.

## What it does

1. Choose a rectangular source area on the original screen.
2. Open it in a separate, live magnified lens.
3. Click and drag inside the lens as you normally would.
4. Return to the original screen with the visible lens control.

The source frame and the lens can be positioned and resized separately. The lens supports normal and compact layouts, top or bottom toolbar placement, zoom controls, pan/hand tool, source-area editing, and remembered layout preferences. The in-app UI can be switched between Korean, English, 简体中文, and 日本語 from Settings, in addition to system-language auto-detection.

## Download and run

1. Download `Pinte-v0.3.2-win-x64.zip` from the [v0.3.2 release](https://github.com/ai-blink/pinte/releases/tag/v0.3.2).
2. Extract the ZIP to a folder you can write to.
3. Run `Magnifier.App.exe`.
4. Select **Screen area**, adjust the source frame, then open the magnified lens.

The release archive is self-contained for 64-bit Windows 10 or Windows 11; it does not require a separately installed .NET runtime.

## Safety and compatibility

- Screen-capture hiding is off by default and can be changed in Settings. While it is off, the part of the source that the lens itself covers is shown as a blank note instead of a “mirror inside a mirror”. Turn it on to see through the lens there; Pinte windows then no longer appear in screen recordings or sharing.
- Input relay is paused before source editing, lens resizing, a capture failure, returning, or closing. A temporary capture failure is retried automatically; relay resumes only after a fresh frame arrives, unless you explicitly return or close the lens.
- Secure desktop surfaces, protected content, elevated applications, remote sessions, and individual application input policies can prevent capture or input relay. Test your intended target before depending on Pinte for an important operation.
- Pinte is a local live magnifier. It does not upload or save screen captures.

## Build from source

Requirements: Windows and the .NET 9 SDK.

```powershell
dotnet build Magnifier.slnx --nologo
dotnet test Magnifier.slnx --nologo
```

For manual checks—including multi-monitor, DPI, compact lens, capture recovery, and drag behavior—see [the validation guide](doc/manual-validation.md) and [compact-lens scenarios](doc/compact-lens-validation.md).

## Current status

`v0.3.0` adds in-app UI localization: every window's Korean text can now be switched to English, 简体中文, or 日本語 from Settings (or follow the system language). Chinese and Japanese strings have had one automated review pass; they have not yet been checked by a native speaker or verified on screen in every window. `v0.3.1` fixes a bug where the lens jumped to a different screen position after collapsing it to the hide icon and expanding it again. `v0.3.2` stops the lens from showing itself when it overlaps its source, keeps reconnecting when the input connection drops, and shows why input is off with a one-click way to turn it back on. The core click-and-drag flow has automated regression coverage, but live target-application behavior still needs validation across the Windows environments you use. Please report reproducible issues through [GitHub Issues](https://github.com/ai-blink/pinte/issues).

## License

**Free for personal use only.** Individuals may use this software free of charge for personal, non-commercial purposes.

Use by or on behalf of a company, organization or client, any commercial use, redistribution or sale, and modifying or publishing derivative works require the author's permission. Please email [ikseon@blinklabs.co.kr](mailto:ikseon@blinklabs.co.kr) to discuss. The source code is viewable for reference only.

Copyright © 2026 Ikseon Jang (BlinkLabs). All rights reserved. See [LICENSE](LICENSE). Versions released under the MIT License before 2026-10-15 remain available under the terms they were received under.
