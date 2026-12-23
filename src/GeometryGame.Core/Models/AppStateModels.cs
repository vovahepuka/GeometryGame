namespace GeometryGame.Core.Models;

/// <summary>
/// Снимок текущего вопроса для сериализации состояния игры.
/// </summary>
public class GameQuestionSnapshot
{
    public List<ushort> OperandMasks { get; set; } = [];
    public List<ShapeOperation> Operations { get; set; } = [];
    public ushort CorrectAnswerMask { get; set; }
    public List<ushort> OptionMasks { get; set; } = [];
    public int CorrectOptionIndex { get; set; }
    public string PromptText { get; set; } = string.Empty;
    public string FormulaText { get; set; } = string.Empty;
    public DifficultyLevel Difficulty { get; set; }

    public static GameQuestionSnapshot FromQuestion(GameQuestion q) => new()
    {
        OperandMasks = q.Operands.Select(o => o.Mask).ToList(),
        Operations = q.Operations.ToList(),
        CorrectAnswerMask = q.CorrectAnswer.Mask,
        OptionMasks = q.Options.Select(o => o.Mask).ToList(),
        CorrectOptionIndex = q.CorrectOptionIndex,
        PromptText = q.PromptText,
        FormulaText = q.FormulaText,
        Difficulty = q.Difficulty
    };

    public GameQuestion ToQuestion() => new()
    {
        Operands = OperandMasks.Select(m => new GeometryShape(m)).ToList(),
        Operations = Operations.ToList(),
        CorrectAnswer = new GeometryShape(CorrectAnswerMask),
        Options = OptionMasks.Select(m => new GeometryShape(m)).ToList(),
        CorrectOptionIndex = CorrectOptionIndex,
        PromptText = PromptText,
        FormulaText = FormulaText,
        Difficulty = Difficulty
    };
}

/// <summary>
/// Снимок состояния активной игровой сессии.
/// </summary>
public class GameSessionSnapshot
{
    public bool IsSessionActive { get; set; }
    public int CurrentRound { get; set; }
    public int TotalRounds { get; set; }
    public int Score { get; set; }
    public int CurrentStreak { get; set; }
    public int BestStreak { get; set; }
    public int CorrectAnswers { get; set; }
    public int WrongAnswers { get; set; }
    public int Timeouts { get; set; }
    public bool RoundAnswered { get; set; }
    public int RemainingSeconds { get; set; }
    public GameQuestionSnapshot? CurrentQuestion { get; set; }
    public GameSettings Settings { get; set; } = new();
}

/// <summary>
/// Полное сохраняемое состояние работающего приложения (игра + редактор + настройки + режим).
/// </summary>
public class AppStateSnapshot
{
    public DateTime SavedAtUtc { get; set; } = DateTime.UtcNow;
    public string ActiveMode { get; set; } = "game";
    public ushort EditorShapeMask { get; set; }
    public string EditorShapeName { get; set; } = string.Empty;
    public string EditorShapeCategory { get; set; } = "Пользовательские";
    public GameSessionSnapshot GameState { get; set; } = new();
}
