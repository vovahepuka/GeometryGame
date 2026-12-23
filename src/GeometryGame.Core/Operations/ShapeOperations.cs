using GeometryGame.Core.Abstractions;
using GeometryGame.Core.Models;

namespace GeometryGame.Core.Operations;

/// <summary>
/// Абстрактный базовый класс для операций над фигурами (демонстрация наследования и полиморфизма).
/// </summary>
public abstract class ShapeOperationBase : IShapeOperationStrategy
{
    public abstract ShapeOperation Operation { get; }
    public abstract string Symbol { get; }
    public abstract string DisplayName { get; }
    public abstract string PromptTemplate { get; }
    public abstract GeometryShape Apply(GeometryShape left, GeometryShape right);

    public override string ToString() => $"{DisplayName} ({Symbol})";
}

public sealed class AdditionOperation : ShapeOperationBase
{
    public override ShapeOperation Operation => ShapeOperation.Add;
    public override string Symbol => "+";
    public override string DisplayName => "Сложение";
    public override string PromptTemplate => "Какая фигура получится, если сложить левую и правую фигуры?";
    public override GeometryShape Apply(GeometryShape left, GeometryShape right) => left | right;
}

public sealed class SubtractionOperation : ShapeOperationBase
{
    public override ShapeOperation Operation => ShapeOperation.Subtract;
    public override string Symbol => "−";
    public override string DisplayName => "Вычитание";
    public override string PromptTemplate => "Какая фигура получится, если из левой фигуры вычесть правую?";
    public override GeometryShape Apply(GeometryShape left, GeometryShape right) => left - right;
}

public sealed class SymmetricDifferenceOperation : ShapeOperationBase
{
    public override ShapeOperation Operation => ShapeOperation.SymmetricDifference;
    public override string Symbol => "⊕";
    public override string DisplayName => "Исключающее ИЛИ (XOR)";
    public override string PromptTemplate => "Какие сегменты входят ровно в одну из фигур (XOR)?";
    public override GeometryShape Apply(GeometryShape left, GeometryShape right) => left ^ right;
}

public sealed class IntersectionOperation : ShapeOperationBase
{
    public override ShapeOperation Operation => ShapeOperation.Intersection;
    public override string Symbol => "∩";
    public override string DisplayName => "Пересечение";
    public override string PromptTemplate => "Какая фигура является общей частью (пересечением) двух фигур?";
    public override GeometryShape Apply(GeometryShape left, GeometryShape right) => left & right;
}

/// <summary>
/// Реестр/фабрика стратегий операций над фигурами.
/// </summary>
public static class ShapeOperationRegistry
{
    private static readonly Dictionary<ShapeOperation, IShapeOperationStrategy> Strategies = new()
    {
        [ShapeOperation.Add] = new AdditionOperation(),
        [ShapeOperation.Subtract] = new SubtractionOperation(),
        [ShapeOperation.SymmetricDifference] = new SymmetricDifferenceOperation(),
        [ShapeOperation.Intersection] = new IntersectionOperation()
    };

    public static IReadOnlyCollection<IShapeOperationStrategy> All => Strategies.Values;

    public static IShapeOperationStrategy Get(ShapeOperation operation) =>
        Strategies.TryGetValue(operation, out var strategy)
            ? strategy
            : throw new ArgumentOutOfRangeException(nameof(operation), $"Неизвестная операция: {operation}");

    public static IShapeOperationStrategy Parse(string token)
    {
        return token.Trim().ToLowerInvariant() switch
        {
            "+" or "add" or "plus" or "or" or "|" => Strategies[ShapeOperation.Add],
            "-" or "−" or "sub" or "subtract" or "minus" => Strategies[ShapeOperation.Subtract],
            "^" or "⊕" or "xor" => Strategies[ShapeOperation.SymmetricDifference],
            "&" or "∩" or "and" or "intersect" => Strategies[ShapeOperation.Intersection],
            _ => throw new FormatException($"Неизвестная операция '{token}'. Допустимые: +, -, xor (^), and (&).")
        };
    }

    public static IReadOnlyList<ShapeOperation> GetAllowedOperations(OperationMode mode) => mode switch
    {
        OperationMode.AddOnly => [ShapeOperation.Add],
        OperationMode.SubtractOnly => [ShapeOperation.Subtract],
        OperationMode.AddAndSubtract => [ShapeOperation.Add, ShapeOperation.Subtract],
        OperationMode.AllOperations => [ShapeOperation.Add, ShapeOperation.Subtract, ShapeOperation.SymmetricDifference, ShapeOperation.Intersection],
        _ => [ShapeOperation.Add, ShapeOperation.Subtract]
    };
}
