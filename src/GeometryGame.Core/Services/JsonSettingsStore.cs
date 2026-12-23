using System.Text.Json;
using System.Text.Json.Serialization;
using GeometryGame.Core.Abstractions;
using GeometryGame.Core.Models;

namespace GeometryGame.Core.Services;

/// <summary>
/// Хранилище пользовательских настроек в JSON-файле.
/// </summary>
public sealed class JsonSettingsStore : ISettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _filePath;

    public string FilePath => _filePath;

    public JsonSettingsStore(string? filePath = null)
    {
        _filePath = filePath ?? GetDefaultFilePath();
    }

    public static string GetDefaultFilePath()
    {
        string dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "GeometryGame");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, "settings.json");
    }

    public GameSettings Load()
    {
        if (!File.Exists(_filePath))
            return new GameSettings();

        try
        {
            string json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<GameSettings>(json, JsonOptions) ?? new GameSettings();
        }
        catch
        {
            return new GameSettings();
        }
    }

    public void Save(GameSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        string? dir = Path.GetDirectoryName(Path.GetFullPath(_filePath));
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);
        string json = JsonSerializer.Serialize(settings, JsonOptions);
        File.WriteAllText(_filePath, json);
    }
}
