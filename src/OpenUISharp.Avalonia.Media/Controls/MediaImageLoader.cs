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
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(12));
            var token = timeout.Token;
            if (uri.IsFile)
            {
                await using var file = File.OpenRead(uri.LocalPath);
                return file.Length > MaxBytes ? null : await DecodeAsync(file, token).ConfigureAwait(false);
            }

            using var response = await SharedHttp.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, token)
                .ConfigureAwait(false);
            if (!response.IsSuccessStatusCode || response.Content.Headers.ContentLength > MaxBytes)
                return null;

            await using var stream = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
            return await DecodeAsync(stream, token).ConfigureAwait(false);
        }
        catch
        {
            return null;
        }
    }

    internal const int MaxBytes = 4 * 1024 * 1024;

    internal static bool FitsDimensions(int width, int height) =>
        width is > 0 and <= 4096 && height is > 0 and <= 4096 && (long)width * height <= 4_194_304;

    internal static async Task<byte[]?> ReadBoundedAsync(Stream input, CancellationToken token)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[32768];
        while (true)
        {
            var remaining = MaxBytes - (int)buffer.Length;
            var count = await input.ReadAsync(chunk.AsMemory(0, Math.Min(chunk.Length, remaining + 1)), token)
                .ConfigureAwait(false);
            if (count > remaining) return null;
            if (count == 0) return buffer.Length == 0 ? null : buffer.ToArray();
            buffer.Write(chunk, 0, count);
        }
    }

    private static async Task<Bitmap?> DecodeAsync(Stream input, CancellationToken token)
    {
        var bytes = await ReadBoundedAsync(input, token).ConfigureAwait(false);
        if (bytes is null || token.IsCancellationRequested) return null;
        using var codec = SkiaSharp.SKCodec.Create(new MemoryStream(bytes, writable: false));
        if (codec is null || !FitsDimensions(codec.Info.Width, codec.Info.Height)) return null;
        using var encoded = new MemoryStream(bytes, writable: false);
        return new Bitmap(encoded);
    }
}
