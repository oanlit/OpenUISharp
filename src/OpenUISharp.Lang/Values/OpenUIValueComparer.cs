using OpenUISharp.Lang.Ast;

namespace OpenUISharp.Lang.Values;

/// <summary>
/// Structural deep equality comparer for evaluated <see cref="OpenUIValue"/> trees and AST expressions.
/// Uses explicit iterative stacks so deeply nested values or expressions never cause a stack overflow.
/// </summary>
public static class OpenUIValueComparer
{
    public static bool DeepEquals(OpenUIValue? a, OpenUIValue? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null) return false;
        if (a.Kind != b.Kind) return false;

        var valueStack = new Stack<(OpenUIValue? A, OpenUIValue? B)>();
        valueStack.Push((a, b));

        while (valueStack.Count > 0)
        {
            var (curA, curB) = valueStack.Pop();
            if (ReferenceEquals(curA, curB)) continue;
            if (curA is null || curB is null || curA.Kind != curB.Kind) return false;

            switch (curA)
            {
                case OpenUINull:
                    break;

                case OpenUIBool ab when curB is OpenUIBool bb:
                    if (ab.Value != bb.Value) return false;
                    break;

                case OpenUINumber an when curB is OpenUINumber bn:
                    if (!an.Value.Equals(bn.Value)) return false;
                    break;

                case OpenUIString asv when curB is OpenUIString bsv:
                    if (!string.Equals(asv.Value, bsv.Value, StringComparison.Ordinal)) return false;
                    break;

                case OpenUIBinding ab when curB is OpenUIBinding bb:
                    if (!string.Equals(ab.StateName, bb.StateName, StringComparison.Ordinal)) return false;
                    valueStack.Push((ab.CurrentValue, bb.CurrentValue));
                    break;

                case OpenUIArray aa when curB is OpenUIArray ba:
                    if (aa.Items.Count != ba.Items.Count) return false;
                    for (var i = aa.Items.Count - 1; i >= 0; i--)
                        valueStack.Push((aa.Items[i], ba.Items[i]));
                    break;

                case OpenUIObject ao when curB is OpenUIObject bo:
                    if (ao.Properties.Count != bo.Properties.Count) return false;
                    foreach (var (k, v) in ao.Properties)
                    {
                        if (!bo.Properties.TryGetValue(k, out var bv))
                            return false;
                        valueStack.Push((v, bv));
                    }
                    break;

                case OpenUINode ae when curB is OpenUINode be:
                    if (!string.Equals(ae.TypeName, be.TypeName, StringComparison.Ordinal))
                        return false;
                    if (ae.Props.Count != be.Props.Count || ae.PositionalArgs.Count != be.PositionalArgs.Count)
                        return false;
                    foreach (var (k, v) in ae.Props)
                    {
                        if (!be.Props.TryGetValue(k, out var bv))
                            return false;
                        valueStack.Push((v, bv));
                    }
                    for (var i = ae.PositionalArgs.Count - 1; i >= 0; i--)
                        valueStack.Push((ae.PositionalArgs[i], be.PositionalArgs[i]));
                    break;

                case OpenUIActionPlan ap when curB is OpenUIActionPlan bp:
                    if (ap.Steps.Count != bp.Steps.Count) return false;
                    for (var i = 0; i < ap.Steps.Count; i++)
                    {
                        var sa = ap.Steps[i];
                        var sb = bp.Steps[i];
                        if (!string.Equals(sa.ActionName, sb.ActionName, StringComparison.Ordinal))
                            return false;
                        if (sa.RawArgs.Count != sb.RawArgs.Count)
                            return false;
                        for (var j = 0; j < sa.RawArgs.Count; j++)
                        {
                            if (!ExprEquals(sa.RawArgs[j], sb.RawArgs[j]))
                                return false;
                        }

                        var ca = sa.CapturedLocals?.Count ?? 0;
                        var cb = sb.CapturedLocals?.Count ?? 0;
                        if (ca != cb) return false;
                        if (sa.CapturedLocals is not null && sb.CapturedLocals is not null)
                        {
                            foreach (var (k, v) in sa.CapturedLocals)
                            {
                                if (!sb.CapturedLocals.TryGetValue(k, out var bv))
                                    return false;
                                valueStack.Push((v, bv));
                            }
                        }
                    }
                    break;

                case OpenUIReactiveAssign ra when curB is OpenUIReactiveAssign rb:
                    if (!string.Equals(ra.Target, rb.Target, StringComparison.Ordinal) ||
                        !ExprEquals(ra.Expression, rb.Expression))
                    {
                        return false;
                    }
                    break;

                default:
                    return false;
            }
        }

        return true;
    }

    private static bool ExprEquals(ExprNode rootA, ExprNode rootB)
    {
        if (ReferenceEquals(rootA, rootB)) return true;

        var stack = new Stack<(ExprNode A, ExprNode B)>();
        stack.Push((rootA, rootB));

        while (stack.Count > 0)
        {
            var (a, b) = stack.Pop();
            if (ReferenceEquals(a, b)) continue;
            if (a.GetType() != b.GetType()) return false;

            switch (a)
            {
                case NullLiteralExpr:
                    break;

                case BoolLiteralExpr ab when b is BoolLiteralExpr bb:
                    if (ab.Value != bb.Value) return false;
                    break;

                case NumberLiteralExpr an when b is NumberLiteralExpr bn:
                    if (!an.Value.Equals(bn.Value)) return false;
                    break;

                case StringLiteralExpr asv when b is StringLiteralExpr bsv:
                    if (!string.Equals(asv.Value, bsv.Value, StringComparison.Ordinal)) return false;
                    break;

                case IdentifierExpr ai when b is IdentifierExpr bi:
                    if (!string.Equals(ai.Name, bi.Name, StringComparison.Ordinal)) return false;
                    break;

                case StateRefExpr ar when b is StateRefExpr br:
                    if (!string.Equals(ar.StateName, br.StateName, StringComparison.Ordinal)) return false;
                    break;

                case ArrayExpr aa when b is ArrayExpr ba:
                    if (aa.Elements.Count != ba.Elements.Count) return false;
                    for (var i = aa.Elements.Count - 1; i >= 0; i--)
                        stack.Push((aa.Elements[i], ba.Elements[i]));
                    break;

                case ObjectExpr ao when b is ObjectExpr bo:
                    if (ao.Entries.Count != bo.Entries.Count) return false;
                    for (var i = ao.Entries.Count - 1; i >= 0; i--)
                    {
                        if (!string.Equals(ao.Entries[i].Key, bo.Entries[i].Key, StringComparison.Ordinal))
                            return false;
                        stack.Push((ao.Entries[i].Value, bo.Entries[i].Value));
                    }
                    break;

                case CallExpr ac when b is CallExpr bc:
                    if (ac.IsFunction != bc.IsFunction ||
                        !string.Equals(ac.Callee, bc.Callee, StringComparison.Ordinal) ||
                        ac.Arguments.Count != bc.Arguments.Count)
                    {
                        return false;
                    }
                    for (var i = ac.Arguments.Count - 1; i >= 0; i--)
                        stack.Push((ac.Arguments[i], bc.Arguments[i]));
                    break;

                case MemberExpr am when b is MemberExpr bm:
                    if (!string.Equals(am.Field, bm.Field, StringComparison.Ordinal)) return false;
                    stack.Push((am.Target, bm.Target));
                    break;

                case IndexExpr ai when b is IndexExpr bi:
                    stack.Push((ai.Index, bi.Index));
                    stack.Push((ai.Target, bi.Target));
                    break;

                case UnaryExpr au when b is UnaryExpr bu:
                    if (!string.Equals(au.Operator, bu.Operator, StringComparison.Ordinal)) return false;
                    stack.Push((au.Operand, bu.Operand));
                    break;

                case BinaryExpr ab when b is BinaryExpr bb:
                    if (!string.Equals(ab.Operator, bb.Operator, StringComparison.Ordinal)) return false;
                    stack.Push((ab.Right, bb.Right));
                    stack.Push((ab.Left, bb.Left));
                    break;

                case TernaryExpr at when b is TernaryExpr bt:
                    stack.Push((at.Alternate, bt.Alternate));
                    stack.Push((at.Consequent, bt.Consequent));
                    stack.Push((at.Condition, bt.Condition));
                    break;

                case AssignExpr aa when b is AssignExpr ba:
                    if (!string.Equals(aa.Target, ba.Target, StringComparison.Ordinal)) return false;
                    stack.Push((aa.Value, ba.Value));
                    break;

                default:
                    return false;
            }
        }

        return true;
    }
}
