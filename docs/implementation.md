# Точки — текущая реализация

## Состояние
Локальная игра на C# и WPF для Windows x64, .NET 10. Собирается из Tochki.slnx.
[Приёмка](acceptance.md) · [Реальные окна](images/) · [Выпуск](release.md)

## Запуск и проверка
- Распакуйте artifacts/Tochki-win-x64.zip целиком, запустите Tochki.exe. См. [инструкцию](../Запуск.txt).
- Из корня проекта в Windows с SDK 10 — `dotnet restore --locked-mode`, `dotnet build -c Release`, `dotnet run --project Game -c Release`.
- Независимая регрессия — `dotnet test Tests -c Release`. TOCHKI_ASSETS задаёт путь к распакованному курсу.
- Классика — `python tools/compare_levels.py путь-к-прежнему-ZIP`. Тактика и парные игры — `dotnet run --project tools/Ladder -c Release -- 240`, для контроля добавьте `control`. Проверка экрана — `dotnet run --project Checks -c Release -- training`.
- Контент — `python tools/course.py`, затем `.venv\Scripts\python tools/voice.py` и `python tools/voice.py --check`. Окружение создаёт tools/Generate-Voice.ps1 с CPU PyTorch 2.8.0.
- Проверка произношения в .venv — после listen.py запустите `python tools/acoustic.py` и `python tools/check_audio.py`.
- Изолированные проверки — `dotnet run --project Checks -c Release -- drills`, затем с аргументами `drill-exe` и `synthetic`. Замеры — `dotnet run --project tools/Ladder -c Release -- voice` и `voice filled`.
- Сборка и SHA-256 — `python tools/release.py`. Отдельный locked restore для среды Windows, публикация во временную папку, self-contained, win-x64, без trimming.
- Приёмка ZIP — `python tools/verify.py`. Ещё сценарии — `dotnet run --project Checks -c Release -- coach`, затем с аргументами `coach-exe`, `alerts` и `upgrade путь-к-прежнему-ZIP`. Для compat нужна уже изолированная копия.
- Стратегия — `dotnet run --project tools/Ladder -c Release -- strategy`. Дополнительные аргументы по отдельности — `control`, `large`, `time`, `time dense`.
- Тесты профилей используют временные каталоги. Для распознавания нужны vosk и .tools/vosk-model-small-ru-0.22, запуск `.venv\Scripts\python tools/listen.py`.

## Карта реализации
| Подсистема | Что есть сейчас | Где смотреть | Как проверить |
|---|---|---|---|
| Геометрия | Обход граней, расширение диагоналей через активные внешние углы, домики и перезахват | Core/Board.cs | Tests/Rules.cs |
| Ходы | Один движок для реальной и пробной позиции, копирование и повтор | Core/Board.cs, Core/Family.cs | A06, A07 |
| Сеанс | Загрузка, сохранение, отмена задач, сообщения об ошибках | Game/App.cs, Game/Dialogs.cs | Checks/Program.cs, Checks/Dialogs.cs |
| Профили | Выбор и смена одного из 14 портретов, имя, настройки, звёзды и рамки | Game/Menu.cs | A07, B03 |
| Поле | Рисование, привязка, масштабирование, мини-карта и анимация | Game/Paper.cs | Checks/Program.cs, Camera |
| Матч | Подтверждение игроков, итог при сохранении или заполнении поля, кубок с учётом Calm, разбор и реванш | Game/Play.cs, Game/Dialogs.cs | Checks/Dialogs.cs, Checks/External.cs |
| Школа | После показа игрок проходит все пары ходов с подсветкой, затем самостоятельно на отражённом поле. В «Задачках» тот же путь. Ошибку можно исправить на месте, красные отвечают и на вилку, и при размене | Core/School.cs, Game/LessonView.cs | Checks/Program.cs, PlayRoute и ContinueFork |
| Задачки | Текущий и пройденные уроки с вариантами, личные моменты, сначала нерешённые, переход к следующей и повтор | Core/Practice.cs, Game/History.cs, Game/LessonView.cs | Checks/Practice.cs, REG-01–10 |
| Контент | Генерация позиций, отражений и реплик | tools/course.py, assets/course.json, examples/voice.ru.json | Tests/SchoolTests.cs |
| Тактика | Проверка цели, перебор ответов на вилку и эталонные алгоритмы | Core/School.cs | B01, C01, C02 |
| Тренировка | Десять уровней, стиль и предупреждения по профилю и уровню. Размер по игроку (16 × 12, общие пресеты, 4–200), продолжение и реванш сохраняют поле матча | Core/Family.cs, Game/Training.cs, Game/TrainingSize.cs | Tests/TrainingTests.cs, Checks/Training.cs |
| Стратегия | Уровни 8–10, углубление с отсечениями, разница очков, отмена и резерв | Core/Strategy.cs, Game/Training.cs | Tests/StrategyTests.cs, tools/Ladder/Arena.cs |
| Навыки | Первые решения, повтор, отдельные игровые события, совет и серия из трёх задач | Core/Coach.cs, Game/Skills.cs | Tests/CoachTests.cs, Checks/Coach.cs |
| Приёмы | Две цели, показ, отработка с ответами Rival, нумерованный повтор, серии и ошибки профиля | Core/Drills.cs, Game/Catalog.cs, Game/Episode.cs | Tests/DrillTests.cs, Checks/Drills.cs |
| Свободный бой | Выбор среди близких кандидатов только при заданной теме | Core/Thematic.cs, Game/Play.cs | P05, V05 |
| Комментарии | Угрозы на копии, проверка защиты, история реплик, интервал, настройки по игроку | Core/Comments.cs, Game/Play.cs, Game/AudioPanel.cs | Tests/VoiceTests.cs |
| Речь | Silero xenia и aidar, текст отдельно от spoken, словарь с контекстом, кэш по голосу | examples/tactics.ru.json, tools/phonetics.py, tools/voice.py | tools/stress.py, tools/acoustic.py |
| Звук | NAudio, один голос, повтор, пауза, восемь эффектов с приглушением | Game/Voice.cs, tools/effects.py | Checks/Program.cs, Checks/External.cs |
| Разбор | Момент до хода, личные задачи и сравнение двух веток после партии с перебором ответов | Core/Family.cs, Game/History.cs, Game/Compare.cs | B04, B06 |
| Прогресс | Лучшие звёзды только за уроки, события приёмов общие с практикой, уникальные по ID игрока | Core/Family.cs | B03, C02 |
| Дистрибутив | EXE со значком, без данных и отладочных файлов | Game/Tochki.csproj, tools/package.py | Checks/External.cs |

## Данные и совместимость
- По умолчанию data/family.sqlite рядом с EXE. Выбранная при ошибке папка действует на текущий запуск.
- Схема SQLite 3, снимок family в library и уникальная пара game/num в moves. Запись одной транзакцией с проверкой ревизии.
- При переходе со схемы 1 или 2 создаётся резервная копия. Неизвестная версия отклоняется. Проверки Migration и A10BadDb.
- Правила 1, старт empty-red, очередь из числа ходов. Replay сверяет счёт. Имена и портреты в партии сохраняются на момент старта.
- Решения в Events — practice/ID, practice/ID/solo, solved/партия/ход. Прежние fixed/партия/ход тоже считаются решёнными. Старые повторы без событий восстановить нельзя.
- У Match без BotFormat или с 1 поле Bot хранит −1 для семьи и 0/1/2 для ступеней 1/8/10. Формат 2 хранит ID 101–110. Неизвестный соперник доступен для просмотра. Player.TrainingId и Warnings по ID уровня не меняют архив.
- Player.Training хранит очередь Setup с seed, версией правил, уровнем, ходами и фазой. Mistakes, Episodes и Mastery отделены от Stars. Theme у Match включает тематическую игру.
- Player.Skills хранит уникальные по профилю и позиции или ходу события в снимке SQLite. Стиль матча фиксирует Match.Strategic. Старые игры классические, попытки задним числом не начисляются.
- Курс версии 1 и каталог voice/index.json поставляются вместе. Генератор сверяет SHA-256 модели и клипов.

## Ограничения
- Лимит хода 2,2 с. В стратегии на больших полях перебор выборочный. При отмене доступна последняя завершённая глубина или допустимый резерв.
- В партиях автоматически оцениваются только подтверждённые тактические эпизоды. Часть тем доступна только в упражнениях. Неполный анализ не даёт оценку.
- У размена горизонт два полухода. Для жертвы и ловушки доступен условный показ при отказе робота. В свободном бою тематический отбор ограничен 150 точками.
- Проверка речи автоматическая, без оценки интонации на слух.
- Windows проверена при 96 DPI, остальной масштаб смоделирован. A10 и REG-13 не завершены.

