using GeometryGame.Core.Abstractions;
using GeometryGame.Core.Models;

namespace GeometryGame.Core.Services;

/// <summary>
/// Игровой движок, полностью отделённый от графического интерфейса.
/// Сообщает о смене раунда, тиках таймера, результате ответа и завершении игры через события.
/// </summary>
public sealed class GameEngine : IGameEngine
{
    private readonly IShapeRepository _shapeRepository;
    private readonly ISettingsStore _settingsStore;
    private readonly IQuestionGenerator _questionGenerator;

    private int _correctAnswers;
    private int _wrongAnswers;
    private int _timeouts;
    private bool _roundAnswered;
    private DateTime _roundStartedUtc;

    public GameSettings Settings { get; private set; }
    public GameQuestion? CurrentQuestion { get; private set; }
    public int CurrentRound { get; private set; }
    public int TotalRounds => Settings.TotalRounds;
    public int Score { get; private set; }
    public int CurrentStreak { get; private set; }
    public int BestStreak { get; private set; }
    public bool IsSessionActive { get; private set; }
    public int RemainingSeconds { get; private set; }

    public event EventHandler<GameQuestion>? QuestionChanged;
    public event EventHandler<RoundEvaluationResult>? AnswerEvaluated;
    public event EventHandler<int>? TimerTicked;
    public event EventHandler<GameSessionSummary>? SessionFinished;
    public event EventHandler<GameSettings>? SettingsChanged;

    public GameEngine(
        IShapeRepository shapeRepository,
        ISettingsStore settingsStore,
        IQuestionGenerator? questionGenerator = null)
    {
        _shapeRepository = shapeRepository ?? throw new ArgumentNullException(nameof(shapeRepository));
        _settingsStore = settingsStore ?? throw new ArgumentNullException(nameof(settingsStore));
        _questionGenerator = questionGenerator ?? new QuestionGenerator();
        Settings = _settingsStore.Load();
    }

    public void StartNewSession()
    {
        Score = 0;
        CurrentStreak = 0;
        BestStreak = 0;
        _correctAnswers = 0;
        _wrongAnswers = 0;
        _timeouts = 0;
        CurrentRound = 0;
        IsSessionActive = true;
        NextRound();
    }

    public void NextRound()
    {
        if (!IsSessionActive)
            return;

        if (CurrentRound >= Settings.TotalRounds)
        {
            FinishSession();
            return;
        }

        CurrentRound++;
        _roundAnswered = false;
        RemainingSeconds = GetEffectiveRoundSeconds();
        _roundStartedUtc = DateTime.UtcNow;

        var pool = _shapeRepository.GetAll();
        CurrentQuestion = _questionGenerator.GenerateQuestion(
            pool,
            Settings.Difficulty,
            Settings.OperationMode,
            Settings.EnableThreeOperandOnHard);

        QuestionChanged?.Invoke(this, CurrentQuestion);
        TimerTicked?.Invoke(this, RemainingSeconds);
    }

    public RoundEvaluationResult SubmitAnswer(int selectedOptionIndex)
    {
        if (!IsSessionActive || CurrentQuestion is null)
            throw new InvalidOperationException("Нет активного раунда.");
        if (_roundAnswered)
            throw new InvalidOperationException("Ответ на текущий раунд уже дан.");
        if (selectedOptionIndex < 0 || selectedOptionIndex >= CurrentQuestion.Options.Count)
            throw new ArgumentOutOfRangeException(nameof(selectedOptionIndex));

        _roundAnswered = true;
        double elapsed = Math.Max(0, (DateTime.UtcNow - _roundStartedUtc).TotalSeconds);
        bool isCorrect = selectedOptionIndex == CurrentQuestion.CorrectOptionIndex;
        int points = 0;

        if (isCorrect)
        {
            _correctAnswers++;
            CurrentStreak++;
            BestStreak = Math.Max(BestStreak, CurrentStreak);

            int difficultyBonus = Settings.Difficulty switch
            {
                DifficultyLevel.Easy => 10,
                DifficultyLevel.Medium => 20,
                DifficultyLevel.Hard => 35,
                _ => 20
            };
            int speedBonus = Math.Min(15, RemainingSeconds / 3);
            int streakBonus = (CurrentStreak - 1) * 5;
            points = difficultyBonus + speedBonus + streakBonus;
            Score += points;
        }
        else
        {
            _wrongAnswers++;
            CurrentStreak = 0;
        }

        var result = new RoundEvaluationResult(
            CurrentRound,
            isCorrect,
            false,
            selectedOptionIndex,
            CurrentQuestion.CorrectOptionIndex,
            CurrentQuestion.CorrectAnswer,
            points,
            Score,
            CurrentStreak,
            Math.Round(elapsed, 2));

        AnswerEvaluated?.Invoke(this, result);
        return result;
    }

    public RoundEvaluationResult SubmitTimeout()
    {
        if (!IsSessionActive || CurrentQuestion is null)
            throw new InvalidOperationException("Нет активного раунда.");
        if (_roundAnswered)
            throw new InvalidOperationException("Ответ на текущий раунд уже дан.");

        _roundAnswered = true;
        _timeouts++;
        CurrentStreak = 0;

        var result = new RoundEvaluationResult(
            CurrentRound,
            false,
            true,
            -1,
            CurrentQuestion.CorrectOptionIndex,
            CurrentQuestion.CorrectAnswer,
            0,
            Score,
            0,
            GetEffectiveRoundSeconds());

        AnswerEvaluated?.Invoke(this, result);
        return result;
    }

    public void TickSecond()
    {
        if (!IsSessionActive || _roundAnswered)
            return;

        if (RemainingSeconds > 0)
        {
            RemainingSeconds--;
            TimerTicked?.Invoke(this, RemainingSeconds);
        }

        if (RemainingSeconds <= 0)
            SubmitTimeout();
    }

    public void UpdateSettings(GameSettings newSettings)
    {
        ArgumentNullException.ThrowIfNull(newSettings);
        Settings = newSettings.Clone();
        Settings.TotalRounds = Math.Clamp(Settings.TotalRounds, 1, 50);
        Settings.TimePerRoundSeconds = Math.Clamp(Settings.TimePerRoundSeconds, 10, 300);
        _settingsStore.Save(Settings);
        SettingsChanged?.Invoke(this, Settings);
    }

    public GameSessionSnapshot ExportState() => new()
    {
        IsSessionActive = IsSessionActive,
        CurrentRound = CurrentRound,
        TotalRounds = Settings.TotalRounds,
        Score = Score,
        CurrentStreak = CurrentStreak,
        BestStreak = BestStreak,
        CorrectAnswers = _correctAnswers,
        WrongAnswers = _wrongAnswers,
        Timeouts = _timeouts,
        RoundAnswered = _roundAnswered,
        RemainingSeconds = RemainingSeconds,
        CurrentQuestion = CurrentQuestion is null ? null : GameQuestionSnapshot.FromQuestion(CurrentQuestion),
        Settings = Settings.Clone()
    };

    public void RestoreState(GameSessionSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        Settings = (snapshot.Settings ?? new GameSettings()).Clone();
        Settings.TotalRounds = Math.Clamp(Settings.TotalRounds, 1, 50);
        Settings.TimePerRoundSeconds = Math.Clamp(Settings.TimePerRoundSeconds, 10, 300);
        _settingsStore.Save(Settings);
        SettingsChanged?.Invoke(this, Settings);

        IsSessionActive = snapshot.IsSessionActive;
        CurrentRound = Math.Max(0, snapshot.CurrentRound);
        Score = Math.Max(0, snapshot.Score);
        CurrentStreak = Math.Max(0, snapshot.CurrentStreak);
        BestStreak = Math.Max(0, snapshot.BestStreak);
        _correctAnswers = Math.Max(0, snapshot.CorrectAnswers);
        _wrongAnswers = Math.Max(0, snapshot.WrongAnswers);
        _timeouts = Math.Max(0, snapshot.Timeouts);
        _roundAnswered = snapshot.RoundAnswered;
        RemainingSeconds = Math.Max(0, snapshot.RemainingSeconds);
        _roundStartedUtc = DateTime.UtcNow;

        CurrentQuestion = snapshot.CurrentQuestion?.ToQuestion();
        if (CurrentQuestion is not null)
        {
            QuestionChanged?.Invoke(this, CurrentQuestion);
            TimerTicked?.Invoke(this, RemainingSeconds);
        }
    }

    private int GetEffectiveRoundSeconds() => Settings.Difficulty switch
    {
        DifficultyLevel.Easy => Math.Max(Settings.TimePerRoundSeconds, 60),
        DifficultyLevel.Medium => Settings.TimePerRoundSeconds,
        DifficultyLevel.Hard => Math.Max(20, Settings.TimePerRoundSeconds - 10),
        _ => Settings.TimePerRoundSeconds
    };

    private void FinishSession()
    {
        IsSessionActive = false;
        bool isNewHigh = Score > Settings.HighScore;
        if (isNewHigh)
        {
            Settings.HighScore = Score;
            _settingsStore.Save(Settings);
        }

        var summary = new GameSessionSummary
        {
            TotalRounds = Settings.TotalRounds,
            CorrectAnswers = _correctAnswers,
            WrongAnswers = _wrongAnswers,
            Timeouts = _timeouts,
            FinalScore = Score,
            BestStreak = BestStreak,
            HighScore = Settings.HighScore,
            IsNewHighScore = isNewHigh,
            Difficulty = Settings.Difficulty,
            OperationMode = Settings.OperationMode
        };

        SessionFinished?.Invoke(this, summary);
    }
}
