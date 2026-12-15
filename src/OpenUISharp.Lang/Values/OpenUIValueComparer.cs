using OpenUISharp.Lang.Ast;

namespace OpenUISharp.Lang.Values;

/// <summary>
/// Structural deep equality comparer for evaluated <see cref="OpenUIValue"/> trees.
/// Used by UI renderers to skip unchanged subtrees and perform fine-grained partial updates.
/// </summary>
public static class OpenUIValueComparer
{
    public static bool DeepEquals(OpenUIValue? a, OpenUIValue? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null) return false;
        if (a.Kind != b.Kind) return false;

        switch (a)
        {
            case OpenUINull:
                return true;

            case OpenUIBool ab when b is OpenUIBool bb:
                return ab.Value == bb.Value;

            case OpenUINumber an when b is OpenUINumber bn:
                return an.Value.Equals(bn.Value);

            case OpenUIString asv when b is OpenUIString bsv:
                return string.Equals(asv.Value, bsv.Value, StringComparison.Ordinal);

            case OpenUIBinding ab when b is OpenUIBinding bb:
                return string.Equals(ab.StateName, bb.StateName, StringComparison.Ordinal)
                    && DeepEquals(ab.CurrentValue, bb.CurrentValue);

            case OpenUIArray aa when b is OpenUIArray ba:
                if (aa.Items.Count != ba.Items.Count) return false;
                for (var i = 0; i < aa.Items.Count; i++)
                {
                    if (!DeepEquals(aa.Items[i], ba.Items[i])) return false;
                }
                return true;

            case OpenUIObject ao when b is OpenUIObject bo:
                if (ao.Properties.Count != bo.Properties.Count) return false;
                foreach (var (k, v) in ao.Properties)
                {
                    if (!bo.Properties.TryGetValue(k, out var bv) || !DeepEquals(v, bv))
                        return false;
                }
                return true;

            case OpenUINode ae when b is OpenUINode be:
                if (!string.Equals(ae.TypeName, be.TypeName, StringComparison.Ordinal))
                    return false;
                if (ae.Props.Count != be.Props.Count) return false;
                foreach (var (k, v) in ae.Props)
                {
                    if (!be.Props.TryGetValue(k, out var bv) || !DeepEquals(v, bv))
                        return false;
                }
                if (ae.PositionalArgs.Count != be.PositionalArgs.Count) return false;
                for (var i = 0; i < ae.PositionalArgs.Count; i++)
                {
                    if (!DeepEquals(ae.PositionalArgs[i], be.PositionalArgs[i]))
                        return false;
                }
                return true;

            case OpenUIActionPlan ap when b is OpenUIActionPlan bp:
                if (ap.Steps.Count != bp.Steps.Count) return false;
                for (var i = 0; i < ap.Steps.Count; i++)
                {
                    if (!ActionStepEquals(ap.Steps[i], bp.Steps[i])) return false;
                }
                return true;

            case OpenUIReactiveAssign ra when b is OpenUIReactiveAssign rb:
                return string.Equals(ra.Target, rb.Target, StringComparison.Ordinal) &&
                       ExprEquals(ra.Expression, rb.Expression);

            default:
                return false;
        }
    }

    private static bool ActionStepEquals(OpenUIActionStep a, OpenUIActionStep b)
    {
        if (!string.Equals(a.ActionName, b.ActionName, StringComparison.Ordinal)) return false;
        if (a.RawArgs.Count != b.RawArgs.Count) return false;
        for (var i = 0; i < a.RawArgs.Count; i++)
        {
            if (!ExprEquals(a.RawArgs[i], b.RawArgs[i])) return false;
        }

        var ca = a.CapturedLocals?.Count ?? 0;
        var cb = b.CapturedLocals?.Count ?? 0;
        if (ca != cb) return false;
        if (a.CapturedLocals is not null && b.CapturedLocals is not null)
        {
            foreach (var (k, v) in a.CapturedLocals)
            {
                if (!b.CapturedLocals.TryGetValue(k, out var bv) || !DeepEquals(v, bv))
                    return false;
            }
        }
        return true;
    }

    private static bool ExprEquals(ExprNode a, ExprNode b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a.GetType() != b.GetType()) return false;

        return a switch
        {
            NullLiteralExpr => true,
            BoolLiteralExpr ab when b is BoolLiteralExpr bb => ab.Value == bb.Value,
            NumberLiteralExpr an when b is NumberLiteralExpr bn => an.Value.Equals(bn.Value),
            StringLiteralExpr asv when b is StringLiteralExpr bsv => string.Equals(asv.Value, bsv.Value, StringComparison.Ordinal),
            IdentifierExpr ai when b is IdentifierExpr bi => string.Equals(ai.Name, bi.Name, StringComparison.Ordinal),
            StateRefExpr ar when b is StateRefExpr br => string.Equals(ar.StateName, br.StateName, StringComparison.Ordinal),
            ArrayExpr aa when b is ArrayExpr ba => aa.Elements.Count == ba.Elements.Count &&
                aa.Elements.Zip(ba.Elements).All(p => ExprEquals(p.First, p.Second)),
            ObjectExpr ao when b is ObjectExpr bo => ao.Entries.Count == bo.Entries.Count &&
                ao.Entries.Zip(bo.Entries).All(p => string.Equals(p.First.Key, p.Second.Key, StringComparison.Ordinal) && ExprEquals(p.First.Value, p.Second.Value)),
            CallExpr ac when b is CallExpr bc => ac.IsFunction == bc.IsFunction &&
                string.Equals(ac.Callee, bc.Callee, StringComparison.Ordinal) &&
                ac.Arguments.Count == bc.Arguments.Count &&
                ac.Arguments.Zip(bc.Arguments).All(p => ExprEquals(p.First, p.Second)),
            MemberExpr am when b is MemberExpr bm => string.Equals(am.Field, bm.Field, StringComparison.Ordinal) && ExprEquals(am.Target, bm.Target),
            IndexExpr ai when b is IndexExpr bi => ExprEquals(ai.Target, bi.Target) && ExprEquals(ai.Index, bi.Index),
            UnaryExpr au when b is UnaryExpr bu => string.Equals(au.Operator, bu.Operator, StringComparison.Ordinal) && ExprEquals(au.Operand, bu.Operand),
            BinaryExpr ab when b is BinaryExpr bb => string.Equals(ab.Operator, bb.Operator, StringComparison.Ordinal) && ExprEquals(ab.Left, bb.Left) && ExprEquals(ab.Right, bb.Right),
            TernaryExpr at when b is TernaryExpr bt => ExprEquals(at.Condition, bt.Condition) && ExprEquals(at.Consequent, bt.Consequent) && ExprEquals(at.Alternate, bt.Alternate),
            AssignExpr aa when b is AssignExpr ba => string.Equals(aa.Target, ba.Target, StringComparison.Ordinal) && ExprEquals(aa.Value, ba.Value),
            _ => false
        };
    }
}
