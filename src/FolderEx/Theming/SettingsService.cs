using System.Text.Json;
using System.Text.Json.Serialization;

namespace FolderEx.Theming;

public static class SettingsService
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static string ConfigDirectory =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FolderEx");

    public static string ConfigPath => Path.Combine(ConfigDirectory, "settings.json");

    public static string? LastError { get; private set; }

    public static string WallpaperDirectory
    {
        get
        {
            var dir = Path.Combine(ConfigDirectory, "wallpapers");
            Directory.CreateDirectory(dir);
            return dir;
        }
    }

    public static AppSettings Load()
    {
        try
        {
            if (!File.Exists(ConfigPath))
                return new AppSettings();

            var json = File.ReadAllText(ConfigPath);
            var loaded = JsonSerializer.Deserialize<AppSettings>(json, Options);
            return loaded ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public static void Save(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(ConfigDirectory);
            var json = JsonSerializer.Serialize(settings, Options);
            var tmp = ConfigPath + ".tmp";
            File.WriteAllText(tmp, json);
            File.Copy(tmp, ConfigPath, overwrite: true);
            File.Delete(tmp);
            LastError = null;
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
        }
    }
}
