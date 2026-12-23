using System.Globalization;
using System.Text;

namespace GeometryGame.Core.Models;

/// <summary>
/// Положение треугольного сегмента внутри одного из четырёх малых квадратов.
/// Порядок соответствует нумерации на схеме: 1 — левый, 2 — верхний, 3 — правый, 4 — нижний.
/// </summary>
public enum TrianglePosition
{
    Left = 0,
    Top = 1,
    Right = 2,
    Bottom = 3
}

/// <summary>
/// Неизменяемая 16-битная геометрическая фигура на сетке 2×2 квадратов,
/// каждый из которых разбит диагоналями на 4 треугольника (всего 16 сегментов).
/// Нумерация сегментов 1..16 идёт от старшего бита (MSB) к младшему (LSB):
/// сегмент 1 — бит 15 (0x8000), ..., сегмент 16 — бит 0 (0x0001).
/// Пример: 0b_0011_1111_1111_0000.
/// </summary>
public readonly record struct GeometryShape(ushort Mask)
{
    public const int SegmentCount = 16;

    public static readonly GeometryShape Empty = new(0);
    public static readonly GeometryShape Full = new(0xFFFF);

    /// <summary>
    /// Количество закрашенных треугольников (popcount).
    /// </summary>
    public int FilledCount => int.PopCount(Mask);

    public bool IsEmpty => Mask == 0;
    public bool IsFull => Mask == 0xFFFF;

    /// <summary>
    /// Проверяет, закрашен ли сегмент с номером 1..16 (как на схеме).
    /// </summary>
    public bool GetSegment(int segmentNumber)
    {
        ValidateSegmentNumber(segmentNumber);
        return (Mask & BitForSegment(segmentNumber)) != 0;
    }

    /// <summary>
    /// Возвращает новую фигуру с изменённым состоянием сегмента 1..16.
    /// </summary>
    public GeometryShape WithSegment(int segmentNumber, bool filled)
    {
        ValidateSegmentNumber(segmentNumber);
        ushort bit = BitForSegment(segmentNumber);
        return new GeometryShape(filled ? (ushort)(Mask | bit) : (ushort)(Mask & ~bit));
    }

    /// <summary>
    /// Инвертирует один сегмент с номером 1..16.
    /// </summary>
    public GeometryShape ToggleSegment(int segmentNumber)
    {
        ValidateSegmentNumber(segmentNumber);
        return new GeometryShape((ushort)(Mask ^ BitForSegment(segmentNumber)));
    }

    /// <summary>
    /// Возвращает новую фигуру по координатам квадрата (row: 0..1, col: 0..1) и позиции треугольника.
    /// </summary>
    public bool GetTriangle(int row, int col, TrianglePosition position) =>
        GetSegment(ToSegmentNumber(row, col, position));

    /// <summary>
    /// Преобразует (row, col, position) в номер сегмента 1..16.
    /// </summary>
    public static int ToSegmentNumber(int row, int col, TrianglePosition position)
    {
        if (row is < 0 or > 1) throw new ArgumentOutOfRangeException(nameof(row));
        if (col is < 0 or > 1) throw new ArgumentOutOfRangeException(nameof(col));
        int cellIndex = row * 2 + col; // 0: TL, 1: TR, 2: BL, 3: BR
        return cellIndex * 4 + (int)position + 1;
    }

    /// <summary>
    /// Преобразует номер сегмента 1..16 в координаты квадрата (row, col) и позицию треугольника.
    /// </summary>
    public static (int Row, int Col, TrianglePosition Position) FromSegmentNumber(int segmentNumber)
    {
        ValidateSegmentNumber(segmentNumber);
        int zeroBased = segmentNumber - 1;
        int cellIndex = zeroBased / 4;
        int pos = zeroBased % 4;
        return (cellIndex / 2, cellIndex % 2, (TrianglePosition)pos);
    }

    /// <summary>
    /// Маска бита для сегмента 1..16 (1 -> 0x8000, 16 -> 0x0001).
    /// </summary>
    public static ushort BitForSegment(int segmentNumber)
    {
        ValidateSegmentNumber(segmentNumber);
        return (ushort)(1 << (SegmentCount - segmentNumber));
    }

    /// <summary>
    /// Сложение (объединение) фигур: A | B.
    /// </summary>
    public GeometryShape Union(GeometryShape other) => new((ushort)(Mask | other.Mask));

    /// <summary>
    /// Вычитание фигур: A &amp; ~B.
    /// </summary>
    public GeometryShape Subtract(GeometryShape other) => new((ushort)(Mask & ~other.Mask));

    /// <summary>
    /// Симметрическая разность (XOR): A ^ B.
    /// </summary>
    public GeometryShape SymmetricDifference(GeometryShape other) => new((ushort)(Mask ^ other.Mask));

    /// <summary>
    /// Пересечение фигур (AND): A &amp; B.
    /// </summary>
    public GeometryShape Intersect(GeometryShape other) => new((ushort)(Mask & other.Mask));

    /// <summary>
    /// Дополнение (инверсия) фигуры: ~A.
    /// </summary>
    public GeometryShape Invert() => new((ushort)~Mask);

    /// <summary>
    /// Поворот фигуры на 90° по часовой стрелке.
    /// </summary>
    public GeometryShape RotateClockwise()
    {
        ushort result = 0;
        for (int seg = 1; seg <= SegmentCount; seg++)
        {
            if (!GetSegment(seg)) continue;
            var (row, col, pos) = FromSegmentNumber(seg);
            // (row, col) -> (col, 1 - row) при повороте на 90° по часовой стрелке
            int newRow = col;
            int newCol = 1 - row;
            TrianglePosition newPos = (TrianglePosition)(((int)pos + 1) % 4);
            result |= BitForSegment(ToSegmentNumber(newRow, newCol, newPos));
        }
        return new GeometryShape(result);
    }

    /// <summary>
    /// Зеркальное отражение по горизонтали (слева направо).
    /// </summary>
    public GeometryShape FlipHorizontal()
    {
        ushort result = 0;
        for (int seg = 1; seg <= SegmentCount; seg++)
        {
            if (!GetSegment(seg)) continue;
            var (row, col, pos) = FromSegmentNumber(seg);
            int newCol = 1 - col;
            TrianglePosition newPos = pos switch
            {
                TrianglePosition.Left => TrianglePosition.Right,
                TrianglePosition.Right => TrianglePosition.Left,
                _ => pos
            };
            result |= BitForSegment(ToSegmentNumber(row, newCol, newPos));
        }
        return new GeometryShape(result);
    }

    /// <summary>
    /// Зеркальное отражение по вертикали (сверху вниз).
    /// </summary>
    public GeometryShape FlipVertical()
    {
        ushort result = 0;
        for (int seg = 1; seg <= SegmentCount; seg++)
        {
            if (!GetSegment(seg)) continue;
            var (row, col, pos) = FromSegmentNumber(seg);
            int newRow = 1 - row;
            TrianglePosition newPos = pos switch
            {
                TrianglePosition.Top => TrianglePosition.Bottom,
                TrianglePosition.Bottom => TrianglePosition.Top,
                _ => pos
            };
            result |= BitForSegment(ToSegmentNumber(newRow, col, newPos));
        }
        return new GeometryShape(result);
    }

    /// <summary>
    /// Создаёт фигуру из списка номеров закрашенных сегментов (1..16).
    /// </summary>
    public static GeometryShape FromSegments(IEnumerable<int> segments)
    {
        ushort mask = 0;
        foreach (int seg in segments)
        {
            ValidateSegmentNumber(seg);
            mask |= BitForSegment(seg);
        }
        return new GeometryShape(mask);
    }

    /// <summary>
    /// Возвращает отсортированный список номеров закрашенных сегментов (1..16).
    /// </summary>
    public IReadOnlyList<int> GetFilledSegments()
    {
        var list = new List<int>(FilledCount);
        for (int seg = 1; seg <= SegmentCount; seg++)
        {
            if (GetSegment(seg)) list.Add(seg);
        }
        return list;
    }

    /// <summary>
    /// Форматирует маску в виде C# двоичного литерала, например: 0b_0011_1111_1111_0000.
    /// </summary>
    public string ToBinaryLiteral()
    {
        string bits = Convert.ToString(Mask, 2).PadLeft(SegmentCount, '0');
        return $"0b_{bits[..4]}_{bits[4..8]}_{bits[8..12]}_{bits[12..16]}";
    }

    /// <summary>
    /// Форматирует маску в шестнадцатеричном виде, например: 0x3FF0.
    /// </summary>
    public string ToHexLiteral() => $"0x{Mask:X4}";

    /// <summary>
    /// Парсит фигуру из двоичного (0b_0011_1111_1111_0000), шестнадцатеричного (0x3FF0)
    /// или десятичного числа (16368).
    /// </summary>
    public static GeometryShape Parse(string input)
    {
        if (!TryParse(input, out var shape))
            throw new FormatException($"Не удалось распознать код фигуры: '{input}'. Ожидается 0b_xxxx_xxxx_xxxx_xxxx, 0xXXXX или 0..65535.");
        return shape;
    }

    public static bool TryParse(string? input, out GeometryShape shape)
    {
        shape = Empty;
        if (string.IsNullOrWhiteSpace(input)) return false;

        string cleaned = input.Trim().Replace("_", "").Replace(" ", "");
        if (cleaned.StartsWith("0b", StringComparison.OrdinalIgnoreCase))
        {
            string bits = cleaned[2..];
            if (bits.Length is 0 or > 16 || bits.Any(c => c is not ('0' or '1')))
                return false;
            shape = new GeometryShape(Convert.ToUInt16(bits, 2));
            return true;
        }

        if (cleaned.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
        {
            if (ushort.TryParse(cleaned[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ushort hexVal))
            {
                shape = new GeometryShape(hexVal);
                return true;
            }
            return false;
        }

        if (cleaned.Length == 16 && cleaned.All(c => c is '0' or '1'))
        {
            shape = new GeometryShape(Convert.ToUInt16(cleaned, 2));
            return true;
        }

        if (ushort.TryParse(cleaned, NumberStyles.Integer, CultureInfo.InvariantCulture, out ushort decVal))
        {
            shape = new GeometryShape(decVal);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Текстовая ASCII-визуализация фигуры для консоли и отладки.
    /// </summary>
    public string ToAsciiArt()
    {
        var self = this;
        char S(int seg) => self.GetSegment(seg) ? '#' : '.';
        var sb = new StringBuilder();
        sb.AppendLine($"┌───────┬───────┐");
        sb.AppendLine($"│ \\ {S(2)} / │ \\ {S(6)} / │");
        sb.AppendLine($"│ {S(1)} × {S(3)} │ {S(5)} × {S(7)} │");
        sb.AppendLine($"│ / {S(4)} \\ │ / {S(8)} \\ │");
        sb.AppendLine($"├───────┼───────┤");
        sb.AppendLine($"│ \\ {S(10)} / │ \\ {S(14)} / │");
        sb.AppendLine($"│ {S(9)} × {S(11)} │ {S(13)} × {S(15)} │");
        sb.AppendLine($"│ / {S(12)} \\ │ / {S(16)} \\ │");
        sb.Append($"└───────┴───────┘");
        return sb.ToString();
    }

    public static GeometryShape operator |(GeometryShape a, GeometryShape b) => a.Union(b);
    public static GeometryShape operator -(GeometryShape a, GeometryShape b) => a.Subtract(b);
    public static GeometryShape operator ^(GeometryShape a, GeometryShape b) => a.SymmetricDifference(b);
    public static GeometryShape operator &(GeometryShape a, GeometryShape b) => a.Intersect(b);
    public static GeometryShape operator ~(GeometryShape a) => a.Invert();

    public override string ToString() => ToBinaryLiteral();

    private static void ValidateSegmentNumber(int segmentNumber)
    {
        if (segmentNumber is < 1 or > SegmentCount)
            throw new ArgumentOutOfRangeException(nameof(segmentNumber), $"Номер сегмента должен быть от 1 до {SegmentCount}.");
    }
}
