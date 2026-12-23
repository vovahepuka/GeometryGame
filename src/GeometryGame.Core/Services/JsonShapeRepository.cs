using System.Text.Encodings.Web;
using System.Text.Json;
using GeometryGame.Core.Abstractions;
using GeometryGame.Core.Models;

namespace GeometryGame.Core.Services;

/// <summary>
/// Хранилище библиотеки фигур в JSON-файле.
/// </summary>
public sealed class JsonShapeRepository : IShapeRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        PropertyNameCaseInsensitive = true
    };

    private readonly string _filePath;
    private readonly List<NamedShape> _shapes = [];

    public string FilePath => _filePath;

    public JsonShapeRepository(string? filePath = null)
    {
        _filePath = filePath ?? GetDefaultFilePath();
        Load();
    }

    public static string GetDefaultFilePath()
    {
        string dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "GeometryGame");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, "shapes.json");
    }

    public IReadOnlyList<NamedShape> GetAll() => _shapes.ToList();

    public NamedShape? FindById(string id) =>
        _shapes.FirstOrDefault(s => string.Equals(s.Id, id, StringComparison.OrdinalIgnoreCase));

    public NamedShape Save(NamedShape shape)
    {
        ArgumentNullException.ThrowIfNull(shape);
        if (string.IsNullOrWhiteSpace(shape.Id))
            shape.Id = Guid.NewGuid().ToString("N")[..8];
        if (string.IsNullOrWhiteSpace(shape.Name))
            shape.Name = $"Фигура {shape.HexCode}";

        int existingIndex = _shapes.FindIndex(s => string.Equals(s.Id, shape.Id, StringComparison.OrdinalIgnoreCase));
        if (existingIndex >= 0)
            _shapes[existingIndex] = shape;
        else
            _shapes.Add(shape);

        Persist();
        return shape;
    }

    public bool Delete(string id)
    {
        int removed = _shapes.RemoveAll(s => string.Equals(s.Id, id, StringComparison.OrdinalIgnoreCase));
        if (removed > 0)
        {
            Persist();
            return true;
        }
        return false;
    }

    public void ResetToDefaults()
    {
        _shapes.Clear();
        _shapes.AddRange(DefaultShapeCatalog.GetUniqueBuiltInShapes());
        Persist();
    }

    public void ExportToFile(string filePath)
    {
        string? dir = Path.GetDirectoryName(Path.GetFullPath(filePath));
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);
        string json = JsonSerializer.Serialize(_shapes, JsonOptions);
        File.WriteAllText(filePath, json);
    }

    public int ImportFromFile(string filePath, bool overwriteExisting = false)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException("Файл библиотеки фигур не найден.", filePath);

        string json = File.ReadAllText(filePath);
        var imported = JsonSerializer.Deserialize<List<NamedShape>>(json, JsonOptions) ?? [];
        int count = 0;

        foreach (var item in imported)
        {
            int idx = _shapes.FindIndex(s => string.Equals(s.Id, item.Id, StringComparison.OrdinalIgnoreCase));
            if (idx >= 0)
            {
                if (overwriteExisting)
                {
                    _shapes[idx] = item;
                    count++;
                }
            }
            else
            {
                _shapes.Add(item);
                count++;
            }
        }

        if (count > 0)
            Persist();
        return count;
    }

    private void Load()
    {
        _shapes.Clear();
        if (File.Exists(_filePath))
        {
            try
            {
                string json = File.ReadAllText(_filePath);
                var loaded = JsonSerializer.Deserialize<List<NamedShape>>(json, JsonOptions);
                if (loaded is { Count: > 0 })
                {
                    _shapes.AddRange(loaded);
                    return;
                }
            }
            catch
            {
                // Если файл повреждён — восстанавливаем стандартную библиотеку.
            }
        }

        _shapes.AddRange(DefaultShapeCatalog.GetUniqueBuiltInShapes());
        Persist();
    }

    private void Persist()
    {
        string? dir = Path.GetDirectoryName(Path.GetFullPath(_filePath));
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);
        string json = JsonSerializer.Serialize(_shapes, JsonOptions);
        File.WriteAllText(_filePath, json);
    }
}
