using System.Globalization;
using System.Text;

namespace OpenUISharp.Lang.Lexer;

public enum TokenKind
{
    Eof,
    Newline,
    Identifier,
    StateName,
    FunctionName,
    Number,
    String,
    True,
    False,
    Null,
    Assign,      // =
    Eq,          // ==
    Neq,         // !=
    Gt,          // >
    Lt,          // <
    Gte,         // >=
    Lte,         // <=
    Plus,        // +
    Minus,       // -
    Star,        // *
    Slash,       // /
    Percent,     // %
    And,         // &&
    Or,          // ||
    Not,         // !
    Question,    // ?
    Colon,       // :
    Dot,         // .
    Comma,       // ,
    LParen,      // (
    RParen,      // )
    LBracket,    // [
    RBracket,    // ]
    LBrace,      // {
    RBrace,      // }
    Invalid
}

public readonly record struct Token(TokenKind Kind, string Text, int Position, double NumericValue = 0d);

/// <summary>
/// Fault-tolerant lexer for OpenUI Lang (spec section 1.3).
/// Never throws on malformed or partial streaming input.
/// </summary>
public static class OpenUILexer
{
    public static List<Token> Tokenize(string source)
    {
        var tokens = new List<Token>();
        var i = 0;
        var len = source.Length;

        while (i < len)
        {
            var ch = source[i];

            if (ch == ' ' || ch == '\t')
            {
                i++;
                continue;
            }

            if (ch == '\r')
            {
                if (i + 1 < len && source[i + 1] == '\n') i++;
                tokens.Add(new Token(TokenKind.Newline, "\n", i));
                i++;
                continue;
            }

            if (ch == '\n')
            {
                tokens.Add(new Token(TokenKind.Newline, "\n", i));
                i++;
                continue;
            }

            // Strings (double or single quoted)
            if (ch == '"' || ch == '\'')
            {
                var start = i;
                var value = ReadString(source, ref i);
                tokens.Add(new Token(TokenKind.String, value, start));
                continue;
            }

            // State variable: $identifier
            if (ch == '$' && i + 1 < len && IsIdentStart(source[i + 1]))
            {
                var start = i++;
                while (i < len && IsIdentPart(source[i])) i++;
                tokens.Add(new Token(TokenKind.StateName, source[start..i], start));
                continue;
            }

            // Function / action: @identifier
            if (ch == '@' && i + 1 < len && IsIdentStart(source[i + 1]))
            {
                var start = i++;
                while (i < len && IsIdentPart(source[i])) i++;
                tokens.Add(new Token(TokenKind.FunctionName, source[(start + 1)..i], start));
                continue;
            }

            // Identifiers & keywords
            if (IsIdentStart(ch))
            {
                var start = i++;
                while (i < len && IsIdentPart(source[i])) i++;
                var word = source[start..i];
                var kind = word switch
                {
                    "true" => TokenKind.True,
                    "false" => TokenKind.False,
                    "null" => TokenKind.Null,
                    _ => TokenKind.Identifier
                };
                tokens.Add(new Token(kind, word, start));
                continue;
            }

            // Numbers (with spec 1.3 unary-minus rule)
            if (char.IsAsciiDigit(ch) || (ch == '-' && i + 1 < len && char.IsAsciiDigit(source[i + 1]) && !PreviousIsValue(tokens)))
            {
                var start = i;
                if (ch == '-') i++;
                while (i < len && char.IsAsciiDigit(source[i])) i++;
                if (i + 1 < len && source[i] == '.' && char.IsAsciiDigit(source[i + 1]))
                {
                    i++;
                    while (i < len && char.IsAsciiDigit(source[i])) i++;
                }
                if (i < len && (source[i] == 'e' || source[i] == 'E'))
                {
                    var expPos = i + 1;
                    if (expPos < len && (source[expPos] == '+' || source[expPos] == '-'))
                        expPos++;
                    if (expPos < len && char.IsAsciiDigit(source[expPos]))
                    {
                        i = expPos;
                        while (i < len && char.IsAsciiDigit(source[i])) i++;
                    }
                }
                var rawNum = source[start..i];
                double.TryParse(rawNum, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed);
                tokens.Add(new Token(TokenKind.Number, rawNum, start, parsed));
                continue;
            }

            // Two-char & one-char operators
            var pos = i;
            switch (ch)
            {
                case '=':
                    if (i + 1 < len && source[i + 1] == '=') { tokens.Add(new Token(TokenKind.Eq, "==", pos)); i += 2; }
                    else { tokens.Add(new Token(TokenKind.Assign, "=", pos)); i++; }
                    continue;
                case '!':
                    if (i + 1 < len && source[i + 1] == '=') { tokens.Add(new Token(TokenKind.Neq, "!=", pos)); i += 2; }
                    else { tokens.Add(new Token(TokenKind.Not, "!", pos)); i++; }
                    continue;
                case '>':
                    if (i + 1 < len && source[i + 1] == '=') { tokens.Add(new Token(TokenKind.Gte, ">=", pos)); i += 2; }
                    else { tokens.Add(new Token(TokenKind.Gt, ">", pos)); i++; }
                    continue;
                case '<':
                    if (i + 1 < len && source[i + 1] == '=') { tokens.Add(new Token(TokenKind.Lte, "<=", pos)); i += 2; }
                    else { tokens.Add(new Token(TokenKind.Lt, "<", pos)); i++; }
                    continue;
                case '&':
                    if (i + 1 < len && source[i + 1] == '&') { tokens.Add(new Token(TokenKind.And, "&&", pos)); i += 2; }
                    else { tokens.Add(new Token(TokenKind.Invalid, "&", pos)); i++; }
                    continue;
                case '|':
                    if (i + 1 < len && source[i + 1] == '|') { tokens.Add(new Token(TokenKind.Or, "||", pos)); i += 2; }
                    else { tokens.Add(new Token(TokenKind.Invalid, "|", pos)); i++; }
                    continue;
                case '+': tokens.Add(new Token(TokenKind.Plus, "+", pos)); i++; continue;
                case '-': tokens.Add(new Token(TokenKind.Minus, "-", pos)); i++; continue;
                case '*': tokens.Add(new Token(TokenKind.Star, "*", pos)); i++; continue;
                case '/': tokens.Add(new Token(TokenKind.Slash, "/", pos)); i++; continue;
                case '%': tokens.Add(new Token(TokenKind.Percent, "%", pos)); i++; continue;
                case '?': tokens.Add(new Token(TokenKind.Question, "?", pos)); i++; continue;
                case ':': tokens.Add(new Token(TokenKind.Colon, ":", pos)); i++; continue;
                case '.': tokens.Add(new Token(TokenKind.Dot, ".", pos)); i++; continue;
                case ',': tokens.Add(new Token(TokenKind.Comma, ",", pos)); i++; continue;
                case '(': tokens.Add(new Token(TokenKind.LParen, "(", pos)); i++; continue;
                case ')': tokens.Add(new Token(TokenKind.RParen, ")", pos)); i++; continue;
                case '[': tokens.Add(new Token(TokenKind.LBracket, "[", pos)); i++; continue;
                case ']': tokens.Add(new Token(TokenKind.RBracket, "]", pos)); i++; continue;
                case '{': tokens.Add(new Token(TokenKind.LBrace, "{", pos)); i++; continue;
                case '}': tokens.Add(new Token(TokenKind.RBrace, "}", pos)); i++; continue;
                default:
                    // Unrecognized characters are skipped (spec 1.3: lexing never fails)
                    i++;
                    continue;
            }
        }

        tokens.Add(new Token(TokenKind.Eof, string.Empty, len));
        return tokens;
    }

    private static bool PreviousIsValue(List<Token> tokens)
    {
        for (var idx = tokens.Count - 1; idx >= 0; idx--)
        {
            var kind = tokens[idx].Kind;
            if (kind == TokenKind.Newline) continue;
            return kind is TokenKind.Number
                or TokenKind.String
                or TokenKind.True
                or TokenKind.False
                or TokenKind.Null
                or TokenKind.Identifier
                or TokenKind.StateName
                or TokenKind.RParen
                or TokenKind.RBracket
                or TokenKind.RBrace;
        }
        return false;
    }

    private static string ReadString(string source, ref int i)
    {
        var quote = source[i++];
        var sb = new StringBuilder();
        var len = source.Length;

        while (i < len)
        {
            var ch = source[i++];
            if (ch == quote) return sb.ToString();

            if (ch == '\\' && i < len)
            {
                var esc = source[i++];
                if (quote == '"')
                {
                    switch (esc)
                    {
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'u' when i + 4 <= len:
                            var hex = source.Substring(i, 4);
                            if (int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var code))
                            {
                                sb.Append((char)code);
                                i += 4;
                            }
                            else
                            {
                                sb.Append("\\u");
                            }
                            break;
                        default:
                            sb.Append(esc);
                            break;
                    }
                }
                else
                {
                    switch (esc)
                    {
                        case '\'': sb.Append('\''); break;
                        case '\\': sb.Append('\\'); break;
                        case 'n': sb.Append('\n'); break;
                        case 't': sb.Append('\t'); break;
                        default:
                            sb.Append('\\');
                            sb.Append(esc);
                            break;
                    }
                }
                continue;
            }

            sb.Append(ch);
        }

        // Unterminated string at end of streaming buffer closes implicitly
        return sb.ToString();
    }

    internal static bool IsIdentStart(char c) =>
        (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c == '_';

    internal static bool IsIdentPart(char c) =>
        IsIdentStart(c) || (c >= '0' && c <= '9');
}
