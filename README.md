# Pulse Island for Windows

**Free, customizable desktop capsule for Windows 10/11 x64.**
Music controls, focus, timers, notifications, system stats and animated companions at your fingertips.

[**Download v0.40.16 (Windows x64)**](https://github.com/MortiRun/pulse-island/releases/tag/v0.40.16) · [Microsoft Store](https://apps.microsoft.com/detail/9N8T1TK03K91) · [Changes](CHANGELOG.md) · [Report a bug](https://github.com/MortiRun/pulse-island/issues)

> Microsoft Store updates are distributed separately. The GitHub portable ZIP is unsigned. Do not disable Windows security protections to run it.

![Pulse Island – top panel and original character collection](docs/01-top-and-collection.png)

## English

- Dock the island at the top, bottom, or either side. A slim vertical capsule expands into a portrait panel. Customize size, transparency, colors and backgrounds.
- Explore 50 original pets and 30 mascots, with frame-by-frame music, typing and notification reactions. Standard emoji work even without Codex.
- Music controls, clock, CPU/RAM, timer, stopwatch, calendar, notes, pinned files, network/disk information, calculator and focus timer.
- Focus soundtrack: built-in original instrumental or up to 12 local MP3/WAV tracks with optional adaptive dynamics; separate timer/focus completion alert.
- Switch English, Russian or Kazakh in settings without restarting the application. The timer, focus and open windows continue running.
- Optional local Codex pet integration on supported installations. Built-in pet artwork may be fetched from the public OpenAI CDN; available local custom pet atlases may be read from the current user's Codex directory. Universal cloud Dot synchronization is not supported.

## Русский

Pulse Island — бесплатный динамический островок для Windows. Размещайте сверху, снизу или сбоку, меняйте размеры, фон, тему и прозрачность. Сбоку капсула раскрывается в вертикальную панель.

- 50 оригинальных питомцев и 30 маскотов с покадровыми анимациями; обычные эмодзи доступны без Codex.
- Медиакнопки, часы, CPU/RAM, таймер, секундомер, календарь, заметки, файлы, сеть/диск, калькулятор и фокус.
- Адаптивная музыка фокуса: встроенная композиция или собственные MP3/WAV.
- Живое переключение русского, английского и казахского без перезапуска и сброса таймеров.
- Опциональная интеграция с питомцами поддерживаемых локальных установок Codex. Не обещаем универсальную синхронизацию облачного Dot.

## Қазақша

Pulse Island — Windows жүйесіне арналған тегін динамикалық аралшық. Капсуланы экранның үстіне, астына немесе бүйіріне орналастырып, өлшемін, фонын, тақырыбын және мөлдірлігін өзгертіңіз.

- Кадрлық анимациясы бар 50 төл үй жануары және 30 маскот; Codex болмаса да, қарапайым эмодзи бар.
- Музыка басқару, сағат, CPU/RAM, таймер, секундомер, күнтізбе, жазбалар, файлдар, желі/диск, калькулятор және зейін режимі.
- Зейінге арналған бейімделетін музыка: кіріктірілген композиция немесе өз MP3/WAV файлдарыңыз.
- Орыс, ағылшын және қазақ тілдерін қайта іске қоспай ауыстыру; таймерлер тоқтамайды.
- Қолдау көрсетілетін жергілікті Codex нұсқасындағы үй жануарларын қосымша синхрондауға болады. Бұлттағы Dot-пен әмбебап синхрондау қолдау көрсетілмейді.

## Screenshots

| Portrait panel & appearance | Focus & calculator |
| --- | --- |
| ![Portrait side panel](docs/03-portrait-panel.png) | ![Focus and calculator](docs/04-focus-calculator.png) |

[Compact side capsule](docs/02-slim-side.png) · [Settings](docs/05-settings.png)

Screenshots use real app windows rendered from the current version on a clean demonstration background.

## Run

1. Close any running copy of Pulse Island.
2. Download the Windows x64 ZIP from the release **Assets**, not GitHub's automatic source-code archive. Extract all files to a new folder.
3. Run `PulseIsland.exe`. The portable archive includes the .NET Desktop Runtime; a separate runtime installation is not needed.
4. Right-click the island → Settings. Choose Appearance or Features & integrations. Language changes apply immediately.

Windows 10 (build 19041 or newer) or Windows 11, x64. ARM64 and other OSes are not supported in this release. Windows notification access requires OS permission / package identity; receipt of third-party notifications is not guaranteed in portable mode. The local demo notification is available for testing.

To update portable copies, close Pulse, extract the new archive into a new folder, and run it. Do not delete your saved settings from `%LOCALAPPDATA%\PulseIslandPortable`.

## Build

Windows with the .NET 10 SDK:
```powershell
dotnet publish .\PulseIsland.csproj -c Release -r win-x64 --self-contained true -o out
```
Run `out\PulseIsland.exe`. This builds an unsigned executable.

## Privacy & companion integration

Pulse is local-first. Keyboard reaction is off by default; when enabled, it reacts to activity without recording or transmitting key codes or typed text. Music reaction uses an audio level, not a recording. Notification access is opt-in, and message-title viewing is a separate choice. Local tracks and pinned files are not uploaded. Optional Codex pet integration reads only limited local selection/artwork metadata and available local pet assets; built-in public pet artwork may need a network request. No login credentials, private native Dot assets, account screenshots or cloud bridge generator are distributed.

[Privacy policy](https://pulse-island-privacy.brainyaspen5.chatgpt.site) · [Local companion formats and limits](COMPANIONS.md)

## Licenses

Pulse Island is an independent project, not affiliated with Microsoft or OpenAI. Project code and original Pulse assets are available under [MIT](LICENSE). The transformed Microsoft Fluent Emoji Animated clips retain their [separate MIT notice](FLUENT-LICENSE.txt) and [upstream attribution](https://github.com/microsoft/fluentui-emoji-animated/tree/daa0365c09795789ed2bc6e8b228c97736cb6669). Third-party native avatar and pet artwork is not bundled.
