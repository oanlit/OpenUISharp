using OpenUISharp.Lang.Ast;

namespace OpenUISharp.Lang.Parser;

/// <summary>
/// Incremental edit merger per OpenUI Lang spec section 7:
/// - Replaces existing statements by name, appends new statements
/// - `name = null` deletes the statement
/// - Removes value statements unreachable from `root` when `root` is present
/// </summary>
public static class EditMerger
{
    public static string Merge(string baseSource, string patchSource)
    {
        var baseProgram = OpenUIParser.Parse(baseSource, isStreaming: false);
        var patchProgram = OpenUIParser.Parse(patchSource, isStreaming: false);

        var order = new List<string>();
        var map = new Dictionary<string, OpenUIStatement>(StringComparer.Ordinal);

        foreach (var stmt in baseProgram.Statements)
        {
            if (!map.ContainsKey(stmt.Name)) order.Add(stmt.Name);
            map[stmt.Name] = stmt;
        }

        foreach (var stmt in patchProgram.Statements)
        {
            if (stmt.Expression is NullLiteralExpr)
            {
                map.Remove(stmt.Name);
                order.RemoveAll(n => string.Equals(n, stmt.Name, StringComparison.Ordinal));
                continue;
            }

            if (!map.ContainsKey(stmt.Name)) order.Add(stmt.Name);
            map[stmt.Name] = stmt;
        }

        // Garbage-collect unreachable value statements if `root` exists
        if (map.ContainsKey("root"))
        {
            var reachable = new HashSet<string>(StringComparer.Ordinal);
            var queue = new Queue<string>();
            queue.Enqueue("root");

            // State, Query, and Mutation statements are always roots for reachability
            foreach (var stmt in map.Values)
            {
                if (stmt.Kind is StatementKind.State or StatementKind.Query or StatementKind.Mutation)
                {
                    reachable.Add(stmt.Name);
                    queue.Enqueue(stmt.Name);
                }
            }

            while (queue.Count > 0)
            {
                var name = queue.Dequeue();
                if (!map.TryGetValue(name, out var stmt)) continue;
                reachable.Add(name);

                foreach (var refName in CollectReferences(stmt.Expression))
                {
                    if (reachable.Add(refName))
                        queue.Enqueue(refName);
                }
            }

            order.RemoveAll(n => !reachable.Contains(n));
        }

        return string.Join('\n', order.Where(map.ContainsKey).Select(n => map[n].RawText));
    }

    internal static IEnumerable<string> CollectReferences(ExprNode expr)
    {
        var stack = new Stack<ExprNode>();
        stack.Push(expr);

        while (stack.Count > 0)
        {
            switch (stack.Pop())
            {
                case IdentifierExpr id:
                    yield return id.Name;
                    break;
                case StateRefExpr st:
                    yield return st.StateName;
                    break;
                case ArrayExpr arr:
                    for (var i = arr.Elements.Count - 1; i >= 0; i--)
                        stack.Push(arr.Elements[i]);
                    break;
                case ObjectExpr obj:
                    for (var i = obj.Entries.Count - 1; i >= 0; i--)
                        stack.Push(obj.Entries[i].Value);
                    break;
                case CallExpr call:
                    for (var i = call.Arguments.Count - 1; i >= 0; i--)
                        stack.Push(call.Arguments[i]);
                    break;
                case MemberExpr mem:
                    stack.Push(mem.Target);
                    break;
                case IndexExpr idx:
                    stack.Push(idx.Index);
                    stack.Push(idx.Target);
                    break;
                case AssignExpr assign:
                    stack.Push(assign.Value);
                    break;
                case UnaryExpr un:
                    stack.Push(un.Operand);
                    break;
                case BinaryExpr bin:
                    stack.Push(bin.Right);
                    stack.Push(bin.Left);
                    break;
                case TernaryExpr tern:
                    stack.Push(tern.Alternate);
                    stack.Push(tern.Consequent);
                    stack.Push(tern.Condition);
                    break;
            }
        }
    }
}
