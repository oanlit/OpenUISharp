using Avalonia.Media.Imaging;

namespace OpenUISharp.Avalonia.Media.Controls;

/// <summary>
/// Safely loads optional poster/cover images (HTTP/HTTPS or policy-approved local files) into an Avalonia <see cref="Bitmap"/>.
/// </summary>
internal static class MediaImageLoader
{
    private static readonly HttpClient SharedHttp = new()
    {
        Timeout = TimeSpan.FromSeconds(12)
    };

    public static async Task<Bitmap?> TryLoadAsync(string? rawSource, MediaOptions options, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(rawSource))
            return null;

        var (uri, err) = options.ResolveSource(rawSource);
        if (err is not null || uri is null)
            return null;

        try
        {
            if (uri.IsFile)
            {
                await using var fs = File.OpenRead(uri.LocalPath);
                var ms = new MemoryStream();
                await fs.CopyToAsync(ms, ct).ConfigureAwait(false);
                ms.Position = 0;
                return new Bitmap(ms);
            }

            using var resp = await SharedHttp.GetAsync(uri, ct).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
                return null;

            var bytes = await resp.Content.ReadAsByteArrayAsync(ct).ConfigureAwait(false);
            if (bytes.Length == 0 || ct.IsCancellationRequested)
                return null;

            return new Bitmap(new MemoryStream(bytes));
        }
        catch
        {
            return null;
        }
    }
}
