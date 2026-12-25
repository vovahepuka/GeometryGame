using GeometryGame.Core.Models;
using GeometryGame.Core.Services;

namespace GeometryGame.Tests;

public class StressAndEdgeCaseTests
{
    [Fact]
    public void QuestionGenerator_100QuestionsPerDifficultyAndMode_AlwaysValidAndUnique()
    {
        var gen = new QuestionGenerator(new Random(2026));
        var pool = DefaultShapeCatalog.GetUniqueBuiltInShapes();

        foreach (DifficultyLevel diff in Enum.GetValues<DifficultyLevel>())
        {
            foreach (OperationMode mode in Enum.GetValues<OperationMode>())
            {
                int expectedOptions = diff switch
                {
                    DifficultyLevel.Easy => 4,
                    DifficultyLevel.Medium => 6,
                    DifficultyLevel.Hard => 9,
                    _ => 6
                };

                for (int i = 0; i < 100; i++)
                {
                    var q = gen.GenerateQuestion(pool, diff, mode, allowThreeOperands: true);
                    Assert.Equal(expectedOptions, q.Options.Count);
                    Assert.Equal(expectedOptions, q.Options.Select(o => o.Mask).Distinct().Count());
                    Assert.InRange(q.CorrectOptionIndex, 0, expectedOptions - 1);
                    Assert.Equal(q.CorrectAnswer, q.Options[q.CorrectOptionIndex]);
                    Assert.False(string.IsNullOrWhiteSpace(q.PromptText));
                    Assert.False(string.IsNullOrWhiteSpace(q.FormulaText));
                }
            }
        }
    }

    [Fact]
    public void GameEngine_WrongAnswerAndTimeout_ResetStreakAndKeepScore()
    {
        string shapes = Path.Combine(Path.GetTempPath(), $"gg_s_{Guid.NewGuid():N}.json");
        string settings = Path.Combine(Path.GetTempPath(), $"gg_c_{Guid.NewGuid():N}.json");
        try
        {
            var engine = new GameEngine(new JsonShapeRepository(shapes), new JsonSettingsStore(settings), new QuestionGenerator(new Random(99)));
            var s = engine.Settings.Clone();
            s.TotalRounds = 3;
            engine.UpdateSettings(s);
            engine.StartNewSession();

            // Round 1: correct
            var r1 = engine.SubmitAnswer(engine.CurrentQuestion!.CorrectOptionIndex);
            Assert.True(r1.IsCorrect);
            Assert.Equal(1, r1.CurrentStreak);
            int scoreAfterR1 = r1.TotalScore;
            engine.NextRound();

            // Round 2: wrong
            int wrongIdx = (engine.CurrentQuestion!.CorrectOptionIndex + 1) % engine.CurrentQuestion.Options.Count;
            var r2 = engine.SubmitAnswer(wrongIdx);
            Assert.False(r2.IsCorrect);
            Assert.False(r2.IsTimeout);
            Assert.Equal(0, r2.CurrentStreak);
            Assert.Equal(scoreAfterR1, r2.TotalScore);
            engine.NextRound();

            // Round 3: timeout
            var r3 = engine.SubmitTimeout();
            Assert.False(r3.IsCorrect);
            Assert.True(r3.IsTimeout);
            Assert.Equal(0, r3.CurrentStreak);
            Assert.Equal(scoreAfterR1, r3.TotalScore);
        }
        finally
        {
            File.Delete(shapes);
            File.Delete(settings);
        }
    }

    [Fact]
    public void JsonShapeRepository_CrudExportImportReset_WorksEndToEnd()
    {
        string shapesPath = Path.Combine(Path.GetTempPath(), $"gg_repo_{Guid.NewGuid():N}.json");
        string exportPath = Path.Combine(Path.GetTempPath(), $"gg_exp_{Guid.NewGuid():N}.json");
        try
        {
            var repo = new JsonShapeRepository(shapesPath);
            int initialCount = repo.GetAll().Count;
            Assert.True(initialCount >= 15);

            var custom = new NamedShape("my_test", "Тестовая фигура", "Пользовательские", 0b_1010_0101_1010_0101);
            repo.Save(custom);
            Assert.Equal(initialCount + 1, repo.GetAll().Count);
            Assert.NotNull(repo.FindById("my_test"));

            repo.ExportToFile(exportPath);
            Assert.True(repo.Delete("my_test"));
            Assert.Null(repo.FindById("my_test"));

            int imported = repo.ImportFromFile(exportPath, overwriteExisting: false);
            Assert.Equal(1, imported);
            Assert.NotNull(repo.FindById("my_test"));

            repo.ResetToDefaults();
            Assert.Null(repo.FindById("my_test"));
            Assert.Equal(initialCount, repo.GetAll().Count);
        }
        finally
        {
            File.Delete(shapesPath);
            File.Delete(exportPath);
        }
    }

    [Fact]
    public void GeometryShape_BoundaryValues_EmptyAndFull()
    {
        Assert.Equal("0b_0000_0000_0000_0000", GeometryShape.Empty.ToBinaryLiteral());
        Assert.Equal("0b_1111_1111_1111_1111", GeometryShape.Full.ToBinaryLiteral());
        Assert.Equal(GeometryShape.Full, GeometryShape.Empty.Invert());
        Assert.Equal(GeometryShape.Empty, GeometryShape.Full.Invert());
        Assert.Equal(0, GeometryShape.Empty.FilledCount);
        Assert.Equal(16, GeometryShape.Full.FilledCount);
        Assert.Equal(GeometryShape.Empty, GeometryShape.Parse("0"));
        Assert.Equal(GeometryShape.Full, GeometryShape.Parse("65535"));
        Assert.Throws<ArgumentOutOfRangeException>(() => GeometryShape.Empty.GetSegment(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => GeometryShape.Empty.GetSegment(17));
    }
}
