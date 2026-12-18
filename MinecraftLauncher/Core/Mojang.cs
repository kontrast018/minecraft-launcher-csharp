using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MinecraftLauncher.Core;

public record Artifact(string Url, string Path, string Sha1);

/// <summary>Манифест, загрузка версий, библиотек, нативов и ассетов Mojang.</summary>
public static class Mojang
{
    const string ManifestUrl = "https://piston-meta.mojang.com/mc/game/version_manifest_v2.json";
    const string AssetUrl = "https://resources.download.minecraft.net";
    public const string OsName = "windows";

    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(2) };

    public static async Task<List<string>> GetReleasesAsync()
    {
        var manifest = JsonNode.Parse(await Http.GetStringAsync(ManifestUrl))!;
        return manifest["versions"]!.AsArray()
            .Where(v => (string?)v!["type"] == "release")
            .Select(v => (string)v!["id"]!)
            .ToList();
    }

    public static string VersionsDir => Path.Combine(Paths.GameDir, "versions");

    public static string VersionDir(string id) => Path.Combine(VersionsDir, id);

    public static string VersionJsonPath(string id) => Path.Combine(VersionDir(id), id + ".json");

    public static bool IsInstalled(string id) =>
        File.Exists(Path.Combine(VersionDir(id), id + ".jar"));

    public static JsonNode LoadVersionJson(string id) =>
        JsonNode.Parse(File.ReadAllText(VersionJsonPath(id)))!;

    public static void SaveVersionJson(string id, JsonNode json)
    {
        Directory.CreateDirectory(VersionDir(id));
        File.WriteAllText(VersionJsonPath(id),
            json.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
    }

    /// <summary>Базовая ванильная версия (по цепочке inheritsFrom), у которой лежит client jar.</summary>
    public static string BaseVersionId(string id, int depth = 0)
    {
        if (depth > 8) return id;
        var v = LoadVersionJson(id);
        var parent = (string?)v["inheritsFrom"];
        return string.IsNullOrEmpty(parent) ? id : BaseVersionId(parent, depth + 1);
    }

    /// <summary>Версия с учётом inheritsFrom: библиотеки и аргументы родителя + загрузчика.</summary>
    public static JsonNode LoadMergedVersion(string id) => LoadMergedVersion(id, 0);

    static JsonNode LoadMergedVersion(string id, int depth)
    {
        var v = LoadVersionJson(id);
        var parentId = (string?)v["inheritsFrom"];
        if (string.IsNullOrEmpty(parentId) || depth > 8) return v;
        return MergeVersion(LoadMergedVersion(parentId, depth + 1), v);
    }

    static JsonNode MergeVersion(JsonNode parent, JsonNode child)
    {
        var result = parent.DeepClone();

        foreach (var key in new[] { "mainClass", "type", "assetIndex", "assets", "javaVersion",
                                    "downloads", "releaseTime", "time", "minimumLauncherVersion" })
        {
            if (child[key] != null) result[key] = child[key]!.DeepClone();
        }
        if (child["id"] != null) result["id"] = child["id"]!.DeepClone();

        // Библиотеки: дочерние перекрывают родительские с тем же именем.
        var childLibs = child["libraries"]?.AsArray() ?? new JsonArray();
        var childNames = childLibs.Select(l => (string?)l?["name"])
                                  .Where(n => n != null)
                                  .ToHashSet(StringComparer.OrdinalIgnoreCase)!;

        var libs = new JsonArray();
        foreach (var lib in parent["libraries"]?.AsArray() ?? new JsonArray())
        {
            var name = (string?)lib?["name"];
            if (name != null && childNames.Contains(name)) continue;
            libs.Add(lib!.DeepClone());
        }
        foreach (var lib in childLibs) libs.Add(lib!.DeepClone());
        result["libraries"] = libs;

        // Аргументы: сначала родительские, затем загрузчика.
        if (parent["arguments"] is JsonObject || child["arguments"] is JsonObject)
        {
            var merged = new JsonObject();
            foreach (var key in new[] { "game", "jvm" })
            {
                var list = new JsonArray();
                if (parent["arguments"]?[key] is JsonArray a)
                    foreach (var item in a) list.Add(item!.DeepClone());
                if (child["arguments"]?[key] is JsonArray b)
                    foreach (var item in b) list.Add(item!.DeepClone());
                merged[key] = list;
            }
            result["arguments"] = merged;
            result.AsObject().Remove("minecraftArguments");
        }

        if (child["minecraftArguments"] != null)
            result["minecraftArguments"] = child["minecraftArguments"]!.DeepClone();

        result.AsObject().Remove("inheritsFrom");
        return result;
    }

    // ---------- Установка ----------

    /// <param name="progress">Строка статуса для журнала.</param>
    /// <param name="percent">Доля скачанных файлов, 0..1. Необязательна.</param>
    public static async Task<JsonNode> InstallAsync(string id, Action<string> progress, Action<double> percent = null)
    {
        progress(Strings.T("step_manifest", id));
        var manifest = JsonNode.Parse(await Http.GetStringAsync(ManifestUrl))!;
        var entry = manifest["versions"]!.AsArray()
            .FirstOrDefault(v => (string?)v!["id"] == id)
            ?? throw new InvalidOperationException($"Версия {id} не найдена");
        var vjson = JsonNode.Parse(await Http.GetStringAsync((string)entry["url"]!))!;

        var vdir = VersionDir(id);
        Directory.CreateDirectory(vdir);
        File.WriteAllText(Path.Combine(vdir, id + ".json"),
            vjson.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));

        var client = vjson["downloads"]!["client"]!;
        var (cp, natives) = CollectLibraries(vjson);
        var libJobs = cp.Concat(natives).Select(a => (a.Url, LibFile(a), a.Sha1)).ToList();
        var assetJobs = await PrepareAssetsAsync(vjson);

        int total = 1 + libJobs.Count + assetJobs.Count;
        int done = 0;
        void Step()
        {
            int d = Interlocked.Increment(ref done);
            percent?.Invoke(total <= 0 ? 1 : Math.Min(1.0, (double)d / total));
        }

        progress(Strings.T("step_client"));
        await DownloadAsync((string)client["url"]!, Path.Combine(vdir, id + ".jar"), (string?)client["sha1"]);
        Step();

        progress(Strings.T("step_libs"));
        await DownloadAllAsync(libJobs, 8, Step);

        progress(Strings.T("step_natives"));
        ExtractNatives(natives.Select(LibFile), Path.Combine(vdir, "natives"));

        progress(Strings.T("assets_count", assetJobs.Count));
        await DownloadAllAsync(assetJobs, 16, Step);

        progress(Strings.T("version_installed", id));
        percent?.Invoke(1);
        return vjson;
    }

    static async Task<List<(string Url, string Path, string Sha1)>> PrepareAssetsAsync(JsonNode vjson)
    {
        var idx = vjson["assetIndex"]!;
        var indexPath = Path.Combine(Paths.GameDir, "assets", "indexes", (string)idx["id"]! + ".json");
        await DownloadAsync((string)idx["url"]!, indexPath, (string?)idx["sha1"]);

        var objects = JsonNode.Parse(File.ReadAllText(indexPath))!["objects"]!.AsObject();
        var jobs = new List<(string Url, string Path, string Sha1)>();
        foreach (var kv in objects)
        {
            var h = (string)kv.Value!["hash"]!;
            var path = Path.Combine(Paths.GameDir, "assets", "objects", h[..2], h);
            jobs.Add(($"{AssetUrl}/{h[..2]}/{h}", path, h));
        }
        return jobs;
    }

    // ---------- Загрузка файлов ----------

    static string Sha1Of(string path)
    {
        using var fs = File.OpenRead(path);
        return Convert.ToHexString(SHA1.HashData(fs)).ToLowerInvariant();
    }

    public static async Task DownloadAsync(string url, string path, string sha1)
    {
        if (File.Exists(path) && (sha1 == null || Sha1Of(path) == sha1)) return;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var resp = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
        resp.EnsureSuccessStatusCode();
        await using (var fs = File.Create(path))
            await resp.Content.CopyToAsync(fs);
        if (sha1 != null && Sha1Of(path) != sha1)
        {
            File.Delete(path);
            throw new IOException($"Контрольная сумма не совпала: {path}");
        }
    }

    public static async Task DownloadFileAsync(string url, string path)
    {
        if (File.Exists(path)) return;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var resp = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
        resp.EnsureSuccessStatusCode();
        var tmp = path + ".part";
        await using (var fs = File.Create(tmp))
            await resp.Content.CopyToAsync(fs);
        File.Move(tmp, path, overwrite: true);
    }

    static async Task DownloadAllAsync(IEnumerable<(string Url, string Path, string Sha1)> jobs,
                                       int workers = 8, Action onEach = null)
    {
        // Один и тот же файл может быть указан несколько раз (разные правила ОС) —
        // качаем каждый путь только один раз, иначе потоки пишут в один файл одновременно.
        var unique = jobs.GroupBy(j => j.Path, StringComparer.OrdinalIgnoreCase).Select(g => g.First());
        using var gate = new SemaphoreSlim(workers);
        var tasks = unique.Select(async j =>
        {
            await gate.WaitAsync();
            try
            {
                await DownloadAsync(j.Url, j.Path, j.Sha1);
                onEach?.Invoke();
            }
            finally { gate.Release(); }
        });
        await Task.WhenAll(tasks);
    }

    /// <summary>Скачивает библиотеки профиля загрузчика (Fabric/Quilt/Forge).</summary>
    public static async Task DownloadLibrariesAsync(JsonNode version, Action<string> progress,
                                                    Action<double> percent)
    {
        var (cp, natives) = CollectLibraries(version);
        var jobs = cp.Concat(natives)
                     .Select(a => (Url: a.Url, Path: LibFile(a), Sha1: a.Sha1))
                     .GroupBy(j => j.Path, StringComparer.OrdinalIgnoreCase)
                     .Select(g => g.First())
                     .ToList();
        if (jobs.Count == 0) { percent(1); return; }

        progress(Strings.T("step_libs"));
        int total = jobs.Count, done = 0;
        await DownloadAllAsync(jobs, 8, () =>
        {
            int d = Interlocked.Increment(ref done);
            percent(Math.Min(1.0, (double)d / total));
        });
    }

    // ---------- Правила и библиотеки ----------

    /// <summary>Правила Mojang. Функции (demo, своё разрешение) считаются выключенными.</summary>
    public static bool RulesAllow(JsonNode rules)
    {
        if (rules is not JsonArray arr || arr.Count == 0) return true;
        bool allowed = false;
        foreach (var rule in arr)
        {
            if (rule!["features"] != null) continue;
            var os = rule["os"];
            if (os != null && (string?)os["name"] != OsName) continue;
            allowed = (string?)rule["action"] == "allow";
        }
        return allowed;
    }

    static Artifact ToArtifact(JsonNode n) =>
        n == null ? null : new Artifact((string)n["url"]!, (string)n["path"]!, (string)n["sha1"]);

    /// <summary>Путь в maven-репозитории: group:artifact:version[:classifier][@ext].</summary>
    static string MavenRelativePath(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        var ext = "jar";
        int at = name.IndexOf('@');
        if (at >= 0)
        {
            ext = name[(at + 1)..];
            name = name[..at];
        }
        var parts = name.Split(':');
        if (parts.Length < 3) return null;

        var group = parts[0];
        var artifact = parts[1];
        var version = parts[2];
        var classifier = parts.Length > 3 ? "-" + parts[3] : "";
        var file = $"{artifact}-{version}{classifier}.{ext}";
        return $"{group.Replace('.', '/')}/{artifact}/{version}/{file}";
    }

    static Artifact ArtifactOf(JsonNode lib)
    {
        var downloads = lib["downloads"];
        var artifact = ToArtifact(downloads?["artifact"]);
        if (artifact != null) return artifact;

        // Fabric/Quilt и часть Forge-библиотек задают только maven-координаты.
        var name = (string?)lib["name"];
        var url = (string?)lib["url"];
        if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(url)) return null;

        var path = MavenRelativePath(name);
        if (path == null) return null;
        return new Artifact(url.TrimEnd('/') + "/" + path, path, (string?)lib["sha1"]);
    }

    public static (List<Artifact> Classpath, List<Artifact> Natives) CollectLibraries(JsonNode vjson)
    {
        var cp = new List<Artifact>();
        var natives = new List<Artifact>();
        var seenCp = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenNat = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var lib in vjson["libraries"]?.AsArray() ?? new JsonArray())
        {
            if (!RulesAllow(lib!["rules"])) continue;
            var name = (string?)lib["name"] ?? "";
            if (name.Contains("natives-") && !name.Contains("natives-" + OsName)) continue;

            var downloads = lib["downloads"];
            var artifact = ArtifactOf(lib);
            if (artifact != null && seenCp.Add(artifact.Path)) cp.Add(artifact);

            var key = (string?)lib["natives"]?[OsName];
            if (key != null)
            {
                var nat = ToArtifact(downloads?["classifiers"]?[key.Replace("${arch}", "64")]);
                if (nat != null && seenNat.Add(nat.Path)) natives.Add(nat);
            }
            else if (artifact != null && name.Contains("natives-" + OsName))
            {
                if (seenNat.Add(artifact.Path)) natives.Add(artifact);
            }
        }
        return (cp, natives);
    }

    static string LibFile(Artifact a) => Path.Combine(Paths.GameDir, "libraries", a.Path);

    public static List<string> LibraryPaths(JsonNode vjson) =>
        CollectLibraries(vjson).Classpath.Select(LibFile).ToList();

    static void ExtractNatives(IEnumerable<string> jars, string dir)
    {
        Directory.CreateDirectory(dir);
        foreach (var jar in jars)
        {
            using var zip = ZipFile.OpenRead(jar);
            foreach (var e in zip.Entries)
            {
                if (e.FullName.StartsWith("META-INF") || e.FullName.EndsWith("/")) continue;
                var dest = Path.Combine(dir, e.FullName);
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                e.ExtractToFile(dest, overwrite: true);
            }
        }
    }
}
