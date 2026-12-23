using MiniLinguagem.Compiler.Lexing;

namespace MiniLinguagem.Compiler.Ast;

/// <summary>Raiz da Árvore Sintática Abstrata.</summary>
public sealed record ProgramNode(IReadOnlyList<Statement> Statements);

/// <summary>Nó que executa uma ação e não produz valor.</summary>
public abstract record Statement
{
    public abstract void Accept(IStatementVisitor visitor);
}

/// <summary>Declaração com <c>seja</c>, <c>variavel</c> ou <c>constante</c>.</summary>
public sealed record DeclarationStatement(Token Keyword, Token Name, Expression? Initializer) : Statement
{
    public bool IsConstant => Keyword.Type == TokenType.Constante;

    public override void Accept(IStatementVisitor visitor) => visitor.VisitDeclaration(this);
}

public sealed record AssignmentStatement(Token Name, Expression Value) : Statement
{
    public override void Accept(IStatementVisitor visitor) => visitor.VisitAssignment(this);
}

public sealed record ReadStatement(Token Name) : Statement
{
    public override void Accept(IStatementVisitor visitor) => visitor.VisitRead(this);
}

public sealed record WriteStatement(IReadOnlyList<Expression> Arguments) : Statement
{
    public override void Accept(IStatementVisitor visitor) => visitor.VisitWrite(this);
}

/// <summary><c>ElseBranch</c> é um bloco (<c>senao</c>) ou outro <c>se</c> (<c>senao se</c>).</summary>
public sealed record IfStatement(Expression Condition, BlockStatement ThenBranch, Statement? ElseBranch)
    : Statement
{
    public override void Accept(IStatementVisitor visitor) => visitor.VisitIf(this);
}

public sealed record WhileStatement(Expression Condition, BlockStatement Body) : Statement
{
    public override void Accept(IStatementVisitor visitor) => visitor.VisitWhile(this);
}

public sealed record BlockStatement(IReadOnlyList<Statement> Statements) : Statement
{
    public override void Accept(IStatementVisitor visitor) => visitor.VisitBlock(this);
}

public interface IStatementVisitor
{
    void VisitDeclaration(DeclarationStatement statement);
    void VisitAssignment(AssignmentStatement statement);
    void VisitRead(ReadStatement statement);
    void VisitWrite(WriteStatement statement);
    void VisitIf(IfStatement statement);
    void VisitWhile(WhileStatement statement);
    void VisitBlock(BlockStatement statement);
}
