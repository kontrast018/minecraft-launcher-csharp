using System.Text.Json;

namespace MinecraftLauncher.Core;

/// <summary>Одна сборка: версия игры, загрузчик и своя папка с модами и мирами.</summary>
public class BuildInfo
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string GameVersion { get; set; } = "";
    public string Loader { get; set; } = Loaders.Vanilla;
    public string LoaderVersion { get; set; } = "";
    /// <summary>Папка установленной версии внутри minecraft/versions.</summary>
    public string VersionId { get; set; } = "";
    /// <summary>Папка игры относительно корня лаунчера.</summary>
    public string Directory { get; set; } = "minecraft";
    public long CreatedAt { get; set; }

    public bool HasLoader => Loader != Loaders.Vanilla && !string.IsNullOrEmpty(Loader);

    public string LoaderName => Loaders.Name(Loader);

    /// <summary>Короткая подпись вида «Fabric 1.21.1».</summary>
    public string GameLabel => HasLoader ? $"{LoaderName} {GameVersion}" : GameVersion;

    public string FolderDisplay => string.IsNullOrEmpty(GameVersion) ? Name : $"{Name}  ·  {GameLabel}";

    public string Initials
    {
        get
        {
            var words = (Name ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0) return "?";
            if (words.Length == 1)
                return words[0].Length >= 2 ? words[0][..2].ToUpperInvariant() : words[0].ToUpperInvariant();
            return (char.ToUpperInvariant(words[0][0]).ToString() + char.ToUpperInvariant(words[1][0]));
        }
    }
}

/// <summary>Список сборок рядом с exe: launcher_data/builds.json.</summary>
public class BuildStore
{
    public List<BuildInfo> Builds { get; set; } = new();
    public string SelectedId { get; set; } = "";

    static string FilePath => Path.Combine(Paths.DataDir, "builds.json");

    public static BuildStore Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var store = JsonSerializer.Deserialize<BuildStore>(File.ReadAllText(FilePath));
                if (store != null)
                {
                    store.Builds ??= new List<BuildInfo>();
                    return store;
                }
            }
        }
        catch (JsonException) { /* повреждённый файл — начнём заново */ }
        return new BuildStore();
    }

    public void Save()
    {
        Directory.CreateDirectory(Paths.DataDir);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }

    public BuildInfo Selected =>
        Builds.FirstOrDefault(b => b.Id == SelectedId) ?? Builds.FirstOrDefault();

    public BuildInfo Add(string name, string gameVersion, string loader, string loaderVersion)
    {
        var id = "b-" + Guid.NewGuid().ToString("N")[..8];
        var build = new BuildInfo
        {
            Id = id,
            Name = name.Trim(),
            GameVersion = gameVersion,
            Loader = loader,
            LoaderVersion = loaderVersion ?? "",
            VersionId = Loaders.PreviewVersionId(loader, gameVersion, loaderVersion),
            Directory = "instances/" + id,
            CreatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
        };
        Builds.Add(build);
        SelectedId = build.Id;
        return build;
    }

    public static string DirOf(BuildInfo build)
    {
        var rel = string.IsNullOrWhiteSpace(build?.Directory) ? "minecraft" : build.Directory;
        return Path.GetFullPath(Path.Combine(Paths.Root, rel.Replace('/', Path.DirectorySeparatorChar)));
    }

    /// <summary>Удаляет папку сборки, но никогда не трогает общую папку minecraft.</summary>
    public static bool DeleteFolder(BuildInfo build)
    {
        if (build == null) return false;
        var dir = DirOf(build);
        var instances = Path.GetFullPath(Paths.InstancesDir);
        if (!dir.StartsWith(instances + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            return false;
        if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
        return true;
    }
}
