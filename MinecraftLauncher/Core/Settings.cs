using System.Text.Json;

namespace MinecraftLauncher.Core;

public static class Paths
{
    // Всё хранится рядом с .exe
    public static readonly string Root = AppContext.BaseDirectory;
    public static readonly string DataDir = Path.Combine(Root, "launcher_data");
    public static readonly string GameDir = Path.Combine(Root, "minecraft");
    public static readonly string RuntimeDir = Path.Combine(DataDir, "runtime");
    public static readonly string InstancesDir = Path.Combine(Root, "instances");
}

public class Settings
{
    public int RamMb { get; set; } = 2048;
    public bool Fullscreen { get; set; } = false;
    public string Language { get; set; } = "ru";   // "ru" или "en"
    public string UiStyle { get; set; } = "classic"; // "classic" или "discord"
    public bool HolidayThemes { get; set; } = true;  // праздничное оформление по дате ПК
    public string JavaPath { get; set; } = "";     // пусто = автоустановка Java
    public string MicrosoftClientId { get; set; } = ""; // пусто = встроенный публичный client ID

    static readonly string FilePath = Path.Combine(Paths.DataDir, "settings.json");

    public static Settings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new Settings();
        }
        catch (JsonException) { /* повреждённый файл — значения по умолчанию */ }
        return new Settings();
    }

    public void Save()
    {
        Directory.CreateDirectory(Paths.DataDir);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }
}
