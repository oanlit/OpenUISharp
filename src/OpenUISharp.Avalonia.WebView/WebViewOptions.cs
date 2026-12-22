using System.Text;

namespace OpenUISharp.Avalonia.WebView;

/// <summary>
/// Security and sandboxing options for <c>HtmlView</c> and <c>YouTube</c> native WebView controls.
/// Defaults follow a conservative static-HTML policy: scripts, external network requests,
/// top-level navigation, and popups are disabled by default, and <c>YouTube</c> restricts playback
/// strictly to validated official YouTube video IDs and hosts.
/// </summary>
public sealed class WebViewOptions
{
    /// <summary>
    /// Default conservative sandbox: disables scripts, external network requests (via CSP),
    /// top-level navigation, and popups, and restricts YouTube embeds strictly to official YouTube domains.
    /// </summary>
    public static WebViewOptions Default { get; } = new();

    /// <summary>
    /// Strict static-HTML sandbox (equivalent to <see cref="Default"/>): disables scripts,
    /// external network access, navigation, and popups.
    /// </summary>
    public static WebViewOptions Strict { get; } = new()
    {
        AllowScripts = false,
        AllowExternalNetwork = false,
        AllowNavigation = false,
        AllowPopups = false
    };

    /// <summary>
    /// Opt-in interactive widget profile: enables inline <c>&lt;script&gt;</c> execution while still
    /// applying CSP <c>connect-src 'none'</c> and blocking navigation and popups.
    /// <para>
    /// Security note: CSP <c>connect-src 'none'</c> blocks HTTP/fetch/XHR/WebSocket, but does not prevent
    /// browser-level UDP/WebRTC/STUN probes when scripts are enabled. Only use <see cref="Interactive"/>
    /// for trusted HTML content or inside an OS/network-isolated environment.
    /// </para>
    /// </summary>
    public static WebViewOptions Interactive { get; } = new()
    {
        AllowScripts = true,
        AllowExternalNetwork = false,
        AllowNavigation = false,
        AllowPopups = false
    };

    /// <summary>
    /// Whether inline <c>&lt;script&gt;</c> execution is permitted inside <c>HtmlView</c>.
    /// Defaults to <c>false</c> for untrusted HTML safety. Use <see cref="Interactive"/> to opt in.
    /// </summary>
    public bool AllowScripts { get; init; }

    /// <summary>
    /// Whether <c>HtmlView</c> may load external HTTP(S) resources (images, scripts, styles, fetch/XHR).
    /// Defaults to <c>false</c> to prevent data exfiltration from untrusted LLM HTML.
    /// </summary>
    public bool AllowExternalNetwork { get; init; }

    /// <summary>
    /// Whether top-level navigation away from the inline HTML document or YouTube embed is permitted.
    /// Defaults to <c>false</c>.
    /// </summary>
    public bool AllowNavigation { get; init; }

    /// <summary>
    /// Whether <c>window.open</c> / target-blank popups are permitted. Defaults to <c>false</c>.
    /// </summary>
    public bool AllowPopups { get; init; }

    /// <summary>
    /// Builds the Content-Security-Policy header value injected into <c>HtmlView</c> documents.
    /// </summary>
    public string BuildHtmlContentSecurityPolicy()
    {
        var sb = new StringBuilder();
        sb.Append("default-src 'none'; ");
        sb.Append(AllowExternalNetwork
            ? "style-src 'unsafe-inline' https: http:; img-src data: blob: https: http:; font-src data: https: http:; connect-src https: http:; "
            : "style-src 'unsafe-inline'; img-src data: blob:; font-src data:; connect-src 'none'; ");
        sb.Append(AllowScripts
            ? (AllowExternalNetwork ? "script-src 'unsafe-inline' https: http:; " : "script-src 'unsafe-inline'; ")
            : "script-src 'none'; ");
        sb.Append("frame-src 'none'; object-src 'none'; base-uri 'none'; form-action 'none';");
        return sb.ToString();
    }

    internal static bool IsOfficialYouTubeHost(string host)
    {
        if (string.IsNullOrWhiteSpace(host))
            return false;

        var h = host.Trim().TrimEnd('.').ToLowerInvariant();
        return h == "youtu.be"
            || h == "youtube.com"
            || h.EndsWith(".youtube.com", StringComparison.Ordinal)
            || h == "youtube-nocookie.com"
            || h.EndsWith(".youtube-nocookie.com", StringComparison.Ordinal);
    }
}
