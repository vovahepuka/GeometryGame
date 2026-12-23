using GeometryGame.Core.Models;

namespace GeometryGame.Core.Abstractions;

/// <summary>
/// Стратегия бинарной операции над двумя геометрическими фигурами.
/// </summary>
public interface IShapeOperationStrategy
{
    ShapeOperation Operation { get; }
    string Symbol { get; }
    string DisplayName { get; }
    string PromptTemplate { get; }
    GeometryShape Apply(GeometryShape left, GeometryShape right);
}

/// <summary>
/// Репозиторий фигур (библиотека для редактора и игры).
/// </summary>
public interface IShapeRepository
{
    IReadOnlyList<NamedShape> GetAll();
    NamedShape? FindById(string id);
    NamedShape Save(NamedShape shape);
    bool Delete(string id);
    void ResetToDefaults();
    void ExportToFile(string filePath);
    int ImportFromFile(string filePath, bool overwriteExisting = false);
}

/// <summary>
/// Хранилище пользовательских настроек.
/// </summary>
public interface ISettingsStore
{
    GameSettings Load();
    void Save(GameSettings settings);
}

/// <summary>
/// Генератор игровых задач и правдоподобных дистракторов.
/// </summary>
public interface IQuestionGenerator
{
    GameQuestion GenerateQuestion(
        IReadOnlyList<NamedShape> shapePool,
        DifficultyLevel difficulty,
        OperationMode operationMode,
        bool allowThreeOperands = false);
}

/// <summary>
/// Контракт игрового движка (пригоден для Console, WPF, WinForms, Avalonia, MAUI, Web).
/// </summary>
public interface IGameEngine
{
    GameSettings Settings { get; }
    GameQuestion? CurrentQuestion { get; }
    int CurrentRound { get; }
    int TotalRounds { get; }
    int Score { get; }
    int CurrentStreak { get; }
    int BestStreak { get; }
    bool IsSessionActive { get; }
    int RemainingSeconds { get; }

    event EventHandler<GameQuestion>? QuestionChanged;
    event EventHandler<RoundEvaluationResult>? AnswerEvaluated;
    event EventHandler<int>? TimerTicked;
    event EventHandler<GameSessionSummary>? SessionFinished;
    event EventHandler<GameSettings>? SettingsChanged;

    void StartNewSession();
    RoundEvaluationResult SubmitAnswer(int selectedOptionIndex);
    RoundEvaluationResult SubmitTimeout();
    void NextRound();
    void TickSecond();
    void UpdateSettings(GameSettings newSettings);
    GameSessionSnapshot ExportState();
    void RestoreState(GameSessionSnapshot snapshot);
}
