using System.Text;
using GeometryGame.Core.Abstractions;
using GeometryGame.Core.Models;
using GeometryGame.Core.Operations;

namespace GeometryGame.Core.Services;

/// <summary>
/// Параметры запуска графического интерфейса из командной строки.
/// </summary>
public sealed class GuiLaunchOptions
{
    public string? InitialMode { get; set; } // game, editor, settings
    public DifficultyLevel? Difficulty { get; set; }
    public OperationMode? OperationMode { get; set; }
    public AppTheme? Theme { get; set; }
    public int? Rounds { get; set; }
    public string? LoadStatePath { get; set; }
}

/// <summary>
/// Единый обработчик командной строки для Console- и WPF-приложений.
/// </summary>
public sealed class CliCommandHandler
{
    private readonly IShapeRepository _repository;
    private readonly ISettingsStore _settingsStore;

    public CliCommandHandler(IShapeRepository repository, ISettingsStore settingsStore)
    {
        _repository = repository;
        _settingsStore = settingsStore;
    }

    /// <summary>
    /// Возвращает true, если аргументы содержат консольную команду (без запуска GUI).
    /// </summary>
    public static bool IsHeadlessCommand(string[] args)
    {
        if (args.Length == 0) return false;
        string[] headlessFlags = ["--help", "-h", "/?", "--list", "--encode", "--decode", "--eval", "--transform", "--export", "--reset-shapes"];
        return args.Any(a => headlessFlags.Contains(a, StringComparer.OrdinalIgnoreCase));
    }

    public static GuiLaunchOptions ParseGuiOptions(string[] args)
    {
        var opts = new GuiLaunchOptions();
        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i].ToLowerInvariant())
            {
                case "--mode" when i + 1 < args.Length:
                    opts.InitialMode = args[++i].ToLowerInvariant();
                    break;
                case "--difficulty" when i + 1 < args.Length:
                    if (Enum.TryParse<DifficultyLevel>(args[++i], true, out var diff))
                        opts.Difficulty = diff;
                    break;
                case "--ops" when i + 1 < args.Length:
                    opts.OperationMode = args[++i].ToLowerInvariant() switch
                    {
                        "add" => OperationMode.AddOnly,
                        "sub" => OperationMode.SubtractOnly,
                        "basic" or "addsub" => OperationMode.AddAndSubtract,
                        "all" => OperationMode.AllOperations,
                        _ => null
                    };
                    break;
                case "--theme" when i + 1 < args.Length:
                    if (Enum.TryParse<AppTheme>(args[++i], true, out var theme))
                        opts.Theme = theme;
                    break;
                case "--rounds" when i + 1 < args.Length:
                    if (int.TryParse(args[++i], out int rounds))
                        opts.Rounds = Math.Clamp(rounds, 1, 50);
                    break;
                case "--load-state" when i + 1 < args.Length:
                    opts.LoadStatePath = args[++i];
                    break;
            }
        }
        return opts;
    }

    public (int ExitCode, string Output) Execute(string[] args)
    {
        if (args.Length == 0 || args.Any(a => a is "--help" or "-h" or "/?"))
            return (0, GetHelpText());

        try
        {
            string cmd = args[0].ToLowerInvariant();
            return cmd switch
            {
                "--list" => (0, FormatShapeList()),
                "--encode" => HandleEncode(args),
                "--decode" => HandleDecode(args),
                "--eval" => HandleEval(args),
                "--transform" => HandleTransform(args),
                "--export" => HandleExport(args),
                "--reset-shapes" => HandleReset(),
                _ => (1, $"Неизвестная команда: {args[0]}\n\n{GetHelpText()}")
            };
        }
        catch (Exception ex)
        {
            return (2, $"Ошибка: {ex.Message}");
        }
    }

    public static string GetHelpText() =>
        """
        Игра «Геометрия» (.NET 10) — справка по параметрам командной строки
        ==================================================================

        Консольные команды (выполняются без открытия окна GUI):
          --help, -h, /?                         Показать эту справку
          --list                                 Вывести все фигуры из библиотеки
          --encode <сегменты через запятую>      Закодировать фигуру (например: --encode 3,4,5,6,7,8,9,10,11,12)
          --decode <код>                         Декодировать фигуру и вывести ASCII-схему (0b_..., 0x..., 0..65535)
          --eval <A> <op> <B>                    Вычислить операцию над фигурами (op: +, -, ^/xor, &/and)
          --transform <код> <rot90|fliph|flipv|invert>
                                                 Применить геометрическое преобразование к фигуре
          --export <путь.json>                   Экспортировать библиотеку фигур в JSON
          --reset-shapes                         Сбросить библиотеку фигур к стандартному набору

        Параметры запуска графического интерфейса (WPF):
          --mode <game|editor|settings>          Открыть нужный режим сразу при запуске
          --difficulty <easy|medium|hard>        Установить уровень сложности
          --ops <add|sub|basic|all>              Набор операций (basic = + и -, all = +, -, XOR, AND)
          --theme <warmwood|light|dark>          Выбрать тему оформления
          --rounds <1..50>                       Количество раундов в партии
          --load-state <путь.json>               Восстановить сохранённое состояние приложения

        Примеры:
          GeometryGame.Cli --encode 3,4,5,6,7,8,9,10,11,12
          GeometryGame.Cli --decode 0b_0011_1111_1111_0000
          GeometryGame.Cli --eval 0b_0011_1111_1111_0000 - 0b_0011_1001_0110_1100
          GeometryGame.Cli --transform 0b_0011_1111_1111_0000 rot90
          GeometryGame.Wpf --mode editor --theme dark
        """;

    private string FormatShapeList()
    {
        var shapes = _repository.GetAll();
        var sb = new StringBuilder();
        sb.AppendLine($"Фигур в библиотеке: {shapes.Count}");
        sb.AppendLine(new string('-', 76));
        sb.AppendLine($"{"ID",-18} {"Binary",-24} {"Hex",-8} {"Сегм.",-6} Название");
        sb.AppendLine(new string('-', 76));
        foreach (var s in shapes)
        {
            sb.AppendLine($"{s.Id,-18} {s.BinaryCode,-24} {s.HexCode,-8} {s.Shape.FilledCount,-6} {s.Name}");
        }
        return sb.ToString().TrimEnd();
    }

    private static (int, string) HandleEncode(string[] args)
    {
        if (args.Length < 2)
            return (1, "Использование: --encode 3,4,5,6,7,8,9,10,11,12");

        var segments = args[1]
            .Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(int.Parse)
            .ToArray();

        var shape = GeometryShape.FromSegments(segments);
        return (0, FormatShapeDetails("Закодированная фигура", shape));
    }

    private static (int, string) HandleDecode(string[] args)
    {
        if (args.Length < 2)
            return (1, "Использование: --decode 0b_0011_1111_1111_0000");

        var shape = GeometryShape.Parse(args[1]);
        return (0, FormatShapeDetails("Декодированная фигура", shape));
    }

    private static (int, string) HandleEval(string[] args)
    {
        if (args.Length < 4)
            return (1, "Использование: --eval <A> <+|-|xor|and> <B>");

        var left = GeometryShape.Parse(args[1]);
        var strategy = ShapeOperationRegistry.Parse(args[2]);
        var right = GeometryShape.Parse(args[3]);
        var result = strategy.Apply(left, right);

        var sb = new StringBuilder();
        sb.AppendLine($"Выражение: {left.ToBinaryLiteral()} {strategy.Symbol} {right.ToBinaryLiteral()}");
        sb.AppendLine($"Операция:  {strategy.DisplayName}");
        sb.AppendLine();
        sb.AppendLine(FormatShapeDetails("Результат", result));
        return (0, sb.ToString().TrimEnd());
    }

    private static (int, string) HandleTransform(string[] args)
    {
        if (args.Length < 3)
            return (1, "Использование: --transform <код> <rot90|fliph|flipv|invert>");

        var shape = GeometryShape.Parse(args[1]);
        string op = args[2].ToLowerInvariant();
        var transformed = op switch
        {
            "rot90" or "rotate" => shape.RotateClockwise(),
            "fliph" or "mirrorh" => shape.FlipHorizontal(),
            "flipv" or "mirrorv" => shape.FlipVertical(),
            "invert" or "not" => shape.Invert(),
            _ => throw new FormatException($"Неизвестное преобразование '{op}'.")
        };

        return (0, FormatShapeDetails($"Преобразование '{op}'", transformed));
    }

    private (int, string) HandleExport(string[] args)
    {
        if (args.Length < 2)
            return (1, "Использование: --export shapes_export.json");

        _repository.ExportToFile(args[1]);
        return (0, $"Библиотека фигур экспортирована в файл: {Path.GetFullPath(args[1])}");
    }

    private (int, string) HandleReset()
    {
        _repository.ResetToDefaults();
        return (0, $"Библиотека сброшена. Восстановлено фигур: {_repository.GetAll().Count}");
    }

    private static string FormatShapeDetails(string title, GeometryShape shape)
    {
        var sb = new StringBuilder();
        sb.AppendLine(title);
        sb.AppendLine($"  Binary:   {shape.ToBinaryLiteral()}");
        sb.AppendLine($"  Hex:      {shape.ToHexLiteral()}");
        sb.AppendLine($"  Decimal:  {shape.Mask}");
        sb.AppendLine($"  Сегменты: {(shape.IsEmpty ? "(пусто)" : string.Join(", ", shape.GetFilledSegments()))}");
        sb.AppendLine(shape.ToAsciiArt());
        return sb.ToString().TrimEnd();
    }
}
