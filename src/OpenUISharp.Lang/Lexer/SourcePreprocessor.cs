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
        var withoutMarkers = StripMarkerLines(normalized);
        var extracted = ExtractFences(withoutMarkers);
        var stripped = StripComments(extracted);
        return stripped.Trim();
    }

    private static string StripMarkerLines(string text)
    {
        if (!text.Contains("]]>openui:", StringComparison.Ordinal)) return text;

        var lines = text.Split('\n');
        var sb = new StringBuilder(text.Length);
        for (var i = 0; i < lines.Length; i++)
        {
            if (lines[i].TrimStart().StartsWith("]]>openui:", StringComparison.Ordinal))
                continue;
            if (sb.Length > 0) sb.Append('\n');
            sb.Append(lines[i]);
        }
        return sb.ToString();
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
        var inQuote = '\0';

        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var trimmed = line.TrimStart();

            if (inQuote == '\0' && trimmed.StartsWith("```", StringComparison.Ordinal))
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
                            inQuote = UpdateQuoteState(inlineCode, inQuote);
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
                    inQuote = UpdateQuoteState(line, inQuote);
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

    private static char UpdateQuoteState(string line, char inQuote)
    {
        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (inQuote != '\0')
            {
                if (ch == '\\' && i + 1 < line.Length)
                {
                    i++;
                    continue;
                }
                if (ch == inQuote)
                    inQuote = '\0';
            }
            else if (ch == '"' || ch == '\'')
            {
                inQuote = ch;
            }
        }
        return inQuote;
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
