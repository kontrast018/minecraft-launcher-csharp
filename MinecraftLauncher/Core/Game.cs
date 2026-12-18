using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace MinecraftLauncher.Core;

public record Account(string Username, string Uuid, string AccessToken, string Type);

/// <summary>Сборка команды запуска и сам запуск игры.</summary>
public static class Game
{
    public const string LauncherName = "MyLauncher";
    public const string LauncherVersion = "0.5";

    /// <summary>Офлайн-аккаунт: UUID по стандартному алгоритму Minecraft.</summary>
    public static Account OfflineAccount(string name)
    {
        var b = MD5.HashData(Encoding.UTF8.GetBytes("OfflinePlayer:" + name));
        b[6] = (byte)((b[6] & 0x0F) | 0x30);
        b[8] = (byte)((b[8] & 0x3F) | 0x80);
        var h = Convert.ToHexString(b).ToLowerInvariant();
        var uuid = $"{h[..8]}-{h[8..12]}-{h[12..16]}-{h[16..20]}-{h[20..]}";
        return new Account(name, uuid, "0", "offline");
    }

    static string Subst(string text, Dictionary<string, string> values) =>
        Regex.Replace(text, @"\$\{(\w+)\}", m => values.TryGetValue(m.Groups[1].Value, out var v) ? v : "");

    static List<string> ResolveArgs(JsonArray items, Dictionary<string, string> values)
    {
        var output = new List<string>();
        if (items == null) return output;
        foreach (var item in items)
        {
            if (item is JsonValue jv && jv.TryGetValue<string>(out var s))
            {
                output.Add(Subst(s, values));
            }
            else if (item is JsonObject obj && Mojang.RulesAllow(obj["rules"]))
            {
                var val = obj["value"];
                if (val is JsonArray arr)
                    foreach (var p in arr) output.Add(Subst((string)p!, values));
                else
                    output.Add(Subst((string)val!, values));
            }
        }
        return output;
    }

    static void SetGameLanguage(string gameDir, string language)
    {
        var code = language == "en" ? "en_us" : "ru_ru";
        Directory.CreateDirectory(gameDir);
        var path = Path.Combine(gameDir, "options.txt");
        var lines = File.Exists(path) ? File.ReadAllLines(path).ToList() : new List<string>();
        bool found = false;
        for (int i = 0; i < lines.Count; i++)
        {
            if (lines[i].StartsWith("lang:"))
            {
                lines[i] = "lang:" + code;
                found = true;
            }
        }
        if (!found) lines.Add("lang:" + code);
        File.WriteAllLines(path, lines);
    }

    public static Process Launch(string versionId, Account acc, string java, int ramMb,
                                 bool fullscreen, string language, string gameDir)
    {
        SetGameLanguage(gameDir, language);

        var v = Mojang.LoadMergedVersion(versionId);
        var vdir = Mojang.VersionDir(versionId);
        var baseId = Mojang.BaseVersionId(versionId);
        var natives = Path.Combine(Mojang.VersionDir(baseId), "natives");

        var ownJar = Path.Combine(vdir, versionId + ".jar");
        var jar = File.Exists(ownJar) ? ownJar : Path.Combine(Mojang.VersionDir(baseId), baseId + ".jar");
        var cp = string.Join(";", Mojang.LibraryPaths(v).Append(jar));

        var values = new Dictionary<string, string>
        {
            ["auth_player_name"] = acc.Username,
            ["auth_uuid"] = acc.Uuid,
            ["auth_access_token"] = acc.AccessToken,
            ["auth_session"] = acc.AccessToken,
            ["user_type"] = acc.Type == "microsoft" ? "msa" : "legacy",
            ["user_properties"] = "{}",
            ["version_name"] = versionId,
            ["version_type"] = (string)v["type"] ?? "release",
            ["game_directory"] = gameDir,
            ["assets_root"] = Path.Combine(Paths.GameDir, "assets"),
            ["assets_index_name"] = (string)v["assetIndex"]!["id"]!,
            ["natives_directory"] = natives,
            ["library_directory"] = Path.Combine(Paths.GameDir, "libraries"),
            ["classpath_separator"] = ";",
            ["launcher_name"] = LauncherName,
            ["launcher_version"] = LauncherVersion,
            ["classpath"] = cp,
            ["clientid"] = "",
            ["xuid"] = "",
            ["resolution_width"] = "854",
            ["resolution_height"] = "480",
        };

        var jvm = new List<string>();
        var game = new List<string>();
        if (v["arguments"] is JsonObject args)   // версии 1.13+
        {
            jvm = ResolveArgs(args["jvm"] as JsonArray, values);
            game = ResolveArgs(args["game"] as JsonArray, values);
        }
        else                                      // старые версии
        {
            jvm.Add($"-Djava.library.path={natives}");
            var legacy = (string)v["minecraftArguments"] ?? "";
            foreach (var part in legacy.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                game.Add(Subst(part, values));
        }

        if (fullscreen) game.Add("--fullscreen");
        if (!jvm.Any(a => a == "-cp" || a == "-classpath"))
        {
            jvm.Add("-cp");
            jvm.Add(cp);
        }

        var psi = new ProcessStartInfo
        {
            FileName = java,
            WorkingDirectory = gameDir,
            UseShellExecute = false,
        };
        psi.ArgumentList.Add($"-Xmx{ramMb}M");
        psi.ArgumentList.Add($"-Xms{Math.Min(ramMb, 512)}M");
        foreach (var a in jvm) psi.ArgumentList.Add(a);
        psi.ArgumentList.Add((string)v["mainClass"]!);
        foreach (var a in game) psi.ArgumentList.Add(a);

        return Process.Start(psi)!;
    }
}
