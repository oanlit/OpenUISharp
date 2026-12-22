using OpenUISharp.Lang.Ast;
using OpenUISharp.Lang.Lexer;

namespace OpenUISharp.Lang.Parser;

/// <summary>
/// Complete recursive-descent parser for OpenUI Lang 1.1 (spec sections 1.4 - 1.6 &amp; 4).
/// Splits prepared source into statement chunks respecting brackets, strings, and multiline
/// ternaries, then parses each statement cleanly with streaming auto-close support.
/// </summary>
public static class OpenUIParser
{
    public static OpenUIProgram Parse(string? rawSource, bool isStreaming = false)
    {
        var prepared = SourcePreprocessor.Prepare(rawSource);
        if (prepared.Length == 0)
            return new OpenUIProgram([], false);

        var chunks = SplitStatementsWithLines(prepared);
        var statements = new List<OpenUIStatement>(chunks.Count);
        var diagnostics = new List<OpenUIParseDiagnostic>();
        var anyClosed = false;

        for (var i = 0; i < chunks.Count; i++)
        {
            var rawChunk = chunks[i].Text.Trim();
            if (rawChunk.Length == 0) continue;

            var startLine = chunks[i].Line;
            var isLast = i == chunks.Count - 1;
            var closed = AutoCloser.Close(rawChunk);
            if (closed.WasClosed) anyClosed = true;

            var isPending = isStreaming && isLast;
            var (parsed, stmtDiagnostics) = TryParseStatement(closed.Text, rawChunk, closed.WasClosed, startLine);
            if (stmtDiagnostics.Count > 0 && (!isPending || stmtDiagnostics.Any(d => d.Code == "max-depth")))
                diagnostics.AddRange(stmtDiagnostics);

            if (parsed is null) continue;
            if (isPending)
                parsed = parsed with { IsPending = true };

            // Spec section 4 rule 3: while streaming, a pending statement that needed implicit
            // closing must not overwrite an already completed statement with the same name.
            if (isStreaming && isLast && closed.WasClosed)
            {
                if (statements.Any(s => !s.WasImplicitlyClosed && string.Equals(s.Name, parsed.Name, StringComparison.Ordinal)))
                    continue;
            }

            statements.Add(parsed);
        }

        return new OpenUIProgram(statements, anyClosed, diagnostics, HasNonEmptyInput: prepared.Length > 0);
    }

    /// <summary>
    /// Splits preprocessed source text into logical statement blocks, keeping lines together
    /// inside unclosed brackets/strings and across multiline ternaries (`?` / `:`).
    /// </summary>
    public static List<string> SplitStatements(string prepared) =>
        SplitStatementsWithLines(prepared).Select(c => c.Text).ToList();

    private static List<(string Text, int Line)> SplitStatementsWithLines(string prepared)
    {
        var result = new List<(string Text, int Line)>();
        var lines = prepared.Split('\n');
        var current = new List<string>();
        var currentStartLine = 1;
        var bracketDepth = 0;
        var inString = '\0';
        var openTernaryDepth = 0;

        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var trimmed = line.Trim();

            if (current.Count == 0 && trimmed.Length == 0)
                continue;

            if (current.Count == 0)
                currentStartLine = i + 1;

            current.Add(line);
            ScanLineBalance(line, ref bracketDepth, ref inString, ref openTernaryDepth);

            if (bracketDepth > 0 || inString != '\0' || openTernaryDepth > 0)
                continue;

            // Peek ahead for a leading `?` on the next non-empty line (multiline ternary rule 3)
            var nextNonEmpty = FindNextNonEmptyLine(lines, i + 1);
            if (nextNonEmpty is not null && nextNonEmpty.StartsWith('?'))
                continue;

            result.Add((string.Join('\n', current), currentStartLine));
            current.Clear();
        }

        if (current.Count > 0)
            result.Add((string.Join('\n', current), currentStartLine));

        return result;
    }

    private static string? FindNextNonEmptyLine(string[] lines, int start)
    {
        for (var i = start; i < lines.Length; i++)
        {
            var t = lines[i].Trim();
            if (t.Length > 0) return t;
        }
        return null;
    }

    private static void ScanLineBalance(string line, ref int bracketDepth, ref char inString, ref int openTernaryDepth)
    {
        var escaped = false;
        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (inString != '\0')
            {
                if (escaped) escaped = false;
                else if (ch == '\\') escaped = true;
                else if (ch == inString) inString = '\0';
                continue;
            }

            if (ch == '"' || ch == '\'')
            {
                inString = ch;
                continue;
            }

            switch (ch)
            {
                case '(':
                case '[':
                case '{':
                    bracketDepth++;
                    break;
                case ')':
                case ']':
                case '}':
                    if (bracketDepth > 0) bracketDepth--;
                    break;
                case '?' when bracketDepth == 0:
                    openTernaryDepth++;
                    break;
                case ':' when bracketDepth == 0 && openTernaryDepth > 0:
                    // Check if something follows `:` on this line; if nothing does, ternary stays open.
                    var rest = line[(i + 1)..].Trim();
                    if (rest.Length > 0)
                        openTernaryDepth--;
                    break;
            }
        }
    }

    private static (OpenUIStatement? Statement, List<OpenUIParseDiagnostic> Diagnostics) TryParseStatement(
        string source,
        string rawText,
        bool wasClosed,
        int startLine)
    {
        var diagnostics = new List<OpenUIParseDiagnostic>();
        var tokens = OpenUILexer.Tokenize(source);
        var p = new ParserCursor(tokens, diagnostics, startLine, rawText);
        p.SkipNewlines();

        if (p.Current.Kind is not (TokenKind.Identifier or TokenKind.StateName))
        {
            diagnostics.Add(new OpenUIParseDiagnostic(
                "invalid-statement-start",
                $"Expected identifier or `$state` name at start of statement, found `{p.Current.Text}`.",
                startLine,
                rawText));
            return (null, diagnostics);
        }

        var nameToken = p.Advance();
        p.SkipNewlines();

        if (p.Current.Kind != TokenKind.Assign)
        {
            diagnostics.Add(new OpenUIParseDiagnostic(
                "expected-assign",
                $"Expected `=` after `{nameToken.Text}`, found `{p.Current.Text}`.",
                startLine,
                rawText));
            return (null, diagnostics);
        }
        p.Advance(); // '='
        p.SkipNewlines();

        if (p.Current.Kind == TokenKind.Eof)
        {
            diagnostics.Add(new OpenUIParseDiagnostic(
                "empty-expression",
                $"Missing expression after `{nameToken.Text} =`.",
                startLine,
                rawText));
            return (null, diagnostics);
        }

        var expr = p.ParseExpression();
        if (p.DepthOrBudgetExceeded)
            return (null, diagnostics);

        if (expr is null)
        {
            diagnostics.Add(new OpenUIParseDiagnostic(
                "invalid-expression",
                $"Could not parse expression for statement `{nameToken.Text}`.",
                startLine,
                rawText));
            return (null, diagnostics);
        }

        p.SkipNewlines();
        if (p.Current.Kind != TokenKind.Eof)
        {
            diagnostics.Add(new OpenUIParseDiagnostic(
                "unexpected-tokens",
                $"Unexpected trailing token `{p.Current.Text}` after statement `{nameToken.Text}`.",
                startLine,
                rawText));
        }

        var kind = ClassifyStatement(nameToken, expr);
        return (new OpenUIStatement(nameToken.Text, kind, expr, rawText, wasClosed), diagnostics);
    }

    private static StatementKind ClassifyStatement(Token nameToken, ExprNode expr)
    {
        if (expr is CallExpr { IsFunction: false, Callee: "Query" })
            return StatementKind.Query;
        if (expr is CallExpr { IsFunction: false, Callee: "Mutation" })
            return StatementKind.Mutation;
        if (nameToken.Kind == TokenKind.StateName)
            return StatementKind.State;
        return StatementKind.Value;
    }

    private sealed class ParserCursor(
        List<Token> tokens,
        List<OpenUIParseDiagnostic> diagnostics,
        int startLine,
        string rawText)
    {
        private int _pos;

        public Token Current => _pos < tokens.Count ? tokens[_pos] : tokens[^1];
        public Token Peek(int offset = 1) => _pos + offset < tokens.Count ? tokens[_pos + offset] : tokens[^1];

        public Token Advance()
        {
            var t = Current;
            if (_pos < tokens.Count - 1) _pos++;
            return t;
        }

        private const int MaxExpressionDepth = 192;
        private const int MaxAstNodes = 32_768;
        private int _depth;
        private int _astNodes;
        private bool _depthExceededReported;

        public bool DepthOrBudgetExceeded => _depthExceededReported;

        private bool TryEnterAstDepth()
        {
            if (_depth >= MaxExpressionDepth || _astNodes >= MaxAstNodes)
            {
                if (!_depthExceededReported)
                {
                    _depthExceededReported = true;
                    diagnostics.Add(new OpenUIParseDiagnostic(
                        "max-depth",
                        $"Expression exceeded maximum AST nesting depth ({MaxExpressionDepth}) or node budget ({MaxAstNodes}).",
                        startLine,
                        rawText));
                }
                return false;
            }

            _depth++;
            _astNodes++;
            return true;
        }

        public void SkipNewlines()
        {
            while (Current.Kind == TokenKind.Newline) Advance();
        }

        public ExprNode? ParseExpression() => ParseTernary();

        private ExprNode? ParseTernary()
        {
            if (!TryEnterAstDepth())
                return NullLiteralExpr.Instance;

            try
            {
                var cond = ParseOr();
                if (cond is null) return null;

                SkipNewlines();
                if (Current.Kind != TokenKind.Question) return cond;

                Advance(); // '?'
                SkipNewlines();
                var consequent = ParseTernary() ?? NullLiteralExpr.Instance;

                SkipNewlines();
                ExprNode alternate = NullLiteralExpr.Instance;
                if (Current.Kind == TokenKind.Colon)
                {
                    Advance(); // ':'
                    SkipNewlines();
                    alternate = ParseTernary() ?? NullLiteralExpr.Instance;
                }

                return new TernaryExpr(cond, consequent, alternate);
            }
            finally
            {
                _depth--;
            }
        }

        private ExprNode? ParseOr()
        {
            var left = ParseAnd();
            if (left is null) return null;

            var addedDepth = 0;
            try
            {
                while (Current.Kind == TokenKind.Or)
                {
                    Advance();
                    SkipNewlines();
                    if (!TryEnterAstDepth())
                    {
                        _ = ParseAnd();
                        continue;
                    }
                    addedDepth++;
                    var right = ParseAnd() ?? NullLiteralExpr.Instance;
                    left = new BinaryExpr("||", left, right);
                }
                return left;
            }
            finally
            {
                _depth -= addedDepth;
            }
        }

        private ExprNode? ParseAnd()
        {
            var left = ParseEquality();
            if (left is null) return null;

            var addedDepth = 0;
            try
            {
                while (Current.Kind == TokenKind.And)
                {
                    Advance();
                    SkipNewlines();
                    if (!TryEnterAstDepth())
                    {
                        _ = ParseEquality();
                        continue;
                    }
                    addedDepth++;
                    var right = ParseEquality() ?? NullLiteralExpr.Instance;
                    left = new BinaryExpr("&&", left, right);
                }
                return left;
            }
            finally
            {
                _depth -= addedDepth;
            }
        }

        private ExprNode? ParseEquality()
        {
            var left = ParseComparison();
            if (left is null) return null;

            var addedDepth = 0;
            try
            {
                while (Current.Kind is TokenKind.Eq or TokenKind.Neq)
                {
                    var op = Advance().Text;
                    SkipNewlines();
                    if (!TryEnterAstDepth())
                    {
                        _ = ParseComparison();
                        continue;
                    }
                    addedDepth++;
                    var right = ParseComparison() ?? NullLiteralExpr.Instance;
                    left = new BinaryExpr(op, left, right);
                }
                return left;
            }
            finally
            {
                _depth -= addedDepth;
            }
        }

        private ExprNode? ParseComparison()
        {
            var left = ParseAdditive();
            if (left is null) return null;

            var addedDepth = 0;
            try
            {
                while (Current.Kind is TokenKind.Gt or TokenKind.Lt or TokenKind.Gte or TokenKind.Lte)
                {
                    var op = Advance().Text;
                    SkipNewlines();
                    if (!TryEnterAstDepth())
                    {
                        _ = ParseAdditive();
                        continue;
                    }
                    addedDepth++;
                    var right = ParseAdditive() ?? NullLiteralExpr.Instance;
                    left = new BinaryExpr(op, left, right);
                }
                return left;
            }
            finally
            {
                _depth -= addedDepth;
            }
        }

        private ExprNode? ParseAdditive()
        {
            var left = ParseMultiplicative();
            if (left is null) return null;

            var addedDepth = 0;
            try
            {
                while (Current.Kind is TokenKind.Plus or TokenKind.Minus)
                {
                    var op = Advance().Text;
                    SkipNewlines();
                    if (!TryEnterAstDepth())
                    {
                        _ = ParseMultiplicative();
                        continue;
                    }
                    addedDepth++;
                    var right = ParseMultiplicative() ?? NullLiteralExpr.Instance;
                    left = new BinaryExpr(op, left, right);
                }
                return left;
            }
            finally
            {
                _depth -= addedDepth;
            }
        }

        private ExprNode? ParseMultiplicative()
        {
            var left = ParseUnary();
            if (left is null) return null;

            var addedDepth = 0;
            try
            {
                while (Current.Kind is TokenKind.Star or TokenKind.Slash or TokenKind.Percent)
                {
                    var op = Advance().Text;
                    SkipNewlines();
                    if (!TryEnterAstDepth())
                    {
                        _ = ParseUnary();
                        continue;
                    }
                    addedDepth++;
                    var right = ParseUnary() ?? NullLiteralExpr.Instance;
                    left = new BinaryExpr(op, left, right);
                }
                return left;
            }
            finally
            {
                _depth -= addedDepth;
            }
        }

        private ExprNode? ParseUnary()
        {
            if (Current.Kind is TokenKind.Not or TokenKind.Minus)
            {
                if (!TryEnterAstDepth())
                {
                    while (Current.Kind is TokenKind.Not or TokenKind.Minus)
                        Advance();
                    return NullLiteralExpr.Instance;
                }

                try
                {
                    var op = Advance().Text;
                    SkipNewlines();
                    var operand = ParseUnary() ?? NullLiteralExpr.Instance;
                    return new UnaryExpr(op, operand);
                }
                finally
                {
                    _depth--;
                }
            }
            return ParsePostfix();
        }

        private ExprNode? ParsePostfix()
        {
            var expr = ParsePrimary();
            if (expr is null) return null;

            var addedDepth = 0;
            try
            {
                while (true)
                {
                    if (Current.Kind == TokenKind.Dot)
                    {
                        Advance();
                        var field = ReadKeyToken();
                        if (!TryEnterAstDepth())
                            continue;
                        addedDepth++;
                        expr = new MemberExpr(expr, field);
                        continue;
                    }

                    if (Current.Kind == TokenKind.LBracket)
                    {
                        Advance();
                        SkipNewlines();
                        if (!TryEnterAstDepth())
                        {
                            _ = ParseExpression();
                            SkipNewlines();
                            if (Current.Kind == TokenKind.RBracket) Advance();
                            continue;
                        }
                        addedDepth++;
                        var idx = ParseExpression() ?? NullLiteralExpr.Instance;
                        SkipNewlines();
                        if (Current.Kind == TokenKind.RBracket) Advance();
                        expr = new IndexExpr(expr, idx);
                        continue;
                    }

                    break;
                }

                return expr;
            }
            finally
            {
                _depth -= addedDepth;
            }
        }

        private ExprNode? ParsePrimary()
        {
            SkipNewlines();
            var t = Current;

            switch (t.Kind)
            {
                case TokenKind.Null:
                    Advance();
                    return NullLiteralExpr.Instance;
                case TokenKind.True:
                    Advance();
                    return new BoolLiteralExpr(true);
                case TokenKind.False:
                    Advance();
                    return new BoolLiteralExpr(false);
                case TokenKind.Number:
                    Advance();
                    return new NumberLiteralExpr(t.NumericValue);
                case TokenKind.String:
                    Advance();
                    return new StringLiteralExpr(t.Text);
                case TokenKind.StateName:
                    Advance();
                    if (Current.Kind == TokenKind.Assign)
                    {
                        Advance(); // '='
                        SkipNewlines();
                        var rhs = ParseExpression() ?? NullLiteralExpr.Instance;
                        return new AssignExpr(t.Text, rhs);
                    }
                    return new StateRefExpr(t.Text);
                case TokenKind.FunctionName:
                    Advance();
                    if (Current.Kind == TokenKind.LParen)
                    {
                        var args = ParseArgumentList(TokenKind.RParen);
                        return new CallExpr(t.Text, true, args);
                    }
                    return new CallExpr(t.Text, true, []);
                case TokenKind.Identifier:
                    Advance();
                    if (Current.Kind == TokenKind.LParen && t.Text.Length > 0 && char.IsUpper(t.Text[0]))
                    {
                        var args = ParseArgumentList(TokenKind.RParen);
                        return new CallExpr(t.Text, false, args);
                    }
                    return new IdentifierExpr(t.Text);
                case TokenKind.LBracket:
                    return new ArrayExpr(ParseArgumentList(TokenKind.RBracket));
                case TokenKind.LBrace:
                    return ParseObject();
                case TokenKind.LParen:
                    Advance();
                    SkipNewlines();
                    var inner = ParseExpression() ?? NullLiteralExpr.Instance;
                    SkipNewlines();
                    if (Current.Kind == TokenKind.RParen) Advance();
                    return inner;
                default:
                    return null;
            }
        }

        private List<ExprNode> ParseArgumentList(TokenKind closeKind)
        {
            Advance(); // '(' or '['
            var items = new List<ExprNode>();

            while (Current.Kind != TokenKind.Eof && Current.Kind != closeKind)
            {
                SkipNewlines();
                if (Current.Kind == closeKind || Current.Kind == TokenKind.Eof) break;

                if (Current.Kind == TokenKind.Comma)
                {
                    Advance();
                    continue;
                }

                if (closeKind == TokenKind.RParen &&
                    Current.Kind == TokenKind.Identifier &&
                    Peek().Kind == TokenKind.Colon)
                {
                    var argName = Current.Text;
                    diagnostics.Add(new OpenUIParseDiagnostic(
                        "named-args-unsupported",
                        $"Named argument `{argName}:` is not supported in OpenUI Lang; use positional arguments.",
                        startLine,
                        rawText));
                    Advance(); // identifier
                    Advance(); // ':'
                    SkipNewlines();
                }

                var before = _pos;
                var item = ParseExpression();
                if (item is not null)
                    items.Add(item);

                SkipNewlines();
                if (Current.Kind == TokenKind.Comma)
                    Advance();
                else if (_pos == before)
                    Advance(); // prevent infinite loop on unexpected token
            }

            if (Current.Kind == closeKind) Advance();
            return items;
        }

        private ObjectExpr ParseObject()
        {
            Advance(); // '{'
            var entries = new List<ObjectEntry>();

            while (Current.Kind != TokenKind.Eof && Current.Kind != TokenKind.RBrace)
            {
                SkipNewlines();
                if (Current.Kind == TokenKind.RBrace || Current.Kind == TokenKind.Eof) break;

                if (Current.Kind == TokenKind.Comma)
                {
                    Advance();
                    continue;
                }

                var before = _pos;
                var key = ReadKeyToken();
                SkipNewlines();

                ExprNode value = NullLiteralExpr.Instance;
                if (Current.Kind == TokenKind.Colon)
                {
                    Advance();
                    SkipNewlines();
                    value = ParseExpression() ?? NullLiteralExpr.Instance;
                }

                entries.Add(new ObjectEntry(key, value));

                SkipNewlines();
                if (Current.Kind == TokenKind.Comma)
                    Advance();
                else if (_pos == before)
                    Advance();
            }

            if (Current.Kind == TokenKind.RBrace) Advance();
            return new ObjectExpr(entries);
        }

        private string ReadKeyToken()
        {
            var t = Current;
            if (t.Kind == TokenKind.Eof) return "?";
            Advance();
            return t.Kind switch
            {
                TokenKind.Identifier or TokenKind.String or TokenKind.Number or TokenKind.True or TokenKind.False or TokenKind.Null => t.Text,
                TokenKind.StateName => t.Text.StartsWith('$') ? t.Text[1..] : t.Text,
                _ => "?"
            };
        }
    }
}
