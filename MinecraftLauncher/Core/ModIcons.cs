using System.Collections.Concurrent;
using System.Drawing;
using SkiaSharp;

namespace MinecraftLauncher.Core;

/// <summary>Загружает и кэширует иконки модов с CDN Modrinth (включая WebP).</summary>
public static class ModIcons
{
    static readonly HttpClient Http = CreateClient();
    static readonly ConcurrentDictionary<string, Task<Image>> Cache = new();

    static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        try { client.DefaultRequestHeaders.UserAgent.ParseAdd("MinecraftLauncher/0.5"); } catch { }
        return client;
    }

    public static async Task<Image> GetAsync(string url)
    {
        if (string.IsNullOrWhiteSpace(url) ||
            !Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            return null;

        var task = Cache.GetOrAdd(url, LoadAsync);
        var image = await task.ConfigureAwait(false);
        if (image == null) Cache.TryRemove(url, out _);
        return image;
    }

    static async Task<Image> LoadAsync(string url)
    {
        try
        {
            var bytes = await Http.GetByteArrayAsync(url).ConfigureAwait(false);
            // System.Drawing не умеет WebP, поэтому декодируем через SkiaSharp
            // и переводим в PNG, который понимает GDI+.
            using var decoded = SKBitmap.Decode(bytes);
            if (decoded == null) return null;
            using var skImage = SKImage.FromBitmap(decoded);
            using var png = skImage.Encode(SKEncodedImageFormat.Png, 100);
            if (png == null) return null;
            using var stream = png.AsStream();
            using var image = Image.FromStream(stream);
            return new Bitmap(image);
        }
        catch
        {
            return null;
        }
    }
}
