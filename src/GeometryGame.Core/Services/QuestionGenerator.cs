using GeometryGame.Core.Abstractions;
using GeometryGame.Core.Models;
using GeometryGame.Core.Operations;

namespace GeometryGame.Core.Services;

/// <summary>
/// Генератор игровых вопросов и правдоподобных вариантов ответа (дистракторов).
/// </summary>
public sealed class QuestionGenerator : IQuestionGenerator
{
    private readonly Random _random;

    public QuestionGenerator(Random? random = null)
    {
        _random = random ?? new Random();
    }

    public GameQuestion GenerateQuestion(
        IReadOnlyList<NamedShape> shapePool,
        DifficultyLevel difficulty,
        OperationMode operationMode,
        bool allowThreeOperands = false)
    {
        var pool = shapePool.Count >= 4
            ? shapePool.Select(s => s.Shape).Where(s => !s.IsEmpty).Distinct().ToList()
            : DefaultShapeCatalog.GetUniqueBuiltInShapes().Select(s => s.Shape).ToList();

        if (pool.Count < 4)
            pool = DefaultShapeCatalog.GetUniqueBuiltInShapes().Select(s => s.Shape).ToList();

        var allowedOps = ShapeOperationRegistry.GetAllowedOperations(operationMode);
        bool useThreeOperands = allowThreeOperands && difficulty == DifficultyLevel.Hard && _random.NextDouble() < 0.45;
        int optionCount = difficulty switch
        {
            DifficultyLevel.Easy => 4,
            DifficultyLevel.Medium => 6,
            DifficultyLevel.Hard => 9,
            _ => 6
        };

        // Подбираем пару/тройку операндов, чтобы результат был нетривиальным.
        for (int attempt = 0; attempt < 50; attempt++)
        {
            var operands = new List<GeometryShape>();
            var operations = new List<ShapeOperation>();

            GeometryShape a = PickOperand(pool, difficulty);
            GeometryShape b = PickOperand(pool, difficulty);
            if (a == b) continue;

            ShapeOperation op1 = allowedOps[_random.Next(allowedOps.Count)];
            GeometryShape result = ShapeOperationRegistry.Get(op1).Apply(a, b);

            operands.Add(a);
            operands.Add(b);
            operations.Add(op1);

            if (useThreeOperands)
            {
                GeometryShape c = PickOperand(pool, difficulty);
                ShapeOperation op2 = allowedOps[_random.Next(allowedOps.Count)];
                result = ShapeOperationRegistry.Get(op2).Apply(result, c);
                operands.Add(c);
                operations.Add(op2);
            }

            // Избегаем вырожденных задач (полностью пустая или полная фигура, либо совпадает со всеми операндами).
            if (result.IsEmpty || result.IsFull) continue;
            if (difficulty == DifficultyLevel.Easy && result.FilledCount < 2) continue;

            var options = BuildDistractors(operands, operations, result, pool, optionCount, difficulty);
            string prompt = BuildPrompt(operations);
            string formula = BuildFormula(operands, operations);
            int correctIndex = options.IndexOf(result);

            return new GameQuestion
            {
                Operands = operands,
                Operations = operations,
                CorrectAnswer = result,
                Options = options,
                CorrectOptionIndex = correctIndex,
                PromptText = prompt,
                FormulaText = formula,
                Difficulty = difficulty
            };
        }

        // Гарантированный резервный вариант на основе эталонной фигуры.
        var fallbackA = new GeometryShape(0b_0011_1111_1111_0000);
        var fallbackB = new GeometryShape(0b_0011_1001_0110_1100);
        var fallbackOp = allowedOps[0];
        var fallbackResult = ShapeOperationRegistry.Get(fallbackOp).Apply(fallbackA, fallbackB);
        var fallbackOptions = BuildDistractors([fallbackA, fallbackB], [fallbackOp], fallbackResult, pool, optionCount, difficulty);

        return new GameQuestion
        {
            Operands = [fallbackA, fallbackB],
            Operations = [fallbackOp],
            CorrectAnswer = fallbackResult,
            Options = fallbackOptions,
            CorrectOptionIndex = fallbackOptions.IndexOf(fallbackResult),
            PromptText = BuildPrompt([fallbackOp]),
            FormulaText = BuildFormula([fallbackA, fallbackB], [fallbackOp]),
            Difficulty = difficulty
        };
    }

    private GeometryShape PickOperand(IReadOnlyList<GeometryShape> pool, DifficultyLevel difficulty)
    {
        var baseShape = pool[_random.Next(pool.Count)];
        // На среднем и сложном уровнях добавляем случайные повороты/отражения,
        // чтобы расширить разнообразие без потери узнаваемости фигур.
        if (difficulty == DifficultyLevel.Easy)
            return baseShape;

        int rotations = _random.Next(4);
        for (int i = 0; i < rotations; i++)
            baseShape = baseShape.RotateClockwise();

        if (difficulty == DifficultyLevel.Hard && _random.NextDouble() < 0.4)
            baseShape = _random.NextDouble() < 0.5 ? baseShape.FlipHorizontal() : baseShape.FlipVertical();

        return baseShape;
    }

    private List<GeometryShape> BuildDistractors(
        IReadOnlyList<GeometryShape> operands,
        IReadOnlyList<ShapeOperation> operations,
        GeometryShape correctAnswer,
        IReadOnlyList<GeometryShape> pool,
        int targetCount,
        DifficultyLevel difficulty)
    {
        var set = new HashSet<ushort> { correctAnswer.Mask };
        var candidates = new List<GeometryShape>();

        void TryAdd(GeometryShape s)
        {
            if (s.Mask != 0 && set.Add(s.Mask))
                candidates.Add(s);
        }

        // 1. Ошибочные операции над теми же операндами — самые коварные и интересные дистракторы.
        if (operands.Count >= 2)
        {
            TryAdd(operands[0] | operands[1]);
            TryAdd(operands[0] - operands[1]);
            TryAdd(operands[1] - operands[0]);
            TryAdd(operands[0] ^ operands[1]);
            TryAdd(operands[0] & operands[1]);
            TryAdd(operands[0]);
            TryAdd(operands[1]);
        }

        // 2. Повёрнутые/отражённые копии правильного ответа.
        TryAdd(correctAnswer.RotateClockwise());
        TryAdd(correctAnswer.RotateClockwise().RotateClockwise());
        TryAdd(correctAnswer.FlipHorizontal());
        TryAdd(correctAnswer.FlipVertical());

        // 3. Небольшие мутации (1–2 переключённых сегмента) — отлично повышают внимательность.
        int mutationRounds = difficulty == DifficultyLevel.Hard ? 8 : 4;
        for (int i = 0; i < mutationRounds; i++)
        {
            var mutated = MutateShape(correctAnswer, difficulty == DifficultyLevel.Easy ? 2 : 1);
            TryAdd(mutated);
        }

        // 4. Фигуры из пула на случай нехватки уникальных вариантов.
        foreach (var item in pool.OrderBy(_ => _random.Next()))
        {
            TryAdd(item);
            if (candidates.Count >= targetCount + 4) break;
        }

        // Добиваем случайными мутациями, если всё ещё мало.
        while (candidates.Count < targetCount - 1)
            TryAdd(MutateShape(correctAnswer, _random.Next(1, 4)));

        var options = candidates
            .OrderBy(_ => _random.Next())
            .Take(targetCount - 1)
            .ToList();

        options.Add(correctAnswer);
        // Перемешиваем позиции.
        for (int i = options.Count - 1; i > 0; i--)
        {
            int j = _random.Next(i + 1);
            (options[i], options[j]) = (options[j], options[i]);
        }
        return options;
    }

    private GeometryShape MutateShape(GeometryShape source, int bitsToFlip)
    {
        var result = source;
        for (int i = 0; i < bitsToFlip; i++)
        {
            int seg = _random.Next(1, GeometryShape.SegmentCount + 1);
            result = result.ToggleSegment(seg);
        }
        return result;
    }

    private static string BuildPrompt(IReadOnlyList<ShapeOperation> operations)
    {
        if (operations.Count == 1)
            return ShapeOperationRegistry.Get(operations[0]).PromptTemplate;

        string ops = string.Join(" и ", operations.Select(o => ShapeOperationRegistry.Get(o).DisplayName.ToLowerInvariant()));
        return $"Вычислите выражение слева направо ({ops}) и выберите правильную фигуру:";
    }

    private static string BuildFormula(IReadOnlyList<GeometryShape> operands, IReadOnlyList<ShapeOperation> operations)
    {
        var parts = new List<string> { operands[0].ToBinaryLiteral() };
        for (int i = 0; i < operations.Count; i++)
        {
            parts.Add(ShapeOperationRegistry.Get(operations[i]).Symbol);
            parts.Add(operands[i + 1].ToBinaryLiteral());
        }
        parts.Add("= ?");
        return string.Join(" ", parts);
    }
}
