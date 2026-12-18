using System.Diagnostics;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace MinecraftLauncher.Core;

/// <summary>Загрузчики модов: получение версий и установка профиля.</summary>
public static class Loaders
{
    public const string Vanilla = "vanilla";
    public const string Fabric = "fabric";
    public const string Quilt = "quilt";
    public const string Forge = "forge";
    public const string NeoForge = "neoforge";

    public static readonly (string Id, string Name)[] All =
    {
        (Vanilla, "Vanilla"),
        (Fabric, "Fabric"),
        (Quilt, "Quilt"),
        (Forge, "Forge"),
        (NeoForge, "NeoForge"),
    };

    public static string Name(string id) =>
        All.FirstOrDefault(l => l.Id == id).Name ?? id;

    public static bool SupportsMods(string id) => id != Vanilla;

    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(3) };

    static Loaders()
    {
        try { Http.DefaultRequestHeaders.UserAgent.ParseAdd("MinecraftLauncher/0.5"); } catch { }
    }

    public static string PreviewVersionId(string loader, string game, string loaderVersion)
    {
        if (string.IsNullOrEmpty(loaderVersion)) return "";
        return loader switch
        {
            Fabric => $"fabric-loader-{loaderVersion}-{game}",
            Quilt => $"quilt-loader-{loaderVersion}-{game}",
            Forge => $"{game}-forge-{loaderVersion}",
            NeoForge => game == "1.20.1" ? $"{game}-forge-{loaderVersion}" : $"neoforge-{loaderVersion}",
            _ => game,
        };
    }

    public static bool IsInstalled(BuildInfo build)
    {
        if (build == null || string.IsNullOrEmpty(build.VersionId)) return false;
        try
        {
            if (!File.Exists(Mojang.VersionJsonPath(build.VersionId))) return false;
            var baseId = Mojang.BaseVersionId(build.VersionId);
            return Mojang.IsInstalled(baseId);
        }
        catch
        {
            return false;
        }
    }

    // ================= список версий загрузчика =================

    public static async Task<List<string>> GetLoaderVersionsAsync(string loader, string game)
    {
        try
        {
            switch (loader)
            {
                case Fabric:
                {
                    var arr = JsonNode.Parse(await Http.GetStringAsync(
                        $"https://meta.fabricmc.net/v2/versions/loader/{game}"))!.AsArray();
                    return arr.Select(v => (string?)v!["loader"]?["version"])
                              .Where(v => !string.IsNullOrEmpty(v))
                              .Take(60).ToList()!;
                }
                case Quilt:
                {
                    var arr = JsonNode.Parse(await Http.GetStringAsync(
                        $"https://meta.quiltmc.org/v3/versions/loader/{game}"))!.AsArray();
                    return arr.Select(v => (string?)v!["loader"]?["version"])
                              .Where(v => !string.IsNullOrEmpty(v))
                              .Take(60).ToList()!;
                }
                case Forge:
                {
                    var versions = await ForgeVersionsAsync();
                    return versions.Where(v => v.StartsWith(game + "-", StringComparison.Ordinal))
                                   .Select(v => v[(game.Length + 1)..])
                                   .Reverse().Take(60).ToList();
                }
                case NeoForge:
                {
                    var versions = await NeoForgeVersionsAsync(game);
                    return versions.Take(60).ToList();
                }
                default:
                    return new List<string>();
            }
        }
        catch
        {
            return new List<string>();
        }
    }

    static async Task<List<string>> ForgeVersionsAsync()
    {
        var xml = await Http.GetStringAsync("https://maven.minecraftforge.net/net/minecraftforge/forge/maven-metadata.xml");
        return Regex.Matches(xml, @"<version>([^<]+)</version>")
                    .Select(m => m.Groups[1].Value)
                    .Where(v => !v.Contains("-beta", StringComparison.OrdinalIgnoreCase))
                    .ToList();
    }

    static async Task<List<string>> NeoForgeVersionsAsync(string game)
    {
        if (game == "1.20.1")
        {
            var xml = await Http.GetStringAsync("https://maven.neoforged.net/releases/net/neoforged/forge/maven-metadata.xml");
            return Regex.Matches(xml, @"<version>([^<]+)</version>")
                        .Select(m => m.Groups[1].Value)
                        .Where(v => v.StartsWith(game + "-", StringComparison.Ordinal))
                        .Select(v => v[(game.Length + 1)..])
                        .Reverse().ToList();
        }

        var prefix = (game.StartsWith("1.", StringComparison.Ordinal) ? game[2..] : game) + ".";
        var meta = await Http.GetStringAsync("https://maven.neoforged.net/releases/net/neoforged/neoforge/maven-metadata.xml");
        return Regex.Matches(meta, @"<version>([^<]+)</version>")
                    .Select(m => m.Groups[1].Value)
                    .Where(v => v.StartsWith(prefix, StringComparison.Ordinal) &&
                                !v.Contains("beta", StringComparison.OrdinalIgnoreCase))
                    .Reverse().ToList();
    }

    // ================= установка =================

    public static async Task InstallAsync(BuildInfo build, string customJava,
                                          Action<string> progress, Action<double> percent)
    {
        if (build == null) throw new InvalidOperationException(Strings.T("build_exists"));

        progress(Strings.T("step_base", build.GameVersion));
        var vjson = await Mojang.InstallAsync(build.GameVersion, progress, p => percent(p * 0.85));

        if (build.Loader == Vanilla)
        {
            build.VersionId = build.GameVersion;
            percent(1);
            return;
        }

        var loaderVersion = build.LoaderVersion;
        if (string.IsNullOrEmpty(loaderVersion))
        {
            var list = await GetLoaderVersionsAsync(build.Loader, build.GameVersion);
            loaderVersion = list.FirstOrDefault()
                ?? throw new InvalidOperationException(Strings.T("loader_no_versions", Name(build.Loader), build.GameVersion));
        }

        progress(Strings.T("step_loader", Name(build.Loader)));

        if (build.Loader is Fabric or Quilt)
        {
            var profile = await LoaderProfileAsync(build.Loader, build.GameVersion, loaderVersion);
            var id = (string?)profile["id"]
                ?? throw new InvalidOperationException(Strings.T("loader_no_profile"));

            Mojang.SaveVersionJson(id, profile);
            await Mojang.DownloadLibrariesAsync(profile, progress, p => percent(0.85 + p * 0.15));

            build.VersionId = id;
            build.LoaderVersion = loaderVersion;
            percent(1);
            return;
        }

        // Forge / NeoForge: официальный установщик.
        var major = JavaRuntime.RequiredMajor(vjson);
        var java = await JavaRuntime.EnsureAsync(major, customJava, progress);
        percent(-1);

        var idForge = await InstallForgeLikeAsync(build, loaderVersion, java, progress);
        build.VersionId = idForge;
        build.LoaderVersion = loaderVersion;
    }

    static async Task<JsonNode> LoaderProfileAsync(string loader, string game, string version)
    {
        var url = loader == Fabric
            ? $"https://meta.fabricmc.net/v2/versions/loader/{game}/{version}/profile/json"
            : $"https://meta.quiltmc.org/v3/versions/loader/{game}/{version}/profile/json";
        return JsonNode.Parse(await Http.GetStringAsync(url))!;
    }

    static string ConsoleJava(string javaw)
    {
        if (string.IsNullOrEmpty(javaw)) return javaw;
        var java = Path.Combine(Path.GetDirectoryName(javaw)!, "java.exe");
        return File.Exists(java) ? java : javaw;
    }

    static async Task<string> InstallForgeLikeAsync(BuildInfo build, string loaderVersion,
                                                    string javaw, Action<string> progress)
    {
        Directory.CreateDirectory(Paths.GameDir);

        var launcherProfiles = Path.Combine(Paths.GameDir, "launcher_profiles.json");
        if (!File.Exists(launcherProfiles))
            File.WriteAllText(launcherProfiles,
                "{\"profiles\":{},\"settings\":{\"language\":\"en_us\"},\"version\":3}");

        string full, artifact, url;
        if (build.Loader == Forge)
        {
            full = $"{build.GameVersion}-{loaderVersion}";
            artifact = "forge";
            url = $"https://maven.minecraftforge.net/net/minecraftforge/forge/{full}/forge-{full}-installer.jar";
        }
        else
        {
            (artifact, full) = NeoCoords(build.GameVersion, loaderVersion);
            url = artifact == "forge"
                ? $"https://maven.neoforged.net/releases/net/neoforged/forge/{full}/forge-{full}-installer.jar"
                : $"https://maven.neoforged.net/releases/net/neoforged/neoforge/{full}/neoforge-{full}-installer.jar";
        }

        var cache = Path.Combine(Paths.DataDir, "cache");
        Directory.CreateDirectory(cache);
        var installer = Path.Combine(cache, $"{artifact}-{full}-installer.jar");
        if (!File.Exists(installer))
        {
            progress(Strings.T("step_installer_download", Name(build.Loader)));
            await Mojang.DownloadFileAsync(url, installer);
        }

        var before = SnapshotVersions();
        progress(Strings.T("step_installer_run", Name(build.Loader)));
        await RunInstallerAsync(ConsoleJava(javaw), installer, Paths.GameDir);

        var after = SnapshotVersions();
        var created = after.Except(before, StringComparer.OrdinalIgnoreCase)
                           .Where(IsForgeFolder)
                           .OrderByDescending(n => n, StringComparer.OrdinalIgnoreCase)
                           .ToList();

        var id = created.FirstOrDefault() ?? FindForgeVersion(build.GameVersion);
        if (string.IsNullOrEmpty(id))
            throw new InvalidOperationException(Strings.T("installer_no_version", Name(build.Loader)));

        return id;
    }

    static (string Artifact, string Full) NeoCoords(string game, string loaderVersion) =>
        game == "1.20.1"
            ? ("forge", $"{game}-{loaderVersion}")
            : ("neoforge", loaderVersion);

    static bool IsForgeFolder(string name) =>
        name.Contains("forge", StringComparison.OrdinalIgnoreCase) &&
        File.Exists(Mojang.VersionJsonPath(name));

    static HashSet<string> SnapshotVersions()
    {
        if (!Directory.Exists(Mojang.VersionsDir)) return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        return Directory.GetDirectories(Mojang.VersionsDir)
                        .Select(Path.GetFileName)
                        .Where(n => n != null)
                        .ToHashSet(StringComparer.OrdinalIgnoreCase)!;
    }

    static string FindForgeVersion(string game)
    {
        if (!Directory.Exists(Mojang.VersionsDir)) return null;
        foreach (var dir in Directory.GetDirectories(Mojang.VersionsDir)
                                     .OrderByDescending(Directory.GetLastWriteTimeUtc))
        {
            var id = Path.GetFileName(dir);
            if (!IsForgeFolder(id)) continue;
            try
            {
                var json = JsonNode.Parse(File.ReadAllText(Mojang.VersionJsonPath(id)));
                if ((string?)json?["inheritsFrom"] == game) return id;
            }
            catch { /* повреждённый json — пропускаем */ }
        }
        return null;
    }

    static async Task RunInstallerAsync(string java, string installer, string gameRoot)
    {
        var psi = new ProcessStartInfo
        {
            FileName = java,
            WorkingDirectory = gameRoot,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };
        psi.ArgumentList.Add("-jar");
        psi.ArgumentList.Add(installer);
        psi.ArgumentList.Add("--installClient");
        psi.ArgumentList.Add(gameRoot);

        using var proc = new Process { StartInfo = psi };
        var tail = new Queue<string>();
        void Add(string line)
        {
            if (string.IsNullOrWhiteSpace(line)) return;
            lock (tail)
            {
                tail.Enqueue(line.Trim());
                while (tail.Count > 14) tail.Dequeue();
            }
        }

        proc.OutputDataReceived += (_, e) => Add(e.Data);
        proc.ErrorDataReceived += (_, e) => Add(e.Data);

        proc.Start();
        proc.BeginOutputReadLine();
        proc.BeginErrorReadLine();
        await proc.WaitForExitAsync();

        if (proc.ExitCode != 0)
        {
            string details;
            lock (tail) details = string.Join(Environment.NewLine, tail);
            throw new InvalidOperationException(
                Strings.T("installer_failed", proc.ExitCode) + Environment.NewLine + details);
        }
    }
}
