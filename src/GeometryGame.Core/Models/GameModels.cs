namespace GeometryGame.Core.Models;

/// <summary>
/// Вопрос (задача) одного раунда игры. Поддерживает 2 или 3 операнда.
/// </summary>
public class GameQuestion
{
    public IReadOnlyList<GeometryShape> Operands { get; init; } = [];
    public IReadOnlyList<ShapeOperation> Operations { get; init; } = [];
    public GeometryShape CorrectAnswer { get; init; }
    public IReadOnlyList<GeometryShape> Options { get; init; } = [];
    public int CorrectOptionIndex { get; init; }
    public string PromptText { get; init; } = string.Empty;
    public string FormulaText { get; init; } = string.Empty;
    public DifficultyLevel Difficulty { get; init; }
}

/// <summary>
/// Результат ответа игрока на один раунд.
/// </summary>
public record RoundEvaluationResult(
    int RoundNumber,
    bool IsCorrect,
    bool IsTimeout,
    int SelectedOptionIndex,
    int CorrectOptionIndex,
    GeometryShape CorrectAnswer,
    int PointsAwarded,
    int TotalScore,
    int CurrentStreak,
    double ElapsedSeconds
);

/// <summary>
/// Итоговая статистика игровой сессии.
/// </summary>
public class GameSessionSummary
{
    public int TotalRounds { get; init; }
    public int CorrectAnswers { get; init; }
    public int WrongAnswers { get; init; }
    public int Timeouts { get; init; }
    public int FinalScore { get; init; }
    public int BestStreak { get; init; }
    public int HighScore { get; init; }
    public bool IsNewHighScore { get; init; }
    public double AccuracyPercent => TotalRounds == 0 ? 0 : Math.Round(100.0 * CorrectAnswers / TotalRounds, 1);
    public DifficultyLevel Difficulty { get; init; }
    public OperationMode OperationMode { get; init; }
}
