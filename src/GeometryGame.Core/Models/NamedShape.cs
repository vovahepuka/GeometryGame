using System.Text.Json.Serialization;

namespace GeometryGame.Core.Models;

/// <summary>
/// Именованная фигура из библиотеки разработчика/пользователя.
/// </summary>
public class NamedShape
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Name { get; set; } = "Новая фигура";
    public string Category { get; set; } = "Пользовательские";
    public ushort Mask { get; set; }
    public string Description { get; set; } = string.Empty;
    public bool IsBuiltIn { get; set; }

    [JsonIgnore]
    public GeometryShape Shape
    {
        get => new(Mask);
        set => Mask = value.Mask;
    }

    [JsonIgnore]
    public string BinaryCode => Shape.ToBinaryLiteral();

    [JsonIgnore]
    public string HexCode => Shape.ToHexLiteral();

    public NamedShape() { }

    public NamedShape(string id, string name, string category, ushort mask, string description = "", bool isBuiltIn = false)
    {
        Id = id;
        Name = name;
        Category = category;
        Mask = mask;
        Description = description;
        IsBuiltIn = isBuiltIn;
    }

    public override string ToString() => $"{Name} ({BinaryCode})";
}
