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
        switch (expr)
        {
            case IdentifierExpr id:
                yield return id.Name;
                break;
            case StateRefExpr st:
                yield return st.StateName;
                break;
            case ArrayExpr arr:
                foreach (var e in arr.Elements)
                    foreach (var r in CollectReferences(e)) yield return r;
                break;
            case ObjectExpr obj:
                foreach (var entry in obj.Entries)
                    foreach (var r in CollectReferences(entry.Value)) yield return r;
                break;
            case CallExpr call:
                foreach (var arg in call.Arguments)
                    foreach (var r in CollectReferences(arg)) yield return r;
                break;
            case MemberExpr mem:
                foreach (var r in CollectReferences(mem.Target)) yield return r;
                break;
            case IndexExpr idx:
                foreach (var r in CollectReferences(idx.Target)) yield return r;
                foreach (var r in CollectReferences(idx.Index)) yield return r;
                break;
            case AssignExpr assign:
                foreach (var r in CollectReferences(assign.Value)) yield return r;
                break;
            case UnaryExpr un:
                foreach (var r in CollectReferences(un.Operand)) yield return r;
                break;
            case BinaryExpr bin:
                foreach (var r in CollectReferences(bin.Left)) yield return r;
                foreach (var r in CollectReferences(bin.Right)) yield return r;
                break;
            case TernaryExpr tern:
                foreach (var r in CollectReferences(tern.Condition)) yield return r;
                foreach (var r in CollectReferences(tern.Consequent)) yield return r;
                foreach (var r in CollectReferences(tern.Alternate)) yield return r;
                break;
        }
    }
}
