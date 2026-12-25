using System.Text;
using GeometryGame.Core.Models;
using GeometryGame.Core.Operations;
using GeometryGame.Core.Services;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

var repository = new JsonShapeRepository();
var settingsStore = new JsonSettingsStore();

if (args.Length > 0 && string.Equals(args[0], "--quiz", StringComparison.OrdinalIgnoreCase))
{
    RunConsoleQuiz(repository, settingsStore, args);
    return 0;
}

var handler = new CliCommandHandler(repository, settingsStore);
var (exitCode, output) = handler.Execute(args);
Console.WriteLine(output);

if (args.Length == 0)
{
    Console.WriteLine();
    Console.WriteLine("Дополнительный режим для консоли: GeometryGame.Cli --quiz [--rounds 3]");
}

return exitCode;

static void RunConsoleQuiz(JsonShapeRepository repository, JsonSettingsStore settingsStore, string[] args)
{
    // Используем временное обёртку над хранилищем настроек, чтобы CLI-параметры (--rounds, --difficulty)
    // не перезаписывали пользовательские настройки графического интерфейса в settings.json.
    var tempSettingsStore = new InMemorySettingsStore(settingsStore.Load());
    var engine = new GameEngine(repository, tempSettingsStore);
    var opts = CliCommandHandler.ParseGuiOptions(args);
    var settings = engine.Settings.Clone();
    if (opts.Difficulty.HasValue) settings.Difficulty = opts.Difficulty.Value;
    if (opts.OperationMode.HasValue) settings.OperationMode = opts.OperationMode.Value;
    settings.TotalRounds = opts.Rounds ?? 3;
    engine.UpdateSettings(settings);

    Console.WriteLine("=== Игра «Геометрия» — консольный режим (демонстрация GeometryGame.Core) ===");
    Console.WriteLine($"Сложность: {settings.Difficulty}, Раундов: {settings.TotalRounds}");
    Console.WriteLine();

    engine.SessionFinished += (_, summary) =>
    {
        Console.WriteLine("====================================");
        Console.WriteLine($"Игра окончена! Счёт: {summary.FinalScore} | Точность: {summary.AccuracyPercent}%");
        Console.WriteLine($"Правильно: {summary.CorrectAnswers}/{summary.TotalRounds}, Лучшая серия: {summary.BestStreak}");
        if (summary.IsNewHighScore) Console.WriteLine("Новый рекорд!");
    };

    engine.StartNewSession();
    while (engine.IsSessionActive && engine.CurrentQuestion is not null)
    {
        var q = engine.CurrentQuestion;
        Console.WriteLine($"--- Раунд {engine.CurrentRound} из {engine.TotalRounds} | Очки: {engine.Score} ---");
        Console.WriteLine(q.PromptText);
        Console.WriteLine($"Формула: {q.FormulaText}");
        Console.WriteLine();
        for (int i = 0; i < q.Operands.Count; i++)
        {
            if (i > 0)
                Console.WriteLine($"Операция: {ShapeOperationRegistry.Get(q.Operations[i - 1])}");
            Console.WriteLine($"Операнд {i + 1} ({q.Operands[i].ToBinaryLiteral()}):");
            Console.WriteLine(q.Operands[i].ToAsciiArt());
        }
        Console.WriteLine();
        Console.WriteLine("Варианты ответа:");
        for (int i = 0; i < q.Options.Count; i++)
        {
            Console.WriteLine($"  [{i + 1}] {q.Options[i].ToBinaryLiteral()}  ({q.Options[i].ToHexLiteral()})");
        }
        Console.Write($"Ваш выбор (1..{q.Options.Count}): ");
        string? line = Console.ReadLine();
        if (!int.TryParse(line, out int choice) || choice < 1 || choice > q.Options.Count)
        {
            Console.WriteLine("Некорректный ввод, засчитан пропуск.");
            engine.SubmitTimeout();
        }
        else
        {
            var eval = engine.SubmitAnswer(choice - 1);
            Console.WriteLine(eval.IsCorrect
                ? $"Верно! +{eval.PointsAwarded} очков."
                : $"Неверно. Правильный вариант: {eval.CorrectOptionIndex + 1} ({eval.CorrectAnswer.ToBinaryLiteral()}).");
        }
        Console.WriteLine();
        engine.NextRound();
    }
}

sealed class InMemorySettingsStore(GameSettings initial) : GeometryGame.Core.Abstractions.ISettingsStore
{
    private GameSettings _current = initial.Clone();
    public GameSettings Load() => _current.Clone();
    public void Save(GameSettings settings) => _current = settings.Clone();
}
