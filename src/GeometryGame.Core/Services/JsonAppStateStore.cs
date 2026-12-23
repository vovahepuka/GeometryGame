using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using GeometryGame.Core.Models;

namespace GeometryGame.Core.Services;

/// <summary>
/// Интерфейс сохранения и загрузки состояния работающего приложения.
/// </summary>
public interface IAppStateStore
{
    void SaveToFile(AppStateSnapshot state, string filePath);
    AppStateSnapshot LoadFromFile(string filePath);
}

/// <summary>
/// JSON-хранилище снимков состояния приложения.
/// </summary>
public sealed class JsonAppStateStore : IAppStateStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string GetDefaultFilePath()
    {
        string dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "GeometryGame");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, "state.json");
    }

    public void SaveToFile(AppStateSnapshot state, string filePath)
    {
        ArgumentNullException.ThrowIfNull(state);
        state.SavedAtUtc = DateTime.UtcNow;
        string? dir = Path.GetDirectoryName(Path.GetFullPath(filePath));
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);
        string json = JsonSerializer.Serialize(state, JsonOptions);
        File.WriteAllText(filePath, json);
    }

    public AppStateSnapshot LoadFromFile(string filePath)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException("Файл состояния не найден.", filePath);

        string json = File.ReadAllText(filePath);
        return JsonSerializer.Deserialize<AppStateSnapshot>(json, JsonOptions)
            ?? throw new InvalidDataException("Файл состояния повреждён или пуст.");
    }
}
