using MiniLinguagem.Compiler.Lexing;

namespace MiniLinguagem.Compiler.Ast;

/// <summary>Nó que produz um valor. <c>Token</c> indica a posição usada nas mensagens.</summary>
public abstract record Expression(Token Token)
{
    public abstract T Accept<T>(IExpressionVisitor<T> visitor);
}

public sealed record NumberLiteral(Token Token) : Expression(Token)
{
    public override T Accept<T>(IExpressionVisitor<T> visitor) => visitor.VisitNumber(this);
}

public sealed record StringLiteral(Token Token) : Expression(Token)
{
    public override T Accept<T>(IExpressionVisitor<T> visitor) => visitor.VisitString(this);
}

public sealed record BooleanLiteral(Token Token) : Expression(Token)
{
    public override T Accept<T>(IExpressionVisitor<T> visitor) => visitor.VisitBoolean(this);
}

public sealed record VariableExpression(Token Name) : Expression(Name)
{
    public override T Accept<T>(IExpressionVisitor<T> visitor) => visitor.VisitVariable(this);
}

public sealed record UnaryExpression(Token Operator, Expression Operand) : Expression(Operator)
{
    public override T Accept<T>(IExpressionVisitor<T> visitor) => visitor.VisitUnary(this);
}

public sealed record BinaryExpression(Expression Left, Token Operator, Expression Right)
    : Expression(Operator)
{
    public override T Accept<T>(IExpressionVisitor<T> visitor) => visitor.VisitBinary(this);
}

public interface IExpressionVisitor<out T>
{
    T VisitNumber(NumberLiteral expression);
    T VisitString(StringLiteral expression);
    T VisitBoolean(BooleanLiteral expression);
    T VisitVariable(VariableExpression expression);
    T VisitUnary(UnaryExpression expression);
    T VisitBinary(BinaryExpression expression);
}
