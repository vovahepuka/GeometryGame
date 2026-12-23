namespace GeometryGame.Core.Models;

/// <summary>
/// Пользовательские настройки приложения, сохраняемые в JSON.
/// </summary>
public class GameSettings
{
    public AppTheme Theme { get; set; } = AppTheme.WarmWood;
    public ShapeColorScheme ShapeColor { get; set; } = ShapeColorScheme.Terracotta;
    public DifficultyLevel Difficulty { get; set; } = DifficultyLevel.Medium;
    public OperationMode OperationMode { get; set; } = OperationMode.AddAndSubtract;
    public int TotalRounds { get; set; } = 5;
    public int TimePerRoundSeconds { get; set; } = 45;
    public bool ShowSegmentNumbersInEditor { get; set; } = true;
    public bool ShowBinaryHintInGame { get; set; } = false;
    public bool EnableSound { get; set; } = true;
    public bool EnableThreeOperandOnHard { get; set; } = true;
    public int HighScore { get; set; } = 0;

    public GameSettings Clone() => new()
    {
        Theme = Theme,
        ShapeColor = ShapeColor,
        Difficulty = Difficulty,
        OperationMode = OperationMode,
        TotalRounds = TotalRounds,
        TimePerRoundSeconds = TimePerRoundSeconds,
        ShowSegmentNumbersInEditor = ShowSegmentNumbersInEditor,
        ShowBinaryHintInGame = ShowBinaryHintInGame,
        EnableSound = EnableSound,
        EnableThreeOperandOnHard = EnableThreeOperandOnHard,
        HighScore = HighScore
    };
}
