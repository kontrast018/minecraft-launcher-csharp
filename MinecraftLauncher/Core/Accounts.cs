using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MinecraftLauncher.Core;

/// <summary>Сохранённый аккаунт. Токены лежат зашифрованными через DPAPI.</summary>
public sealed class SavedAccount
{
    public string Id { get; set; } = "";
    public string Username { get; set; } = "";
    public string Uuid { get; set; } = "";
    public string Type { get; set; } = "offline";   // "offline" или "microsoft"

    public string RefreshToken { get; set; } = "";
    public string AccessToken { get; set; } = "";
    public long ExpiresAt { get; set; }

    [JsonIgnore] public bool IsMicrosoft => Type == "microsoft";
}

/// <summary>Список аккаунтов и выбранный аккаунт (launcher_data/accounts.json).</summary>
public sealed class AccountStore
{
    public List<SavedAccount> Accounts { get; set; } = new();
    public string SelectedId { get; set; } = "";

    static string FilePath => Path.Combine(Paths.DataDir, "accounts.json");

    [JsonIgnore]
    public SavedAccount Selected
    {
        get
        {
            var acc = Accounts.FirstOrDefault(a => a.Id == SelectedId) ?? Accounts.FirstOrDefault();
            if (acc != null) SelectedId = acc.Id;
            return acc;
        }
    }

    public static AccountStore Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var store = JsonSerializer.Deserialize<AccountStore>(File.ReadAllText(FilePath));
                if (store != null)
                {
                    store.Accounts ??= new List<SavedAccount>();
                    return store;
                }
            }
        }
        catch (Exception) { /* повреждённый файл — начинаем с пустого списка */ }
        return new AccountStore();
    }

    public void Save()
    {
        Directory.CreateDirectory(Paths.DataDir);
        File.WriteAllText(FilePath,
            JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }

    // ---------- DPAPI ----------

    public static string Protect(string value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        try
        {
            var bytes = ProtectedData.Protect(Encoding.UTF8.GetBytes(value), null,
                                              DataProtectionScope.CurrentUser);
            return "dpapi:" + Convert.ToBase64String(bytes);
        }
        catch
        {
            return value;   // на всякий случай: без шифрования, но вход не сломается
        }
    }

    public static string Unprotect(string value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        if (!value.StartsWith("dpapi:", StringComparison.Ordinal)) return value;
        try
        {
            var bytes = ProtectedData.Unprotect(Convert.FromBase64String(value[6..]), null,
                                                DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(bytes);
        }
        catch { return ""; }
    }
}
