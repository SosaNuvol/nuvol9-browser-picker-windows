using System.Text.Json;
using System.Text.Json.Serialization;

namespace Nuvol9.BrowserPicker.Core;

/// <summary>Loads and saves <see cref="AppConfig"/> as a local JSON file. No network, no registry.</summary>
public sealed class ConfigStore(string path)
{
    internal static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public string Path { get; } = path;

    /// <summary>%APPDATA%\Nuvol9\BrowserPicker\config.json</summary>
    public static string DefaultPath => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Nuvol9", "BrowserPicker", "config.json");

    public static ConfigStore CreateDefault() => new(DefaultPath);

    public bool Exists => File.Exists(Path);

    /// <summary>
    /// Reads the config. A missing file gives an empty config. A broken file is renamed to
    /// config.json.broken-&lt;timestamp&gt; (so nothing is lost) and an empty config is returned.
    /// </summary>
    public AppConfig Load()
    {
        if (!File.Exists(Path))
        {
            return new AppConfig();
        }

        try
        {
            var json = File.ReadAllText(Path);
            return JsonSerializer.Deserialize<AppConfig>(json, JsonOptions) ?? new AppConfig();
        }
        catch (JsonException)
        {
            var backup = $"{Path}.broken-{DateTime.Now:yyyyMMdd-HHmmss}";
            File.Move(Path, backup, overwrite: true);
            return new AppConfig();
        }
    }

    /// <summary>Writes atomically: a temp file is written first, then moved over the old one.</summary>
    public void Save(AppConfig config)
    {
        var dir = System.IO.Path.GetDirectoryName(Path);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var temp = Path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(config, JsonOptions));
        File.Move(temp, Path, overwrite: true);
    }

    /// <summary>Deep copy, used so the settings window can be cancelled without side effects.</summary>
    public static AppConfig Clone(AppConfig config) =>
        JsonSerializer.Deserialize<AppConfig>(JsonSerializer.Serialize(config, JsonOptions), JsonOptions)!;
}
