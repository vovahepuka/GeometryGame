# ◆ Игра «Геометрия» (.NET 10 / C#)

![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/C%23-13-239120?logo=csharp&logoColor=white)
![WPF](https://img.shields.io/badge/GUI-WPF-0078D4?logo=windows&logoColor=white)
![Tests](https://img.shields.io/badge/xUnit_Tests-17%2F17_passed-16A34A)
![CLI](https://img.shields.io/badge/CLI_Checks-12%2F12_passed-16A34A)
![Release](https://img.shields.io/badge/Release-v1.0.0-D97706)

**Автор:** Саушкин Владимир, группа `241-327`

Учебный проект №35 — логико-геометрическая игра (по мотивам тренажёра «Викиум») с **редактором фигур для разработчика**, **16-битным двоичным кодированием**, переиспользуемой **библиотекой классов**, графическим интерфейсом **WPF**, консольным клиентом **CLI**, **сохранением и загрузкой состояния работающего приложения** и набором **xUnit-тестов**.

> **Быстрое скачивание готовых `.exe` (Windows x64, без установки .NET SDK):**
> перейдите в [**Releases → v1.0.0**](https://github.com/vovahepuka/GeometryGame/releases/tag/v1.0.0) и скачайте `GeometryGame.Wpf.exe` (GUI) и/или `GeometryGame.Cli.exe` (CLI).

---

## Содержание

1. [Скриншоты](#скриншоты)
2. [Быстрый запуск](#быстрый-запуск)
3. [16-битное кодирование фигур](#16-битное-кодирование-фигур)
4. [Архитектура и ООП](#архитектура-и-ооп)
5. [Структура репозитория](#структура-репозитория)
6. [Возможности приложения](#возможности-приложения)
7. [Горячие клавиши (WPF)](#горячие-клавиши-wpf)
8. [Параметры командной строки (CLI и WPF)](#параметры-командной-строки-cli-и-wpf)
9. [Сборка, тесты и публикация `.exe`](#сборка-тесты-и-публикация-exe)
10. [Результаты тестирования](#результаты-тестирования)

---

## Скриншоты

### Игровой режим (уровень `Hard`, выражение из 3 фигур и 9 вариантов ответа)
![Игровой режим — 3 операнда и 9 вариантов](docs/screenshots/game.png)

### Проверка ответа (подсветка результата, очки и серия)
![Подсветка ответа в игре](docs/screenshots/game-feedback.png)

### Редактор фигур (для разработчика) и библиотека JSON
![Редактор фигур](docs/screenshots/editor.png)

### Настройки (темы, цвета фигур, сложность, операции, таймер)
![Настройки приложения](docs/screenshots/settings.png)

### Справка по `F1` (схема кодирования, горячие клавиши, CLI)
![Окно справки F1](docs/screenshots/help.png)

---

## Быстрый запуск

### Вариант 1: готовые `.exe` (Windows x64, ничего устанавливать не нужно)
Скачайте со страницы [Releases v1.0.0](https://github.com/vovahepuka/GeometryGame/releases/tag/v1.0.0):
- **`GeometryGame.Wpf.exe`** — графический интерфейс (~133 MB, self-contained).
- **`GeometryGame.Cli.exe`** — консольная утилита (~36 MB, self-contained).

> **Примечание Windows SmartScreen:** поскольку `.exe` не подписан платным сертификатом, при первом запуске скачанного из браузера файла Windows может показать предупреждение. Нажмите **«Подробнее» → «Выполнить в любом случае»** (или ПКМ по файлу → **Свойства** → галочка **«Разблокировать»**).

### Вариант 2: из исходников (нужен .NET 10 SDK)
```powershell
git clone https://github.com/vovahepuka/GeometryGame.git
cd GeometryGame

# Сборка и запуск тестов
dotnet build GeometryGame.sln
dotnet test tests/GeometryGame.Tests/GeometryGame.Tests.csproj

# Запуск графического интерфейса (WPF, Windows)
dotnet run --project src/GeometryGame.Wpf/GeometryGame.Wpf.csproj

# Запуск консольного приложения (Windows / Linux / macOS)
dotnet run --project src/GeometryGame.Cli/GeometryGame.Cli.csproj -- --help
```

### Вариант 3: Visual Studio 2026
1. Откройте `GeometryGame.sln`.
2. Выберите `GeometryGame.Wpf` → ПКМ → **Назначить запускаемым проектом**.
3. Нажмите **F5**.

---

## 16-битное кодирование фигур

Фигура представляет собой сетку **2×2** малых квадратов, каждый из которых разбит двумя диагоналями на **4 треугольника** (итого **16 сегментов**). Каждый сегмент соответствует одному биту числа `ushort` от старшего (MSB) к младшему (LSB):

| Квадрат сетки 2×2 | Левый | Верхний | Правый | Нижний |
|---|---:|---:|---:|---:|
| Верхний левый | `1` | `2` | `3` | `4` |
| Верхний правый | `5` | `6` | `7` | `8` |
| Нижний левый | `9` | `10` | `11` | `12` |
| Нижний правый | `13` | `14` | `15` | `16` |

Формула бита: `1 << (16 - segmentNumber)`.

**Эталонный пример из задания** (закрашены сегменты `3, 4, 5, 6, 7, 8, 9, 10, 11, 12`):
- **Binary:** `0b_0011_1111_1111_0000`
- **Hex:** `0x3FF0`
- **Decimal:** `16368`

```text
┌───────┬───────┐
│ \ . / │ \ # / │   ← квадрат TL (0011) | квадрат TR (1111)
│ . × # │ # × # │
│ / # \ │ / # \ │
├───────┼───────┤
│ \ # / │ \ . / │   ← квадрат BL (1111) | квадрат BR (0000)
│ # × # │ . × . │
│ / # \ │ / . \ │
└───────┴───────┘
```

Битовые операции над фигурами:
- **Сложение (`+`)**: `A | B`
- **Вычитание (`−`)**: `A & ~B`
- **Симметрическая разность (`⊕` / XOR)**: `A ^ B`
- **Пересечение (`∩` / AND)**: `A & B`
- **Инверсия (`~`)**: `~A`

---

## Архитектура и ООП

Вся предметная логика вынесена в отдельную библиотеку классов **`GeometryGame.Core`** без зависимостей от UI. Она повторно используется в `GeometryGame.Wpf`, `GeometryGame.Cli` и `GeometryGame.Tests` (и может быть подключена к WinForms, Avalonia, MAUI или Web):

```mermaid
flowchart TD
    Core["GeometryGame.Core (net10.0)<br/>Модели, операции, генератор, движок, JSON, CLI"]
    Wpf["GeometryGame.Wpf (net10.0-windows)<br/>GUI: Игра, Редактор, Настройки, F1"]
    Cli["GeometryGame.Cli (net10.0)<br/>Консольный клиент и --quiz"]
    Tests["GeometryGame.Tests (net10.0)<br/>17 модульных и стресс-тестов xUnit"]

    Core --> Wpf
    Core --> Cli
    Core --> Tests
```

Используемые средства C# и паттерны:
- **Инкапсуляция и неизменяемые типы:** `readonly record struct GeometryShape` поверх `ushort` с перегрузкой операторов `|`, `-`, `^`, `&`, `~`.
- **Интерфейсы:** `IShapeOperationStrategy`, `IShapeRepository`, `ISettingsStore`, `IQuestionGenerator`, `IGameEngine`, `IAppStateStore`.
- **Наследование и полиморфизм (Стратегия):** `ShapeOperationBase` → `AdditionOperation`, `SubtractionOperation`, `SymmetricDifferenceOperation`, `IntersectionOperation` + реестр `ShapeOperationRegistry`.
- **Событийная модель:** `GameEngine` полностью отделён от UI и публикует события `QuestionChanged`, `AnswerEvaluated`, `TimerTicked`, `SessionFinished`, `SettingsChanged`.
- **Коллекции и LINQ:** `List<T>`, `IReadOnlyList<T>`, `Dictionary<TKey, TValue>`, `HashSet<T>` (гарантия уникальности вариантов ответа).

---

## Структура репозитория

```text
GeometryGame/
├── GeometryGame.sln
├── README.md
├── demo.ipynb                         # Jupyter Notebook с примерами запуска CLI
├── docs/
│   └── screenshots/                   # Актуальные скриншоты WPF-приложения
├── src/
│   ├── GeometryGame.Core/             # Библиотека классов (net10.0)
│   │   ├── Abstractions/              # Интерфейсы
│   │   ├── Models/                    # GeometryShape, NamedShape, GameSettings, AppStateSnapshot
│   │   ├── Operations/                # Иерархия операций +, −, XOR, AND
│   │   └── Services/                  # Каталог, JSON-хранилища, генератор, движок, CLI
│   ├── GeometryGame.Wpf/              # Графический интерфейс WPF (net10.0-windows)
│   │   ├── Controls/ShapeCanvas.cs    # Векторный холст 2×2×4 треугольников (StreamGeometry)
│   │   ├── Themes/ThemePalette.cs     # Темы WarmWood / Light / Dark и цвета фигур
│   │   └── Views/                     # MainWindow и HelpWindow (F1)
│   └── GeometryGame.Cli/              # Консольное приложение (повторное использование Core)
└── tests/
    └── GeometryGame.Tests/            # xUnit-тесты (GeometryGameTests + StressAndEdgeCaseTests)
```

---

## Возможности приложения

- **Редактор фигур (для разработчика):**
  - интерактивный клик по любому из 16 треугольников с подсветкой при наведении;
  - переключатели номеров `1..16` и сетки;
  - живой вывод `Binary`, `Hex`, `Decimal` и списка активных сегментов;
  - ручной ввод кода (`0b_...`, `0x...`, decimal) и копирование в буфер обмена;
  - преобразования: поворот `90°`, отражение `↔`, отражение `↕`, инверсия, заполнение, очистка;
  - сохранение/обновление/удаление фигур в JSON-библиотеке (`shapes.json`), экспорт/импорт/сброс.
- **Игра:**
  - сложение (`+`), вычитание (`−`), а также расширенные операции `XOR (⊕)` и `AND (∩)`;
  - 3 уровня сложности: `Easy` (4 варианта), `Medium` (6 вариантов), `Hard` (9 вариантов, выражения из 3 фигур, случайные повороты и отражения);
  - умная генерация дистракторов (ошибочные операции, повороты/отражения правильного ответа, мутации 1–2 бит);
  - таймер, очки (база за сложность + бонус за скорость + бонус за серию), сохранение рекорда.
- **Сохранение и загрузка состояния приложения:**
  - сохранение текущего состояния работающего приложения в JSON (`Ctrl+S`): активный режим, фигура в редакторе, настройки, номер раунда, текущий вопрос, очки, серия и таймер;
  - восстановление состояния из файла (`Ctrl+O`) или через параметр запуска `--load-state <путь.json>`.
- **Пользовательские настройки (`settings.json`):**
  - 3 темы: `WarmWood`, `Light`, `Dark`;
  - 5 цветовых схем фигур: `Terracotta`, `Cobalt`, `Emerald`, `Amber`, `Violet` (автоматически применяются и к миниатюрам библиотеки);
  - число раундов (`1..50`), время на раунд (`10..300` сек), режим операций, подсказка двоичной формулы, звук.

---

## Горячие клавиши (WPF)

| Клавиша | Действие |
|---|---|
| `F1` | Открыть окно справки (схема кодирования, клавиши, параметры CLI) |
| `1` .. `9` | Выбрать вариант ответа в режиме «Игра» |
| `Enter` / `Space` | Перейти к следующему раунду (после ответа) |
| `Ctrl + N` | Начать новую игру |
| `Ctrl + S` | Сохранить состояние приложения в JSON-файл |
| `Ctrl + O` | Загрузить состояние приложения из JSON-файла |
| `Ctrl + 1` / `2` / `3` | Переключить вкладку: Игра / Редактор / Настройки |
| `Ctrl + E` | Быстро открыть редактор фигур |
| `Ctrl + R` | Повернуть фигуру на 90° (в редакторе) |
| `Ctrl + L` | Очистить поле редактора |
| `Esc` | Закрыть окно справки |

---

## Параметры командной строки (CLI и WPF)

Интерактивные примеры собраны в Jupyter Notebook: **[demo.ipynb](demo.ipynb)**.

### Консольные команды (`GeometryGame.Cli.exe` / `GeometryGame.Wpf.exe`)

| Команда | Описание |
|---|---|
| `--help`, `-h`, `/?` | Вывести справку |
| `--list` | Показать все фигуры из библиотеки |
| `--encode 3,4,5,6,7,8,9,10,11,12` | Закодировать фигуру и вывести ASCII-схему |
| `--decode 0b_0011_1111_1111_0000` | Декодировать код (`0b_...`, `0x...` или decimal) |
| `--eval <A> <op> <B>` | Вычислить выражение (`op`: `+`, `-`, `xor`/`^`, `and`/`&`) |
| `--transform <код> <rot90\|fliph\|flipv\|invert>` | Применить геометрическое преобразование |
| `--export <путь.json>` | Экспортировать библиотеку фигур в JSON |
| `--reset-shapes` | Сбросить библиотеку к встроенному набору |
| `--quiz [--rounds 3]` | Запустить интерактивную игру в консоли (не перезаписывает `settings.json`) |

### Параметры запуска WPF GUI

```powershell
GeometryGame.Wpf.exe --mode game --difficulty hard --ops all --theme dark --rounds 5
GeometryGame.Wpf.exe --mode editor --theme warmwood
GeometryGame.Wpf.exe --load-state my_save.json
```

---

## Сборка, тесты и публикация `.exe`

```powershell
# Сборка всего решения (Debug)
dotnet build GeometryGame.sln

# Запуск всех xUnit-тестов
dotnet test tests/GeometryGame.Tests/GeometryGame.Tests.csproj

# Сборка автономных Release .exe (Windows x64, single-file)
dotnet publish src/GeometryGame.Wpf/GeometryGame.Wpf.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o release/Wpf
dotnet publish src/GeometryGame.Cli/GeometryGame.Cli.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -o release/Cli
```

---

## Результаты тестирования

- **Сборка:** `dotnet build GeometryGame.sln` — `0` предупреждений, `0` ошибок.
- **Модульные и стресс-тесты (`dotnet test`):** **17 / 17 пройдено (`184 ms`)**, включая генерацию **1200 вопросов** по всем комбинациям `DifficultyLevel × OperationMode`, проверку таймаутов/сброса серии, CRUD/экспорт/импорт `JsonShapeRepository`, граничные значения `0`/`65535` и сохранение/загрузку состояния приложения.
- **CLI-проверки релизного `GeometryGame.Cli.exe`:** **12 / 12 пройдено** (`--help`, `--list`, `--encode`, `--decode`, `--eval`, `--transform`, `--export`, обработка невалидных аргументов, `--quiz`, изоляция `settings.json`).
- **Живое GUI-тестирование релизного `GeometryGame.Wpf.exe`:** проверены все экраны (**Игра `Hard`**, **подсветка ответа**, **Редактор**, **поворот `90°`**, **Настройки**, **Справка `F1`**); найдены и исправлены **7 визуальных багов**.
