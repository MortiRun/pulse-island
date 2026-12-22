# Changelog

## 0.40.16 — 2026-12-22

- Live Russian, English and Kazakh language switching; 576 catalog keys plus 80 localized character entries. Timers, focus and open windows retain their state.
- 50 original pets and 30 original mascots, with frame-by-frame animation and themed collection search.
- Slim left/right side capsules with adjustable dimensions and portrait expansion. Horizontal positioning remains available.
- Compact three-command context menu and two-section settings.
- Calculator with keyboard entry and localized numeric formatting.
- Original built-in focus music and an optional local MP3/WAV playlist, with gradual intensity changes based on sustained activity. Automatic rhythm levels are 15/35/65/100% at 30/60/90/120 seconds. A single press does not suddenly raise the beat.
- Separate timer/focus completion sounds and optional custom audio.
- Improved notifications, compact status indicators, local pet integration and preserved existing tools.

### Verified

- Actual isolated WPF tests pass for all three starting languages and live RU → EN → KK → RU switching, including active timer/focus, calculator state and open windows.
- Settings hub, portrait and compact layout, 12 themed windows, 144 opacity checks and Codex menu tests pass.
- 80 original animated characters and all bundled artwork retained.
- Portable folder and ZIP were checked by Microsoft Defender without detections on the release machine. This is a local check, not a universal security guarantee.

### Limits

- Windows x64 only; the GitHub archive is unsigned.
- Notification access depends on Windows permissions and package identity.
- Codex sync is optional and depends on locally available metadata and artwork. Universal cloud Dot or cloud-only custom pet synchronization is not supported. Third-party native assets are not bundled.

## 0.38.0

See the previous [release](https://github.com/MortiRun/pulse-island/releases/tag/v0.38.0) for the initial public portable build and demo.
