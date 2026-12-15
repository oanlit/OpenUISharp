namespace OpenUISharp.Lang.Ast;

public enum StatementKind
{
    Value,
    State,
    Query,
    Mutation
}

public sealed record OpenUIStatement(
    string Name,
    StatementKind Kind,
    ExprNode Expression,
    string RawText,
    bool WasImplicitlyClosed = false,
    bool IsPending = false
);

public sealed record OpenUIParseDiagnostic(
    string Code,
    string Message,
    int Line,
    string RawText
);

public sealed record OpenUIProgram(
    IReadOnlyList<OpenUIStatement> Statements,
    bool IsIncomplete = false,
    IReadOnlyList<OpenUIParseDiagnostic>? Diagnostics = null,
    bool HasNonEmptyInput = false
);

public abstract record ExprNode;

public sealed record NullLiteralExpr : ExprNode
{
    public static readonly NullLiteralExpr Instance = new();
}

public sealed record BoolLiteralExpr(bool Value) : ExprNode;
public sealed record NumberLiteralExpr(double Value) : ExprNode;
public sealed record StringLiteralExpr(string Value) : ExprNode;

public sealed record IdentifierExpr(string Name) : ExprNode;
public sealed record StateRefExpr(string StateName) : ExprNode;

public sealed record ArrayExpr(IReadOnlyList<ExprNode> Elements) : ExprNode;
public sealed record ObjectEntry(string Key, ExprNode Value);
public sealed record ObjectExpr(IReadOnlyList<ObjectEntry> Entries) : ExprNode;

public sealed record CallExpr(
    string Callee,
    bool IsFunction,
    IReadOnlyList<ExprNode> Arguments
) : ExprNode;

public sealed record MemberExpr(ExprNode Target, string Field) : ExprNode;
public sealed record IndexExpr(ExprNode Target, ExprNode Index) : ExprNode;
public sealed record AssignExpr(string Target, ExprNode Value) : ExprNode;

public sealed record UnaryExpr(string Operator, ExprNode Operand) : ExprNode;
public sealed record BinaryExpr(string Operator, ExprNode Left, ExprNode Right) : ExprNode;
public sealed record TernaryExpr(ExprNode Condition, ExprNode Consequent, ExprNode Alternate) : ExprNode;
