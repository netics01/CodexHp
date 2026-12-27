# CodexHp

[한국어](README.ko.md)

**See how much Codex usage you have left on the Windows 11 taskbar.**

The bars shrink as you use Codex, like a game's HP bar. Hover over them to see when your weekly limit resets and how much time is left.

<p align="center">
  <picture>
    <source media="(max-width: 540px)" srcset="docs/assets/readme/codexhp-taskbar-compact.png">
    <img src="docs/assets/readme/codexhp-taskbar.png" width="770" alt="CodexHp on the Windows taskbar. The tooltip shows a Tuesday reset at 15:05 local time, 3 days, 3 hours and 10 minutes away.">
  </picture>
</p>

## Usage limits and reset times

<p align="center">
  <img src="docs/assets/readme/codexhp-at-a-glance.png" width="650" alt="The blue bar shows 100% of the 5-hour limit remaining and the red bar shows 70% of the weekly limit remaining. Thin gauges show time until reset. The graph on the right shows token activity.">
</p>

Compare the **weekly limit remaining** with the **time remaining** below it. In this example, you have **70%** of your weekly limit left. The 3 days, 3 hours and 10 minutes until reset amount to about **45%** of the week. At that pace, you have room to spare.

- Each segment of the thin gauges represents one hour under the blue bar and one day under the red bar.
- The graph shows recent token activity only from sessions on this PC. It does not track billing.

The screenshots use sample data.

## Banked resets

If your Codex account has banked resets, you can replace the 5-hour bar with a ticket showing how many you have and when the next one expires.

<p align="center">
  <img src="docs/assets/readme/codexhp-reset-credits.png" width="348" alt="Three banked resets. The two nearest expirations are Monday and Tuesday at 11:55, before the weekly reset on Tuesday at 15:05.">
</p>

Compare **Expires** with **Week reset**. Here, two of the three credits expire before the weekly reset. The second expires on Tuesday at 11:55, just **3 hours and 10 minutes** before the reset.

Select **Settings → General → Upper bar (Codex) → Banked resets**. CodexHp displays the two nearest known expirations. It cannot redeem credits.

## Service status

An orange stripe appears along the left edge when the service has an incident. Hover to see which products and features are affected.

<p align="center">
  <img src="docs/assets/readme/codexhp-service-issue.png" width="420" alt="Simulated OpenAI incident. An orange stripe marks the overlay, and the tooltip lists affected APIs and Codex features.">
</p>

## Placement and appearance

Double-click the overlay or the tray icon to open **Settings**.

<p align="center">
  <img src="docs/assets/readme/codexhp-placement.png" width="740" alt="Examples of dark and light taskbar overlays and a larger teal and purple overlay placed on the desktop.">
</p>

- **Overlay Position** — Drag the overlay onto the taskbar or anywhere on any display. It adjusts to monitor, taskbar and DPI changes.
- **Colors** and **Appearance** — Follow the system theme or choose Light or Dark. Customize colors per theme and adjust the size of the overlay, gauges and graph.
- **General** — Choose whether to start with Windows and whether to show the overlay only while ChatGPT or Claude is running. Full-screen apps hide it on that monitor.

## Claude desktop support (early)

With the Claude desktop app signed in, CodexHp can switch between Codex and Claude as you move between the ChatGPT and Claude apps. The graph names the active service. The tooltip summarizes the other one when available. To pin one service, use **Settings → General → Provider**.

Claude limits require the desktop app, even if you use Claude in a browser, CLI or editor. The upper bar always shows the 5-hour limit. The graph uses Claude Code sessions. Readings dim after 30 minutes without an update and disappear after 2 hours.

## Data and privacy

CodexHp requires no separate sign-in. It does not save authentication tokens in settings or logs or send them to a developer server.

- **Codex** — Reads the existing login cache (`%CODEX_HOME%\auth.json` or `%USERPROFILE%\.codex\auth.json`) to request usage from `chatgpt.com`.
- **Claude** — Reads usage history and cached usage responses from the desktop app. It never reads Claude login tokens or cookies or requests usage from Claude.
- **Token activity** — Reads local Codex and Claude Code session logs.
- **Other requests** — Checks `status.openai.com` and `status.claude.com` for incidents and GitHub Releases for updates.

## Install

You need Windows 11 x64 (build 22000 or later) and the ChatGPT desktop app signed in with Codex access. Claude is optional.

> [!WARNING]
> The release has no Authenticode signature. SmartScreen or Smart App Control may warn or block it. Download only from this repository.

1. Download `CodexHp-Setup-<version>-x64.exe` from the [latest release](https://github.com/netics01/CodexHp/releases/latest).
2. Compare its SHA-256 hash with the matching entry in the release's `SHA256SUMS.txt`. Replace `<version>` with the version you downloaded.

   ```powershell
   Get-FileHash .\CodexHp-Setup-<version>-x64.exe -Algorithm SHA256
   ```

3. Run the installer. It installs for your user account under `%LocalAppData%\Programs\CodexHp`. Launch CodexHp and look for the bars on the taskbar.

**Portable** — Download `CodexHp-Portable-<version>-x64.exe` from the same release and move it out of Downloads before enabling startup. CodexHp is not yet available through WinGet.

**Updates** — CodexHp checks GitHub at startup and weekly. You choose when to download and install a new version.

## Feedback

Have a suggestion or a small frustration? [Let me know on GitHub Issues](https://github.com/netics01/CodexHp/issues). I read every issue and work through fixes and improvements one by one.

## Project information

CodexHp is an unofficial, early-stage project with no affiliation, endorsement or support from OpenAI or Anthropic. It relies on non-public endpoints and app files. Changes to ChatGPT, Codex, Claude or Windows may affect functionality.

<details>
<summary>Build from source</summary>

Use the newest installed stable .NET 11 SDK that meets the minimum in `global.json`. Exit any running CodexHp instance first.

```powershell
pwsh -NoProfile -File .\scripts\Verify-Core.ps1
.\out\win-x64\CodexHp.exe
```

Local builds appear as **CodexHp-Dev** in About and include the [simulation tool](docs/development-simulation.md). Git ignores the output in `out\win-x64`.

To build the installer, install Inno Setup 6 and run `pwsh -NoProfile -File .\scripts\Build-Installer.ps1`. The installer is written to `out\installer`. See [AGENTS.md](AGENTS.md) for the official release process. Each release records the SDK version used to build and verify it.

</details>

[Changelog](CHANGELOG.md) · [Apache License 2.0](LICENSE)
