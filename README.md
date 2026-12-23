# Игра «Геометрия» (.NET 10 / C#)

Учебный проект №35 — логико-геометрическая игра (по мотивам «Викиум») с интерактивным **редактором фигур для разработчика**, **16-битным кодированием**, библиотекой классов, **WPF-интерфейсом**, **консольным клиентом (CLI)** и набором **xUnit-тестов**.

## Структура репозитория

```text
GeometryGame/
├── GeometryGame.sln
├── README.md
├── demo.ipynb                         # Jupyter Notebook с примерами запуска CLI
├── src/
│   ├── GeometryGame.Core/             # Переиспользуемая библиотека классов (net10.0)
│   │   ├── Models/                    # GeometryShape, NamedShape, GameSettings, модели раунда
│   │   ├── Abstractions/              # Интерфейсы: IShapeRepository, IGameEngine и др.
│   │   ├── Operations/                # Наследование и полиморфизм: +, −, XOR (⊕), AND (∩)
│   │   └── Services/                  # Каталог, JSON-хранилища, генератор, движок, CLI
│   ├── GeometryGame.Wpf/              # Графический интерфейс WPF (net10.0-windows)
│   │   ├── Controls/ShapeCanvas.cs    # Интерактивный векторный холст 2×2×4 треугольников
│   │   ├── Themes/ThemePalette.cs     # Темы (WarmWood / Light / Dark) и цвета фигур
│   │   └── Views/                     # MainWindow (Игра | Редактор | Настройки), HelpWindow (F1)
│   └── GeometryGame.Cli/              # Консольное приложение (повторное использование Core)
└── tests/
    └── GeometryGame.Tests/            # Модульные тесты (xUnit, 12/12 пройдены)
```

## 16-битное кодирование фигур

Фигура представляет собой сетку **2×2** квадратов, каждый из которых разбит двумя диагоналями на **4 треугольника** (всего **16 сегментов**, нумерация `1..16` от старшего бита к младшему):

- Верхний левый квадрат: `1` (левый), `2` (верхний), `3` (правый), `4` (нижний)
- Верхний правый квадрат: `5..8`
- Нижний левый квадрат: `9..12`
- Нижний правый квадрат: `13..16`

Пример из условия проекта (сегменты `3, 4, 5, 6, 7, 8, 9, 10, 11, 12`):
- Binary: `0b_0011_1111_1111_0000`
- Hex: `0x3FF0`
- Decimal: `16368`

## Возможности и усложнения

- **Редактор фигур (для разработчика)**: клик по любому треугольнику, отображение номеров `1..16`, живой вывод Binary / Hex / Decimal, ввод кода вручную, копирование в буфер, поворот на `90°`, зеркалирование (`↔`, `↕`), инверсия, сохранение в JSON-библиотеку, экспорт и импорт JSON.
- **Игра**: сложение (`+`), вычитание (`−`), а также расширенные режимы — симметрическая разность (`⊕` / XOR) и пересечение (`∩` / AND).
- **Уровни сложности**: `Easy` (4 варианта), `Medium` (6 вариантов), `Hard` (9 вариантов + выражения из 3 фигур + случайные повороты и отражения).
- **Настройки**: темы `WarmWood`, `Light`, `Dark`; цветовые схемы фигур (`Terracotta`, `Cobalt`, `Emerald`, `Amber`, `Violet`); число раундов, таймер, подсказка двоичной формулы, звук, сохранение рекорда.
- **Событийная модель**: `GameEngine` полностью отделён от UI и генерирует события `QuestionChanged`, `AnswerEvaluated`, `TimerTicked`, `SessionFinished`, `SettingsChanged`.

## Горячие клавиши (WPF)

| Клавиша | Действие |
|---|---|
| `F1` | Открыть справку по управлению и параметрам CLI |
| `1` .. `9` | Выбрать вариант ответа |
| `Enter` / `Space` | Следующий раунд (после ответа) |
| `Ctrl + N` | Начать новую игру |
| `Ctrl + S` | Сохранить состояние приложения в JSON-файл |
| `Ctrl + O` | Загрузить состояние приложения из JSON-файла |
| `Ctrl + 1` / `2` / `3` | Переключить вкладку: Игра / Редактор / Настройки |
| `Ctrl + E` | Быстрый переход в редактор фигур |
| `Ctrl + R` | Повернуть фигуру на 90° (в редакторе) |
| `Ctrl + L` | Очистить поле редактора |

## Сборка, тесты и запуск

```powershell
# Сборка всего решения
dotnet build GeometryGame.sln

# Запуск модульных тестов
dotnet test tests/GeometryGame.Tests/GeometryGame.Tests.csproj

# Запуск графического интерфейса (WPF)
dotnet run --project src/GeometryGame.Wpf/GeometryGame.Wpf.csproj

# Запуск WPF с параметрами командной строки
dotnet run --project src/GeometryGame.Wpf/GeometryGame.Wpf.csproj -- --mode game --difficulty hard --ops all --theme dark --rounds 5
```

## Примеры CLI-команд

```powershell
# Справка
dotnet run --project src/GeometryGame.Cli/GeometryGame.Cli.csproj -- --help

# Кодирование эталонной фигуры
dotnet run --project src/GeometryGame.Cli/GeometryGame.Cli.csproj -- --encode 3,4,5,6,7,8,9,10,11,12

# Декодирование и ASCII-визуализация
dotnet run --project src/GeometryGame.Cli/GeometryGame.Cli.csproj -- --decode 0b_0011_1111_1111_0000

# Вычисление выражения (A - B, +, xor, and)
dotnet run --project src/GeometryGame.Cli/GeometryGame.Cli.csproj -- --eval 0b_0011_1111_1111_0000 - 0b_0011_1001_0110_1100

# Преобразование (rot90, fliph, flipv, invert)
dotnet run --project src/GeometryGame.Cli/GeometryGame.Cli.csproj -- --transform 0b_0011_1111_1111_0000 rot90

# Список всех фигур в библиотеке
dotnet run --project src/GeometryGame.Cli/GeometryGame.Cli.csproj -- --list

# Интерактивная консольная игра
dotnet run --project src/GeometryGame.Cli/GeometryGame.Cli.csproj -- --quiz --rounds 3
```
