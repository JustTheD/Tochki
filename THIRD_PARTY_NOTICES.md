# Права на код и материалы

MIT из LICENSE применяется к собственному коду, тестам, скриптам и документации проекта. Игра распространяется бесплатно для некоммерческого использования. У ресурсов и библиотек отдельные условия.

## В дистрибутиве

- [Microsoft .NET и WPF](https://github.com/dotnet/runtime), .NET Foundation и участники, ветка 10.0, MIT. Точные сборки указаны в Tochki.runtimeconfig.json. Сохранены Dotnet.txt и THIRD-PARTY-NOTICES.TXT в каталоге licenses (в исходниках assets/licenses).
- [Microsoft.Data.Sqlite и Core](https://www.nuget.org/packages/Microsoft.Data.Sqlite/10.0.5), Microsoft, 10.0.5, MIT, локальное хранилище. См. Microsoft.Data.Sqlite.txt.
- [SQLitePCLRaw](https://github.com/ericsink/SQLitePCL.raw), Eric Sink и SourceGear, bundle_e_sqlite3, core и provider.e_sqlite3 2.1.11, Apache-2.0, см. SQLitePCLRaw.txt. Нативная сборка [lib.e_sqlite3 3.50.3](https://www.nuget.org/packages/SQLitePCLRaw.lib.e_sqlite3/3.50.3) от SourceGear, © 2014–2025. Код [SQLite](https://sqlite.org/copyright.html) передан в общественное достояние.
- [NAudio](https://github.com/naudio/NAudio), Mark Heath и участники, Core и WinMM 2.4.0, MIT, воспроизведение WAV. См. NAudio.txt.
- Segoe UI и системные символы предоставляет Windows. Файлы шрифтов в комплект не входят.

## Содержание игры

Портреты, включая Сову Соню, взяты из исходного графического комплекта «Точки». Шесть дополнительных портретов всадника (rider1–rider6) созданы с помощью генератора изображений OpenAI по мотивам авторского макета. Звуковые эффекты синтезирует tools/effects.py. Уроки, тексты и позиции подготовлены для проекта. Иллюстрации документации основаны на игре. Эти ресурсы предоставлены для использования в составе игры. Отдельная свободная лицензия на них не предоставляется. Общая геометрия игры опирается на [описание правил](https://tensu.ru/rules/).

Речь — [Silero Models](https://github.com/snakers4/silero-models), snakers4 и команда Silero, [v5_6_ru](https://github.com/snakers4/silero-models/blob/master/models.yml), xenia и aidar. Русские тексты проекта с разметкой ударений озвучены локально, амплитуда нормализована, запись PCM 24 кГц. Модель и её веса в поставку не входят.

[Лицензия модели](https://github.com/snakers4/silero-models/blob/master/LICENSE) — CC BY-NC-SA 4.0. Разрешены некоммерческое использование и распространение с указанием авторства, ссылкой на лицензию, отметкой изменений и сохранением лицензии для адаптаций. Отдельного исключения для результата синтеза в лицензии нет. Проект распространяет записи voice/*.wav на тех же [условиях CC BY-NC-SA 4.0](https://creativecommons.org/licenses/by-nc-sa/4.0/), включая право на некоммерческое копирование и переработку. Текст в Silero-LICENSE.txt (в исходниках docs). Разрешения на коммерческую озвучку эта поставка не даёт.

## Только разработка

Версии и хеши NuGet закреплены в packages.lock.json. [VSTest](https://github.com/microsoft/vstest), Microsoft.NET.Test.Sdk, TestPlatform и CodeCoverage 17.14.1 от Microsoft и [Json.NET](https://github.com/JamesNK/Newtonsoft.Json) 13.0.3 Джеймса Ньютона-Кинга — MIT. [xUnit.net](https://github.com/xunit/xunit) 2.9.3, abstractions 2.0.3, analyzers 1.18.0, runner.visualstudio 3.1.5, James Newkirk, Brad Wilson и участники — Apache-2.0.

Вспомогательные инструменты устанавливаются отдельно. [Python](https://www.python.org/psf/license/) — PSF, [PyTorch](https://github.com/pytorch/pytorch/blob/v2.8.0/LICENSE) — BSD с дополнительными уведомлениями, [Vosk](https://github.com/alphacep/vosk-api) — Alpha Cephei, Apache-2.0.
