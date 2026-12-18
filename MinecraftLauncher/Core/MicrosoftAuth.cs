using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MinecraftLauncher.Core;

/// <summary>Данные device-code входа, которые показываются пользователю.</summary>
public sealed class DeviceCodeInfo
{
    public string DeviceCode { get; set; } = "";
    public string UserCode { get; set; } = "";
    public string VerificationUri { get; set; } = "";
    public int IntervalSeconds { get; set; } = 5;
    public DateTime ExpiresAt { get; set; } = DateTime.UtcNow.AddMinutes(15);
}

/// <summary>Профиль Minecraft, полученный после входа через Microsoft.</summary>
public sealed class MicrosoftProfile
{
    public string Name { get; set; } = "";
    public string Uuid { get; set; } = "";
    public string AccessToken { get; set; } = "";
    public string RefreshToken { get; set; } = "";
    public long ExpiresAtUnix { get; set; }
}

/// <summary>Вход через Microsoft по device-code (без браузерного редиректа).</summary>
public static class MicrosoftAuth
{
    /// <summary>Публичный client ID лаунчера Minecraft: Java Edition. Можно переопределить в настройках.</summary>
    public const string DefaultClientId = "00000000402b5328";

    const string Scope = "service::user.auth.xboxlive.com::MBI_SSL";
    const string DeviceCodeUrl = "https://login.live.com/oauth20_connect.srf";
    const string TokenUrl = "https://login.live.com/oauth20_token.srf";
    const string XblUrl = "https://user.auth.xboxlive.com/user/authenticate";
    const string XstsUrl = "https://xsts.auth.xboxlive.com/xsts/authorize";
    const string McLoginUrl = "https://api.minecraftservices.com/authentication/login_with_xbox";
    const string McProfileUrl = "https://api.minecraftservices.com/minecraft/profile";

    static readonly HttpClient Http = CreateHttp();

    static HttpClient CreateHttp()
    {
        var http = new HttpClient { Timeout = TimeSpan.FromSeconds(45) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("MinecraftLauncher/0.4");
        return http;
    }

    // ---------- device code ----------

    public static async Task<DeviceCodeInfo> BeginAsync(string clientId, CancellationToken ct = default)
    {
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = clientId,
            ["scope"] = Scope,
            ["response_type"] = "device_code",
        });

        using var resp = await Http.PostAsync(DeviceCodeUrl, form, ct);
        var body = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException(LiveError(body) ?? $"HTTP {(int)resp.StatusCode}");

        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;

        int interval = (int?)ReadNumber(root, "interval") ?? 5;
        int expires = (int?)ReadNumber(root, "expires_in") ?? 900;

        return new DeviceCodeInfo
        {
            DeviceCode = ReadString(root, "device_code") ?? "",
            UserCode = ReadString(root, "user_code") ?? "",
            VerificationUri = ReadString(root, "verification_uri")
                              ?? ReadString(root, "verification_url")
                              ?? "https://www.microsoft.com/link",
            IntervalSeconds = Math.Max(3, interval),
            ExpiresAt = DateTime.UtcNow.AddSeconds(Math.Max(60, expires)),
        };
    }

    /// <summary>Ждёт, пока пользователь введёт код, и возвращает готовый профиль Minecraft.</summary>
    public static async Task<MicrosoftProfile> WaitForLoginAsync(DeviceCodeInfo code, string clientId,
                                                               CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(code.DeviceCode))
            throw new InvalidOperationException(Strings.T("ms_bad_code"));

        while (DateTime.UtcNow < code.ExpiresAt)
        {
            await Task.Delay(TimeSpan.FromSeconds(code.IntervalSeconds), ct);

            using var form = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["client_id"] = clientId,
                ["grant_type"] = "urn:ietf:params:oauth:grant-type:device_code",
                ["device_code"] = code.DeviceCode,
            });

            using var resp = await Http.PostAsync(TokenUrl, form, ct);
            var body = await resp.Content.ReadAsStringAsync(ct);

            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;

            if (root.TryGetProperty("error", out var err))
            {
                var name = err.GetString();
                if (name == "authorization_pending") continue;
                if (name == "slow_down") { code.IntervalSeconds += 5; continue; }
                throw new InvalidOperationException(LiveError(body) ?? name ?? Strings.T("ms_login_unknown"));
            }

            var accessToken = ReadString(root, "access_token");
            var refreshToken = ReadString(root, "refresh_token");
            if (string.IsNullOrEmpty(accessToken))
                throw new InvalidOperationException(Strings.T("ms_bad_code"));

            return await ExchangeForMinecraftAsync(accessToken, refreshToken, ct);
        }

        throw new TimeoutException(Strings.T("ms_login_expired"));
    }

    /// <summary>Обновляет истёкший токен по refresh token.</summary>
    public static async Task<MicrosoftProfile> RefreshAsync(string refreshToken, string clientId,
                                                            CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(refreshToken))
            throw new InvalidOperationException(Strings.T("ms_relogin"));

        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = clientId,
            ["grant_type"] = "refresh_token",
            ["refresh_token"] = refreshToken,
        });

        using var resp = await Http.PostAsync(TokenUrl, form, ct);
        var body = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException(LiveError(body) ?? Strings.T("ms_relogin"));

        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;

        var accessToken = ReadString(root, "access_token")
                          ?? throw new InvalidOperationException(Strings.T("ms_relogin"));
        var newRefresh = ReadString(root, "refresh_token") ?? refreshToken;

        return await ExchangeForMinecraftAsync(accessToken, newRefresh, ct);
    }

    // ---------- Xbox Live -> Minecraft ----------

    static async Task<MicrosoftProfile> ExchangeForMinecraftAsync(string liveToken, string refreshToken,
                                                                  CancellationToken ct)
    {
        // 1. Xbox Live
        var xbl = await PostJsonAsync(XblUrl, new Dictionary<string, object>
        {
            ["Properties"] = new Dictionary<string, object>
            {
                ["AuthMethod"] = "RPS",
                ["SiteName"] = "user.auth.xboxlive.com",
                ["RpsTicket"] = "d=" + liveToken,
            },
            ["RelyingParty"] = "http://auth.xboxlive.com",
            ["TokenType"] = "JWT",
        }, ct);

        var xblToken = (string)xbl["Token"];
        var uhs = (string)xbl["DisplayClaims"]?["xui"]?[0]?["uhs"];
        if (string.IsNullOrEmpty(xblToken) || string.IsNullOrEmpty(uhs))
            throw new InvalidOperationException(Strings.T("ms_login_unknown"));

        // 2. XSTS
        var xsts = await PostJsonAsync(XstsUrl, new Dictionary<string, object>
        {
            ["Properties"] = new Dictionary<string, object>
            {
                ["SandboxId"] = "RETAIL",
                ["UserTokens"] = new[] { xblToken },
            },
            ["RelyingParty"] = "rp://api.minecraftservices.com/",
            ["TokenType"] = "JWT",
        }, ct, XboxError);

        var xstsToken = (string)xsts["Token"];
        if (string.IsNullOrEmpty(xstsToken))
            throw new InvalidOperationException(Strings.T("ms_login_unknown"));

        // 3. Токен Minecraft
        var mc = await PostJsonAsync(McLoginUrl, new Dictionary<string, object>
        {
            ["identityToken"] = $"XBL3.0 x={uhs};{xstsToken}",
        }, ct);

        var mcToken = (string)mc["access_token"];
        if (string.IsNullOrEmpty(mcToken))
            throw new InvalidOperationException(Strings.T("ms_login_unknown"));
        int expiresIn = (int?)mc["expires_in"] ?? 86400;

        // 4. Профиль (ник и UUID)
        using var request = new HttpRequestMessage(HttpMethod.Get, McProfileUrl);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", mcToken);
        using var resp = await Http.SendAsync(request, ct);
        var profileBody = await resp.Content.ReadAsStringAsync(ct);

        if (resp.StatusCode == HttpStatusCode.NotFound)
            throw new InvalidOperationException(Strings.T("ms_not_owned"));
        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException(Strings.T("ms_login_error_http", (int)resp.StatusCode));

        var profile = JsonNode.Parse(profileBody);
        var name = (string)profile?["name"];
        var uuid = (string)profile?["id"];
        if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(uuid))
            throw new InvalidOperationException(Strings.T("ms_not_owned"));

        return new MicrosoftProfile
        {
            Name = name,
            Uuid = uuid,
            AccessToken = mcToken,
            RefreshToken = refreshToken ?? "",
            ExpiresAtUnix = DateTimeOffset.UtcNow.AddSeconds(expiresIn).ToUnixTimeSeconds(),
        };
    }

    static async Task<JsonNode> PostJsonAsync(string url, object payload, CancellationToken ct,
                                              Func<string, string> specialError = null)
    {
        var json = JsonSerializer.Serialize(payload);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var resp = await Http.PostAsync(url, content, ct);
        var body = await resp.Content.ReadAsStringAsync(ct);

        if (!resp.IsSuccessStatusCode)
        {
            var friendly = specialError?.Invoke(body) ?? LiveError(body) ?? XboxError(body);
            throw new InvalidOperationException(friendly ?? Strings.T("ms_login_error_http", (int)resp.StatusCode));
        }

        return JsonNode.Parse(body)!;
    }

    static string LiveError(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            if (root.TryGetProperty("error_description", out var d) && d.ValueKind == JsonValueKind.String)
                return d.GetString();
            if (root.TryGetProperty("error", out var e) && e.ValueKind == JsonValueKind.String)
                return e.GetString();
        }
        catch { }
        return null;
    }

    static string XboxError(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (!doc.RootElement.TryGetProperty("XErr", out var xerr)) return null;
            long code = xerr.ValueKind == JsonValueKind.Number ? xerr.GetInt64() :
                        long.TryParse(xerr.GetString(), out var n) ? n : 0;
            return code switch
            {
                2148916233 => Strings.T("ms_no_xbox"),
                2148916235 => Strings.T("ms_region"),
                2148916236 or 2148916237 => Strings.T("ms_adult"),
                2148916238 => Strings.T("ms_child"),
                _ => null,
            };
        }
        catch { return null; }
    }

    static string ReadString(JsonElement root, string name) =>
        root.ValueKind == JsonValueKind.Object && root.TryGetProperty(name, out var p) &&
        p.ValueKind == JsonValueKind.String ? p.GetString() : null;

    static double? ReadNumber(JsonElement root, string name)
    {
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty(name, out var p)) return null;
        if (p.ValueKind == JsonValueKind.Number && p.TryGetDouble(out var d)) return d;
        if (p.ValueKind == JsonValueKind.String && double.TryParse(p.GetString(), out var s)) return s;
        return null;
    }
}
