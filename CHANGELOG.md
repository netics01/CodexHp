# Changelog

All notable user-facing changes to CodexHp are documented here.

## [Unreleased]

## [0.6.6] - 2026-12-27

### Changed

- Reduce memory use and speed up token graph refreshes for long Codex and Claude sessions. CodexHp now keeps parsed activity events, reads only new or incomplete log entries, and drops inactive files from memory.
- Bundle .NET 11 with the app. No separate runtime installation is required. The first launch of a new build uses more temporary disk space to extract the runtime and WPF libraries.

### Fixed

- Read usage responses from Claude Desktop's newer SQLite cache format. When the cache is locked or has no matching response, CodexHp uses the local usage history for percentages. Reset times may be unavailable.

## [0.6.5] - 2026-11-27

### Changed

- Show weekly reset and banked reset expiry dates as an English weekday, 24-hour local time, and numeric date (e.g., Thu 13:30 · 2026-11-12).
- Widen regular tooltips to keep dates on one line.

## [0.6.4] - 2026-11-26

### Added

- Show the local date, weekday, and time of the weekly reset above its countdown.
- Add a repository command to update the installed app from the latest stable GitHub Release and verify the installer checksum.

### Changed

- Use the same compact date and time format for weekly resets and banked reset expirations.

## [0.6.3] - 2026-11-24

### Fixed

- Show Claude usage gauges when the latest cached usage response has query parameters in its URL.

## [0.6.2] - 2026-11-21

### Changed

- Choose the initial overlay height for readable percentage labels and fit it to the Windows taskbar.
- Scale the initial overlay and gauge widths to match that height. Shorten the activity graph if it would initially show more than 20 minutes. Existing installations keep their saved dimensions.
- Document the initial overlay sizing policy in Korean.

## [0.6.1] - 2026-11-19

### Fixed

- Restore Claude usage gauges and token activity on Windows by reading usage data from the relocated Claude Desktop profile.

## [0.6.0] - 2026-10-14

### Added

- Show Claude usage limits from the Claude desktop app without extra setup. Read the app's usage history and its cached usage response only; never read Claude sign-in tokens or cookies. Graph token activity from local Claude Code session logs and show `status.claude.com` incidents while Claude is shown.
- Show one provider at a time and follow the active window: switch to Claude or Codex after the app stays in the foreground briefly, and keep the last provider while another app is active. A faint Claude/Codex label in the graph names the shown provider and brightens slightly after a switch before gently fading back. Add a Provider setting to follow the active app or always show Codex or Claude.
- End the tooltip with a summary of the other provider, drawn as small gauges in the overlay colors with the remaining percent inside.

### Changed

- For Claude, always show the 5-hour limit in the upper gauge, dim values older than 30 minutes, hide values older than 2 hours, and show reset times as unknown or waiting for an update when the app has no newer data. The Upper bar setting now applies to Codex only.
- The visibility option now shows the overlay while either the ChatGPT or Claude desktop app is running.
- Shorten the General settings so they fit without scrolling, and keep tooltip labels on one line when a value is long.

### Development

- Add Claude simulation presets for current, older, expired, reset-unknown, and just-switched states.

## [0.5.1] - 2026-09-23

### Changed

- Fill the reset-credit ticket icon with the weekly HP gauge color to visually connect credits with replenishing usage capacity. Preserve its outline and side notches, follow custom HP colors in both themes, and retain stale-data dimming.

## [0.5.0] - 2026-09-23

### Added

- Check GitHub for a newer stable release at startup and every seven days while running. Show an Update available tray menu item and an Update link in Settings when one is found; open its release page without downloading or installing automatically.
- Add an optional Banked resets upper-bar mode showing the owned reset count and nearest known expiry, with detailed expiration dates and 5-hour usage in the tooltip. Keep 5H usage as the default mode and preserve weekly usage when reset-credit details are unavailable.
- Replace the standard tooltip with a light/dark card showing reset times, banked resets, and grouped service issues. Anchor its speech-bubble tail to the overlay, prefer placement above it, and keep the card within the monitor work area without covering the overlay or taking keyboard focus. Long incident details wrap and scroll.

### Changed

- Show only the two nearest known reset-credit expiration times, in the user's local time without a UTC offset. Hide 5-hour details when the 5H bar is full, including in Banked resets mode.
- Use a compact 200 DIP tooltip for ordinary account details and a wider 320 DIP tooltip for service incidents, constrained to the available monitor area.

### Development

- Add a development-only simulation control window with repeatable usage, reset-credit, service-status, and update-notification scenarios. Sample settings stay in memory and no account or update requests are made. Simulation code is excluded from official release builds.

## [0.4.0] - 2026-09-19

### Added

- Add Light, Dark, and System overlay color modes in Settings, with a crisp light palette, separate per-theme custom colors, and readable percentage text across filled and empty gauge regions.
- Automatically switch the tray icon between white and black Codex marks to match the Windows taskbar's dark or light theme, including theme changes while running.
- Open the GitHub repository in the default browser from the tray menu.

### Fixed

- Remove the icon's opaque charcoal background and dark matte from logo edges, retaining the HP gauge and transparent negative spaces at every ICO resolution. Restore the complete logo with top padding so its upper curve is no longer clipped.
- Automatically recover saved taskbar placement after temporary startup taskbar detection or hosting failures, with fast initial retries and slower background recovery. Suspend recovery while editing the overlay position and log recovery state transitions without repeating unchanged failures.

### Changed

- Remove the service-status stripe's top and bottom insets so it spans the full overlay height.
- Separate color setting names and descriptions into two lines, with wrapping descriptions in narrow Settings windows. Increase the default Settings height so all color controls fit without scrolling.
- Divide the weekly refresh gauge into seven day-sized sections and the 5-hour refresh gauge into five hour-sized sections with visible gaps.
- Scale overlay spacing, refresh tracks, segment gaps, and position outlines in DIP, preserving the 200% reference appearance. Keep graph hairlines and dash patterns in physical pixels.
- Keep reported token history synchronized with the DPI-scaled graph viewport without rewriting existing appearance settings.
- Remove the gauge-side right inset, reducing the gauge-to-graph gap to 2 DIP without changing the graph viewport.
- Remove the gauge top/bottom insets and graph top/right/bottom insets; keep the 1px graph baseline visible along the bottom edge.
- Use a 32 DIP overlay height and 48 DIP gauge pane by default, with a reference width of 130 DIP. Continue adjusting first-run/reset width toward 20 minutes of token history on the target display, subject to the minimum window width.
- Open the color picker directly from each color chip instead of a separate Pick button. Use #005A86 as the default light-mode refresh gauge color.
- Refresh the English and Korean README illustrations with conceptual guides to usage, placement, colors, and independently adjustable element sizes.

## [0.3.8] - 2026-09-17

### Added

- Show time remaining until the weekly and 5-hour usage limits reset when hovering over the overlay, including when OpenAI services are operational.
- List the weekly reset first and hide the 5-hour reset when the blue usage bar shows 100% remaining.

### Changed

- Separate reset times from service issue details with a blank line in the tooltip.
- Group affected service components by product using the OpenAI status page's group structure, with each product on its own line.

## [0.3.7] - 2026-09-03

### Added

- Show clear loading, sign-in, reconnect, and temporary-unavailability messages in the overlay and tray tooltip when Codex usage is not yet available.
- Detect newly available Codex credentials on the regular usage poll without requiring a CodexHp restart.

### Changed

- Scale gauge percentage text in proportion to its row height, using the current 200% appearance as the reference while keeping it at least 8.5 DIP tall.
- Remove the blank space between each quota gauge and its refresh track while preserving separation between the two gauge groups.
- Identify local development builds as `CodexHp-Dev` in About while official release builds remain `CodexHp`.

## [0.3.6] - 2026-09-02

### Fixed

- Restore the exact taskbar overlay position after a Windows display-scaling change repositions the hosted window.

## [0.3.5] - 2026-09-02

### Fixed

- Use the complete configured graph area and report its actual visible duration without adding time-alignment padding.
- Target a 20-minute history only when creating or resetting default appearance settings; preserve existing user appearance values.

## [0.3.4] - 2026-09-02

### Fixed

- Keep the visible token history reported in Settings identical to the graph's actual time window across display scaling configurations.

## [0.3.3] - 2026-09-02

### Fixed

- Preserve a chosen overlay position when the resolution changes on the same display.
- Keep the existing overlay placement while Windows temporarily recreates the taskbar, then retry the display refresh.

### Changed

- Rename the tray-menu entry from `Options` to `Settings`.

## Earlier releases

Release notes before 0.3.3 were not maintained in this file. See the [GitHub Releases](https://github.com/netics01/CodexHp/releases) page for the published release history.
