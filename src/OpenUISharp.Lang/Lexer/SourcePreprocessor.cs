using System.Text;

namespace OpenUISharp.Lang.Lexer;

/// <summary>
/// Prepares raw LLM output according to OpenUI Lang spec section 1.2:
/// 1. Strips host protocol `]]&gt;openui:` marker lines.
/// 2. Extracts code from markdown fences (skipping `openui-js`).
/// 3. Strips `//` and `#` line comments outside strings.
/// 4. Trims leading/trailing whitespace.
/// </summary>
internal static class SourcePreprocessor
{
    public static string Prepare(string? rawInput)
    {
        if (string.IsNullOrEmpty(rawInput)) return string.Empty;

        var normalized = rawInput.Replace("\r\n", "\n").Replace("\r", "\n");
        var content = ExtractMessageContent(normalized);
        var extracted = ExtractFences(content);
        var stripped = StripComments(extracted);
        return stripped.Trim();
    }

    /// <summary>
    /// Extracts the active content body from a stored OpenUI message envelope per prompt.md section 7:
    /// - Last `]]&gt;openui:content` section wins.
    /// - `]]&gt;openui:context` and unknown section bodies are discarded (never rendered as content).
    /// - `]]&gt;openui:end` has no body.
    /// - A mid-line `]]&gt;openui:content` starts a new content section (regenerated response after cut-off).
    /// </summary>
    internal static string ExtractMessageContent(string text)
    {
        if (!text.Contains("]]>openui:", StringComparison.Ordinal)) return text;

        // Split mid-line `]]>openui:content` onto its own line per prompt.md §7.1
        var normalized = SplitMidLineContentMarkers(text);
        var lines = normalized.Split('\n');

        var preamble = new List<string>();
        List<string>? lastContent = null;
        string? activeKind = null;
        List<string>? activeLines = preamble;

        foreach (var line in lines)
        {
            if (TryParseMarkerLine(line, out var kind))
            {
                if (kind == "end")
                {
                    // `end` is a single marker line with no body; text after it stays in interrupted section (§7.3)
                    continue;
                }

                activeKind = kind;
                if (kind == "content")
                {
                    lastContent = [];
                    activeLines = lastContent;
                }
                else
                {
                    // `context` or unknown kind: discard body until next marker
                    activeLines = null;
                }
                continue;
            }

            activeLines?.Add(line);
        }

        if (lastContent is not null)
            return string.Join('\n', lastContent);

        return activeKind is null ? text : string.Join('\n', preamble);
    }

    private static string SplitMidLineContentMarkers(string text)
    {
        const string contentMarker = "]]>openui:content";
        var idx = text.IndexOf(contentMarker, StringComparison.Ordinal);
        if (idx <= 0) return text;

        var sb = new StringBuilder(text.Length + 8);
        var pos = 0;
        while (pos < text.Length)
        {
            var found = text.IndexOf(contentMarker, pos, StringComparison.Ordinal);
            if (found < 0)
            {
                sb.Append(text, pos, text.Length - pos);
                break;
            }

            var afterIdx = found + contentMarker.Length;
            var validEnd = afterIdx == text.Length || text[afterIdx] == '?' || text[afterIdx] == '\n';
            if (validEnd && found > 0 && text[found - 1] != '\n')
            {
                sb.Append(text, pos, found - pos);
                sb.Append('\n');
                sb.Append(contentMarker);
            }
            else
            {
                sb.Append(text, pos, afterIdx - pos);
            }
            pos = afterIdx;
        }
        return sb.ToString();
    }

    private static bool TryParseMarkerLine(string line, out string kind)
    {
        const string prefix = "]]>openui:";
        if (!line.StartsWith(prefix, StringComparison.Ordinal))
        {
            kind = string.Empty;
            return false;
        }

        var rest = line.AsSpan(prefix.Length);
        var qIdx = rest.IndexOf('?');
        var kindSpan = qIdx >= 0 ? rest[..qIdx] : rest;
        if (kindSpan.Length == 0)
        {
            kind = string.Empty;
            return false;
        }

        for (var i = 0; i < kindSpan.Length; i++)
        {
            if (kindSpan[i] is < 'a' or > 'z')
            {
                kind = string.Empty;
                return false;
            }
        }

        kind = kindSpan.ToString();
        return true;
    }

    private static string ExtractFences(string text)
    {
        if (!text.Contains("```", StringComparison.Ordinal)) return text;

        var lines = text.Split('\n');
        var blocks = new List<string>();
        var outside = new List<string>();

        var inFence = false;
        var skipCurrentFence = false;
        var currentBlock = new List<string>();
        var inDoubleQuote = false;

        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var trimmed = line.TrimStart();

            if (!inDoubleQuote && trimmed.StartsWith("```", StringComparison.Ordinal))
            {
                var afterTicks = trimmed.Substring(3);
                // Inline code on same line (` ```code``` `) is not a fence.
                if (!inFence && afterTicks.Contains("```", StringComparison.Ordinal))
                {
                    outside.Add(line);
                    continue;
                }

                if (!inFence)
                {
                    inFence = true;
                    currentBlock.Clear();
                    var firstSpace = afterTicks.IndexOfAny([' ', '\t']);
                    var tag = (firstSpace >= 0 ? afterTicks[..firstSpace] : afterTicks).Trim().ToLowerInvariant();
                    skipCurrentFence = tag == "openui-js";

                    if (!skipCurrentFence && firstSpace >= 0)
                    {
                        var inlineCode = afterTicks[(firstSpace + 1)..].TrimStart();
                        if (inlineCode.Length > 0)
                        {
                            currentBlock.Add(inlineCode);
                            inDoubleQuote = UpdateDoubleQuoteState(inlineCode, inDoubleQuote);
                        }
                    }
                }
                else
                {
                    if (!skipCurrentFence && currentBlock.Count > 0)
                    {
                        var blockText = string.Join('\n', currentBlock);
                        if (StartsWithStatement(blockText))
                            blocks.Add(blockText);
                    }
                    inFence = false;
                    skipCurrentFence = false;
                    currentBlock.Clear();
                }
                continue;
            }

            if (inFence)
            {
                if (!skipCurrentFence)
                {
                    currentBlock.Add(line);
                    inDoubleQuote = UpdateDoubleQuoteState(line, inDoubleQuote);
                }
            }
            else
            {
                outside.Add(line);
            }
        }

        // Unterminated fence runs to end of streaming buffer.
        if (inFence && !skipCurrentFence && currentBlock.Count > 0)
        {
            var blockText = string.Join('\n', currentBlock);
            if (StartsWithStatement(blockText))
                blocks.Add(blockText);
        }

        if (blocks.Count > 0)
            return string.Join('\n', blocks);

        var outsideText = string.Join('\n', outside);
        return StartsWithStatement(outsideText) ? outsideText : text;
    }

    private static bool UpdateDoubleQuoteState(string line, bool inDoubleQuote)
    {
        for (var i = 0; i < line.Length; i++)
        {
            if (inDoubleQuote && line[i] == '\\' && i + 1 < line.Length)
            {
                i++;
                continue;
            }
            if (line[i] == '"')
                inDoubleQuote = !inDoubleQuote;
        }
        return inDoubleQuote;
    }

    private static bool StartsWithStatement(string text)
    {
        var lines = text.Split('\n');
        foreach (var raw in lines)
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("//", StringComparison.Ordinal) || line.StartsWith('#'))
                continue;
            return LooksLikeStatementStart(line);
        }
        return false;
    }

    internal static bool LooksLikeStatementStart(string trimmedLine)
    {
        if (trimmedLine.Length < 3) return false;
        var i = 0;
        if (trimmedLine[0] == '$') i = 1;
        if (i >= trimmedLine.Length || !(char.IsLetter(trimmedLine[i]) || trimmedLine[i] == '_'))
            return false;
        i++;
        while (i < trimmedLine.Length && (char.IsLetterOrDigit(trimmedLine[i]) || trimmedLine[i] == '_'))
            i++;
        while (i < trimmedLine.Length && (trimmedLine[i] == ' ' || trimmedLine[i] == '\t'))
            i++;
        return i < trimmedLine.Length
            && trimmedLine[i] == '='
            && (i + 1 >= trimmedLine.Length || trimmedLine[i + 1] != '=');
    }

    public static string StripComments(string text)
    {
        var sb = new StringBuilder(text.Length);
        var inString = '\0';

        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];

            if (inString != '\0')
            {
                sb.Append(ch);
                if (ch == '\\' && i + 1 < text.Length)
                {
                    sb.Append(text[++i]);
                }
                else if (ch == inString)
                {
                    inString = '\0';
                }
                continue;
            }

            if (ch == '"' || ch == '\'')
            {
                inString = ch;
                sb.Append(ch);
                continue;
            }

            if (ch == '#' || (ch == '/' && i + 1 < text.Length && text[i + 1] == '/'))
            {
                while (i < text.Length && text[i] != '\n')
                    i++;
                if (i < text.Length && text[i] == '\n')
                    sb.Append('\n');
                continue;
            }

            sb.Append(ch);
        }

        return sb.ToString();
    }
}
