# Pulse Island for Windows

Настраиваемая настольная капсула: часы, CPU/RAM, медиакнопки, таймер, секундомер, заметки, календарь и другие локальные виджеты. Правый клик открывает настройки темы, прозрачности, размера и расположения.


[**Скачать для Windows x64 / Download**](https://github.com/MortiRun/pulse-island/releases/tag/v0.38.0) · [Демо, 14 секунд / Demo](https://github.com/MortiRun/pulse-island/releases/download/v0.38.0/Pulse-Island-Portable-Reel.mp4) · [Сообщить об ошибке / Report a bug](https://github.com/MortiRun/pulse-island/issues)

Pulse Island is a free, open-source Windows desktop capsule for music controls, timers, a clock and CPU/RAM. Extract the portable ZIP and run `PulseIsland.exe`; right-click for settings. This preview is unsigned, and third-party Windows notifications are not guaranteed in portable mode.

## Сборка
Нужны Windows и .NET 10 SDK. Проверена сборка x64; ARM64 не проверялась.

```powershell
dotnet publish .\PulseIsland.csproj -c Release -r win-x64 --self-contained true -o out
```

Запустите `out\PulseIsland.exe`. Сборка из исходников не подписана. Не отключайте защиту Windows. Доступ к системным уведомлениям зависит от формата установки и разрешения Windows; локальное демо не проверяет уведомления других программ.

Реакция на клавиатуру выключена по умолчанию. Музыкальная анимация использует уровень звука, не записывая его. Это независимый проект, не продукт Microsoft или OpenAI.

## 0.38: локальное обновление облика
- Движок может заменить полностью подготовленный набор Dot без перезапуска, сохранив прежний при ошибке.
- Чтение выбора питомца из локальных настроек установленного Codex экспериментальное, включается вручную в контекстном меню. Pulse не входит в аккаунт и не читает переписку; по умолчанию используются обычные эмодзи.
- Приватная проверка облачного профиля, рендерер Codex, готовые изображения Dot и питомцев, местные пути автора и подписанные пакеты **не входят** в репозиторий. Для собственных кадров и интеграции см. [формат локальных наборов](COMPANIONS.md).

[Политика конфиденциальности](https://pulse-island-privacy.brainyaspen5.chatgpt.site)

## Лицензии
Код Pulse Island распространяется по [MIT](LICENSE). 12 преобразованных эмодзи из [Microsoft Fluent Emoji Animated](https://github.com/microsoft/fluentui-emoji-animated/tree/daa0365c09795789ed2bc6e8b228c97736cb6669) имеют [отдельное уведомление MIT](FLUENT-LICENSE.txt).
