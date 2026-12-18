using System.IO.Compression;
using System.Text.Json.Nodes;

namespace MinecraftLauncher.Core;

/// <summary>Автоустановка Java (Temurin JRE через Adoptium).</summary>
public static class JavaRuntime
{
    const string AdoptiumUrl =
        "https://api.adoptium.net/v3/binary/latest/{0}/ga/windows/x64/jre/hotspot/normal/eclipse";

    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(5) };

    /// <summary>Нужная версия Java из манифеста игры (старые версии без поля — Java 8).</summary>
    public static int RequiredMajor(JsonNode vjson) =>
        vjson["javaVersion"]?["majorVersion"]?.GetValue<int>() ?? 8;

    static string BaseDir(int major) => Path.Combine(Paths.RuntimeDir, $"java-{major}");

    public static string Find(int major)
    {
        var dir = BaseDir(major);
        if (!Directory.Exists(dir)) return null;
        return Directory.EnumerateFiles(dir, "javaw.exe", SearchOption.AllDirectories).FirstOrDefault();
    }

    /// <summary>Своя Java из настроек, если указана и существует. Иначе — установленная или скачанная.</summary>
    public static async Task<string> EnsureAsync(int major, string customPath, Action<string> progress)
    {
        if (!string.IsNullOrEmpty(customPath) && File.Exists(customPath)) return customPath;

        var existing = Find(major);
        if (existing != null) return existing;

        var dir = BaseDir(major);
        Directory.CreateDirectory(dir);
        var zipPath = Path.Combine(dir, "runtime.zip");

        progress(Strings.T("java_download", major));
        using (var resp = await Http.GetAsync(string.Format(AdoptiumUrl, major), HttpCompletionOption.ResponseHeadersRead))
        {
            resp.EnsureSuccessStatusCode();
            await using var fs = File.Create(zipPath);
            await resp.Content.CopyToAsync(fs);
        }

        progress(Strings.T("java_unpack", major));
        ZipFile.ExtractToDirectory(zipPath, dir, overwriteFiles: true);
        File.Delete(zipPath);

        return Find(major) ?? throw new IOException($"javaw.exe не найден после установки Java {major}");
    }
}
