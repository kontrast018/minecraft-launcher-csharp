using System.Text.Json.Nodes;

namespace MinecraftLauncher.Core;

public record ModHit(string Id, string Slug, string Title, string Description, long Downloads, string IconUrl = "");

/// <summary>Поиск и установка модов через Modrinth API.</summary>
public static class Modrinth
{
    const string Api = "https://api.modrinth.com/v2";

    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(5) };

    static Modrinth()
    {
        try { Http.DefaultRequestHeaders.UserAgent.ParseAdd("MinecraftLauncher/0.5"); } catch { }
    }

    public static string LoaderId(string loader) => loader switch
    {
        Loaders.Fabric => "fabric",
        Loaders.Quilt => "quilt",
        Loaders.Forge => "forge",
        Loaders.NeoForge => "neoforge",
        _ => "",
    };

    static string Facets(BuildInfo build)
    {
        var parts = new List<string> { "\"project_type:mod\"" };
        if (!string.IsNullOrEmpty(build.GameVersion)) parts.Add($"\"versions:{build.GameVersion}\"");
        var loader = LoaderId(build.Loader);
        if (!string.IsNullOrEmpty(loader)) parts.Add($"\"categories:{loader}\"");
        return "[" + string.Join(",", parts.Select(p => "[" + p + "]")) + "]";
    }

    public static async Task<List<ModHit>> SearchAsync(BuildInfo build, string query, int limit = 20)
    {
        if (build == null || !Loaders.SupportsMods(build.Loader)) return new List<ModHit>();

        var url = $"{Api}/search?query={Uri.EscapeDataString(query ?? "")}" +
                  $"&limit={limit}&index=relevance&facets={Uri.EscapeDataString(Facets(build))}";
        var json = JsonNode.Parse(await Http.GetStringAsync(url))!;

        var hits = new List<ModHit>();
        foreach (var hit in json["hits"]?.AsArray() ?? new JsonArray())
        {
            var id = (string?)hit?["project_id"];
            if (string.IsNullOrEmpty(id)) continue;
            hits.Add(new ModHit(
                id!,
                (string?)hit["slug"] ?? id!,
                (string?)hit["title"] ?? id!,
                (string?)hit["description"] ?? "",
                (long?)hit["downloads"] ?? 0,
                (string?)hit["icon_url"] ?? ""));
        }
        return hits;
    }

    /// <summary>Скачивает мод и обязательные зависимости в папку mods сборки.</summary>
    public static async Task<int> InstallAsync(BuildInfo build, string projectId,
                                               Action<string> log, CancellationToken token = default)
    {
        if (build == null || !Loaders.SupportsMods(build.Loader))
            throw new InvalidOperationException(Strings.T("mods_need_loader"));

        var modsDir = Path.Combine(BuildStore.DirOf(build), "mods");
        Directory.CreateDirectory(modsDir);

        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int count = 0;

        async Task InstallProject(string id)
        {
            if (string.IsNullOrEmpty(id) || !visited.Add(id)) return;
            token.ThrowIfCancellationRequested();

            var version = await PickVersionAsync(build, id);
            if (version == null) return;

            await DownloadVersionAsync(version, modsDir, log, token);
            count++;

            foreach (var dep in version["dependencies"]?.AsArray() ?? new JsonArray())
            {
                if ((string?)dep?["dependency_type"] != "required") continue;
                var depProject = (string?)dep["project_id"];
                if (string.IsNullOrEmpty(depProject)) continue;

                var depName = (string?)dep["project_id"];
                log(Strings.T("mods_dep", depName));
                await InstallProject(depProject!);
            }
        }

        await InstallProject(projectId);
        return count;
    }

    static async Task<JsonNode> PickVersionAsync(BuildInfo build, string projectId)
    {
        var game = Uri.EscapeDataString($"[\"{build.GameVersion}\"]");
        var loader = Uri.EscapeDataString($"[\"{LoaderId(build.Loader)}\"]");
        var url = $"{Api}/project/{projectId}/version?game_versions={game}&loaders={loader}";
        var arr = JsonNode.Parse(await Http.GetStringAsync(url))!.AsArray();
        return arr.Count > 0 ? arr[0] : null;
    }

    static async Task DownloadVersionAsync(JsonNode version, string modsDir,
                                           Action<string> log, CancellationToken token)
    {
        var files = version["files"]?.AsArray();
        if (files == null || files.Count == 0) return;

        JsonNode file = files.FirstOrDefault(f => (bool?)f?["primary"] == true) ?? files[0];
        var name = (string?)file?["filename"];
        var url = (string?)file?["url"];
        if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(url)) return;

        var dest = Path.Combine(modsDir, name);
        if (File.Exists(dest)) return;

        log(Strings.T("mods_downloading", name));
        using var resp = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, token);
        resp.EnsureSuccessStatusCode();
        var tmp = dest + ".part";
        await using (var fs = File.Create(tmp))
            await resp.Content.CopyToAsync(fs, token);
        File.Move(tmp, dest, overwrite: true);
    }
}
