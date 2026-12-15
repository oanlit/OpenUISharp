using System.Text;

namespace OpenUISharp.Lang.Parser;

internal readonly record struct AutoCloseResult(string Text, bool WasClosed);

/// <summary>
/// Closes unterminated strings and brackets at the tail of a streaming OpenUI Lang buffer
/// per spec section 4 rule 2.
/// </summary>
internal static class AutoCloser
{
    public static AutoCloseResult Close(string input)
    {
        if (string.IsNullOrEmpty(input)) return new AutoCloseResult(string.Empty, false);

        var stack = new Stack<char>();
        var inString = '\0';
        var escaped = false;

        for (var i = 0; i < input.Length; i++)
        {
            var ch = input[i];

            if (inString != '\0')
            {
                if (escaped)
                {
                    escaped = false;
                }
                else if (ch == '\\')
                {
                    escaped = true;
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
                continue;
            }

            switch (ch)
            {
                case '(': stack.Push(')'); break;
                case '[': stack.Push(']'); break;
                case '{': stack.Push('}'); break;
                case ')':
                case ']':
                case '}':
                    if (stack.Count > 0 && stack.Peek() == ch)
                        stack.Pop();
                    break;
            }
        }

        if (inString == '\0' && stack.Count == 0)
            return new AutoCloseResult(input, false);

        var sb = new StringBuilder(input.Length + stack.Count + 2);
        sb.Append(input);

        if (inString != '\0')
        {
            if (escaped) sb.Append('\\');
            sb.Append(inString);
        }

        while (stack.Count > 0)
            sb.Append(stack.Pop());

        return new AutoCloseResult(sb.ToString(), true);
    }
}
