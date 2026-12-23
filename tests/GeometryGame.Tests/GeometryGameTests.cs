using GeometryGame.Core.Models;
using GeometryGame.Core.Operations;
using GeometryGame.Core.Services;

namespace GeometryGame.Tests;

public class GeometryShapeTests
{
    [Fact]
    public void TaskExample_Segments3To12_EncodesToExactBinaryLiteral()
    {
        var shape = GeometryShape.FromSegments([3, 4, 5, 6, 7, 8, 9, 10, 11, 12]);
        Assert.Equal(0b_0011_1111_1111_0000, shape.Mask);
        Assert.Equal("0b_0011_1111_1111_0000", shape.ToBinaryLiteral());
        Assert.Equal("0x3FF0", shape.ToHexLiteral());
        Assert.Equal(10, shape.FilledCount);
    }

    [Theory]
    [InlineData("0b_0011_1111_1111_0000", 0b_0011_1111_1111_0000)]
    [InlineData("0x3FF0", 0b_0011_1111_1111_0000)]
    [InlineData("16368", 0b_0011_1111_1111_0000)]
    [InlineData("0011111111110000", 0b_0011_1111_1111_0000)]
    public void Parse_SupportsBinaryHexDecimal(string input, ushort expected)
    {
        var shape = GeometryShape.Parse(input);
        Assert.Equal(expected, shape.Mask);
    }

    [Fact]
    public void ToggleSegment_FlipsSingleBitCorrectly()
    {
        var s = GeometryShape.Empty.ToggleSegment(1);
        Assert.Equal(0b_1000_0000_0000_0000, s.Mask);
        Assert.True(s.GetSegment(1));
        Assert.False(s.GetSegment(2));

        var back = s.ToggleSegment(1);
        Assert.True(back.IsEmpty);
    }

    [Fact]
    public void Operations_ProduceExpectedBitResults()
    {
        var a = new GeometryShape(0b_1111_0000_1010_0000);
        var b = new GeometryShape(0b_0011_1100_1010_0101);

        Assert.Equal(new GeometryShape(0b_1111_1100_1010_0101), ShapeOperationRegistry.Get(ShapeOperation.Add).Apply(a, b));
        Assert.Equal(new GeometryShape(0b_1100_0000_0000_0000), ShapeOperationRegistry.Get(ShapeOperation.Subtract).Apply(a, b));
        Assert.Equal(new GeometryShape(0b_1100_1100_0000_0101), ShapeOperationRegistry.Get(ShapeOperation.SymmetricDifference).Apply(a, b));
        Assert.Equal(new GeometryShape(0b_0011_0000_1010_0000), ShapeOperationRegistry.Get(ShapeOperation.Intersection).Apply(a, b));
    }

    [Fact]
    public void RotateClockwise_FourTimes_ReturnsOriginalShape()
    {
        var original = new GeometryShape(0b_0011_1111_1111_0000);
        var rotated = original
            .RotateClockwise()
            .RotateClockwise()
            .RotateClockwise()
            .RotateClockwise();

        Assert.Equal(original, rotated);
    }

    [Fact]
    public void FlipHorizontalAndVertical_Twice_ReturnsOriginalShape()
    {
        var original = new GeometryShape(0b_0011_1111_1111_0000);
        Assert.Equal(original, original.FlipHorizontal().FlipHorizontal());
        Assert.Equal(original, original.FlipVertical().FlipVertical());
    }
}

public class EngineAndPersistenceTests
{
    private static string TempFile(string name) =>
        Path.Combine(Path.GetTempPath(), $"GeometryGameTests_{Guid.NewGuid():N}_{name}");

    [Fact]
    public void QuestionGenerator_CreatesUniqueOptionsContainingCorrectAnswer()
    {
        var generator = new QuestionGenerator(new Random(42));
        var pool = DefaultShapeCatalog.GetUniqueBuiltInShapes();

        var q = generator.GenerateQuestion(pool, DifficultyLevel.Medium, OperationMode.AddAndSubtract);
        Assert.Equal(6, q.Options.Count);
        Assert.Equal(6, q.Options.Select(o => o.Mask).Distinct().Count());
        Assert.Equal(q.CorrectAnswer, q.Options[q.CorrectOptionIndex]);
    }

    [Fact]
    public void GameEngine_FullSession_FiresEventsAndUpdatesScore()
    {
        string shapesPath = TempFile("shapes.json");
        string settingsPath = TempFile("settings.json");
        try
        {
            var repo = new JsonShapeRepository(shapesPath);
            var store = new JsonSettingsStore(settingsPath);
            var engine = new GameEngine(repo, store, new QuestionGenerator(new Random(7)));
            var settings = engine.Settings.Clone();
            settings.TotalRounds = 3;
            engine.UpdateSettings(settings);

            GameSessionSummary? finishedSummary = null;
            engine.SessionFinished += (_, s) => finishedSummary = s;

            engine.StartNewSession();
            for (int i = 0; i < 3; i++)
            {
                Assert.NotNull(engine.CurrentQuestion);
                var result = engine.SubmitAnswer(engine.CurrentQuestion!.CorrectOptionIndex);
                Assert.True(result.IsCorrect);
                Assert.True(result.PointsAwarded > 0);
                engine.NextRound();
            }

            Assert.NotNull(finishedSummary);
            Assert.False(engine.IsSessionActive);
            Assert.Equal(3, finishedSummary!.CorrectAnswers);
            Assert.Equal(100.0, finishedSummary.AccuracyPercent);
            Assert.True(finishedSummary.FinalScore > 0);
        }
        finally
        {
            File.Delete(shapesPath);
            File.Delete(settingsPath);
        }
    }

    [Fact]
    public void CliCommandHandler_EncodeAndEval_WorkAsExpected()
    {
        string shapesPath = TempFile("cli_shapes.json");
        string settingsPath = TempFile("cli_settings.json");
        try
        {
            var handler = new CliCommandHandler(new JsonShapeRepository(shapesPath), new JsonSettingsStore(settingsPath));

            var (encodeExit, encodeOut) = handler.Execute(["--encode", "3,4,5,6,7,8,9,10,11,12"]);
            Assert.Equal(0, encodeExit);
            Assert.Contains("0b_0011_1111_1111_0000", encodeOut);

            var (evalExit, evalOut) = handler.Execute(["--eval", "0b_1111_0000_0000_0000", "-", "0b_0011_0000_0000_0000"]);
            Assert.Equal(0, evalExit);
            Assert.Contains("0b_1100_0000_0000_0000", evalOut);
        }
        finally
        {
            File.Delete(shapesPath);
            File.Delete(settingsPath);
        }
    }

    [Fact]
    public void AppStateStore_SavesAndRestoresRunningGameAndEditorState()
    {
        string shapesPath = TempFile("state_shapes.json");
        string settingsPath = TempFile("state_settings.json");
        string statePath = TempFile("app_state.json");
        try
        {
            var repo = new JsonShapeRepository(shapesPath);
            var store = new JsonSettingsStore(settingsPath);
            var stateStore = new JsonAppStateStore();

            var engine1 = new GameEngine(repo, store, new QuestionGenerator(new Random(123)));
            var s = engine1.Settings.Clone();
            s.TotalRounds = 5;
            s.Theme = AppTheme.Dark;
            s.Difficulty = DifficultyLevel.Hard;
            engine1.UpdateSettings(s);

            engine1.StartNewSession();
            engine1.SubmitAnswer(engine1.CurrentQuestion!.CorrectOptionIndex);
            engine1.NextRound();
            int savedRound = engine1.CurrentRound;
            int savedScore = engine1.Score;
            ushort savedCorrectMask = engine1.CurrentQuestion!.CorrectAnswer.Mask;

            var snapshot = new AppStateSnapshot
            {
                ActiveMode = "editor",
                EditorShapeMask = 0b_0011_1111_1111_0000,
                EditorShapeName = "Тестовый угол",
                EditorShapeCategory = "Углы",
                GameState = engine1.ExportState()
            };
            stateStore.SaveToFile(snapshot, statePath);

            var loaded = stateStore.LoadFromFile(statePath);
            Assert.Equal("editor", loaded.ActiveMode);
            Assert.Equal(0b_0011_1111_1111_0000, loaded.EditorShapeMask);
            Assert.Equal("Тестовый угол", loaded.EditorShapeName);

            var engine2 = new GameEngine(repo, store);
            engine2.RestoreState(loaded.GameState);

            Assert.True(engine2.IsSessionActive);
            Assert.Equal(savedRound, engine2.CurrentRound);
            Assert.Equal(savedScore, engine2.Score);
            Assert.Equal(AppTheme.Dark, engine2.Settings.Theme);
            Assert.Equal(DifficultyLevel.Hard, engine2.Settings.Difficulty);
            Assert.NotNull(engine2.CurrentQuestion);
            Assert.Equal(savedCorrectMask, engine2.CurrentQuestion!.CorrectAnswer.Mask);
        }
        finally
        {
            File.Delete(shapesPath);
            File.Delete(settingsPath);
            File.Delete(statePath);
        }
    }
}
