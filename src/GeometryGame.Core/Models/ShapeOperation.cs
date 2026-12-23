namespace GeometryGame.Core.Models;

/// <summary>
/// Поддерживаемые логико-геометрические операции над фигурами.
/// </summary>
public enum ShapeOperation
{
    Add,
    Subtract,
    SymmetricDifference,
    Intersection
}

/// <summary>
/// Уровни сложности игры.
/// </summary>
public enum DifficultyLevel
{
    Easy,
    Medium,
    Hard
}

/// <summary>
/// Режим набора операций в игре.
/// </summary>
public enum OperationMode
{
    AddAndSubtract,
    AddOnly,
    SubtractOnly,
    AllOperations
}

/// <summary>
/// Цветовая тема интерфейса.
/// </summary>
public enum AppTheme
{
    WarmWood,
    Light,
    Dark
}

/// <summary>
/// Цветовая схема фигур.
/// </summary>
public enum ShapeColorScheme
{
    Terracotta,
    Cobalt,
    Emerald,
    Amber,
    Violet
}
