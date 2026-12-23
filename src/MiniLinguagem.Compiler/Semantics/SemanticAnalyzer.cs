using System.Globalization;
using MiniLinguagem.Compiler.Ast;
using MiniLinguagem.Compiler.Diagnostics;
using MiniLinguagem.Compiler.Lexing;

namespace MiniLinguagem.Compiler.Semantics;

/// <summary>
/// Percorre a AST verificando declarações, escopos, constantes e tipos.
/// Visitar uma expressão devolve o tipo dela.
/// </summary>
public sealed class SemanticAnalyzer : IStatementVisitor, IExpressionVisitor<DataType>
{
    private readonly DiagnosticBag _diagnostics;
    private readonly SymbolTable _symbols = new();
    private readonly Dictionary<Token, Symbol> _references = [];

    public SemanticAnalyzer(DiagnosticBag diagnostics)
    {
        _diagnostics = diagnostics ?? throw new ArgumentNullException(nameof(diagnostics));
    }

    public SemanticModel Analyze(ProgramNode program)
    {
        foreach (Statement statement in program.Statements)
            statement.Accept(this);

        return new SemanticModel(_symbols.All, _references);
    }

    // ----- Comandos -----

    public void VisitDeclaration(DeclarationStatement statement)
    {
        // O valor é analisado antes de declarar: em "seja x = x;" o x da direita ainda não existe.
        DataType? type = statement.Initializer?.Accept(this);
        Token name = statement.Name;

        if (_symbols.FindInCurrentScope(name.Lexeme) is { } existing)
        {
            Error(name, $"'{name.Lexeme}' já foi declarada neste escopo, na linha {existing.Line}.");
            return;
        }

        Symbol symbol = _symbols.Declare(name, statement.IsConstant);
        _references[name] = symbol;
        if (type is { } known)
            symbol.Assign(known);
    }

    public void VisitAssignment(AssignmentStatement statement)
    {
        DataType type = statement.Value.Accept(this);
        if (ResolveForWriting(statement.Name) is not { } symbol)
            return;

        if (!symbol.Type.Accepts(type))
        {
            Error(statement.Name, $"Tipos incompatíveis: '{symbol.Name}' é do tipo {symbol.Type.ToPortuguese()} "
                + $"e não pode receber um valor do tipo {type.ToPortuguese()}.");
            return;
        }

        symbol.Assign(type);
    }

    public void VisitRead(ReadStatement statement)
        => ResolveForWriting(statement.Name)?.Assign(DataType.Unknown);

    public void VisitWrite(WriteStatement statement)
    {
        foreach (Expression argument in statement.Arguments)
            argument.Accept(this);
    }

    public void VisitIf(IfStatement statement)
    {
        CheckCondition(statement.Condition, "se");
        statement.ThenBranch.Accept(this);
        statement.ElseBranch?.Accept(this);
    }

    public void VisitWhile(WhileStatement statement)
    {
        CheckCondition(statement.Condition, "enquanto");
        statement.Body.Accept(this);
    }

    public void VisitBlock(BlockStatement statement)
    {
        _symbols.EnterScope();
        foreach (Statement child in statement.Statements)
            child.Accept(this);
        _symbols.ExitScope();
    }

    // ----- Expressões -----

    public DataType VisitNumber(NumberLiteral expression) => DataType.Number;

    public DataType VisitString(StringLiteral expression) => DataType.Text;

    public DataType VisitBoolean(BooleanLiteral expression) => DataType.Boolean;

    public DataType VisitVariable(VariableExpression expression)
    {
        if (Resolve(expression.Name) is not { } symbol)
            return DataType.Unknown;

        if (!symbol.HasValue)
            Warn(expression.Name, $"'{symbol.Name}' pode estar sendo usada antes de receber um valor.");

        return symbol.Type;
    }

    public DataType VisitUnary(UnaryExpression expression)
    {
        DataType expected = expression.Operator.Type == TokenType.Nao ? DataType.Boolean : DataType.Number;
        DataType actual = expression.Operand.Accept(this);

        if (!expected.Accepts(actual))
        {
            Error(expression.Operator, $"Operação incompatível: '{expression.Operator.Lexeme}' exige "
                + $"{expected.ToPortuguese()}, mas recebeu {actual.ToPortuguese()}.");
        }

        return expected;
    }

    public DataType VisitBinary(BinaryExpression expression)
    {
        DataType left = expression.Left.Accept(this);
        DataType right = expression.Right.Accept(this);

        switch (expression.Operator.Type)
        {
            case TokenType.Plus:
                return CheckAddition(expression.Operator, left, right);
            case TokenType.EqualEqual:
            case TokenType.BangEqual:
                if (!left.Accepts(right))
                    IncompatibleOperands(expression.Operator, left, right, "valores do mesmo tipo");
                return DataType.Boolean;
            case TokenType.E:
            case TokenType.Ou:
                RequireOperands(expression.Operator, left, right, DataType.Boolean);
                return DataType.Boolean;
            case TokenType.Greater:
            case TokenType.Less:
            case TokenType.GreaterEqual:
            case TokenType.LessEqual:
                RequireOperands(expression.Operator, left, right, DataType.Number);
                return DataType.Boolean;
            default:
                RequireOperands(expression.Operator, left, right, DataType.Number);
                WarnDivisionByZero(expression);
                return DataType.Number;
        }
    }

    // ----- Regras de tipo -----

    /// <summary>'+' soma dois números ou concatena dois textos, sem misturar os tipos.</summary>
    private DataType CheckAddition(Token op, DataType left, DataType right)
    {
        if (!left.Accepts(right) || left == DataType.Boolean || right == DataType.Boolean)
        {
            IncompatibleOperands(op, left, right, "dois números ou dois textos");
            return DataType.Unknown;
        }

        return left == DataType.Unknown ? right : left;
    }

    private void RequireOperands(Token op, DataType left, DataType right, DataType expected)
    {
        if (!expected.Accepts(left) || !expected.Accepts(right))
            IncompatibleOperands(op, left, right, $"operandos do tipo {expected.ToPortuguese()}");
    }

    private void IncompatibleOperands(Token op, DataType left, DataType right, string expected)
        => Error(op, $"Tipos incompatíveis: '{op.Lexeme}' exige {expected}, "
            + $"mas recebeu {left.ToPortuguese()} e {right.ToPortuguese()}.");

    private void CheckCondition(Expression condition, string command)
    {
        DataType type = condition.Accept(this);
        if (!DataType.Boolean.Accepts(type))
            Error(condition.Token, $"A condição de '{command}' deve ser booleana, mas é do tipo {type.ToPortuguese()}.");
    }

    private void WarnDivisionByZero(BinaryExpression expression)
    {
        if (expression.Operator.Type == TokenType.Slash
            && expression.Right is NumberLiteral literal
            && double.Parse(literal.Token.Lexeme, CultureInfo.InvariantCulture) == 0)
            Warn(expression.Operator, "Divisão por zero.");
    }

    // ----- Nomes -----

    private Symbol? Resolve(Token name)
    {
        if (_symbols.Find(name.Lexeme) is not { } symbol)
        {
            Error(name, $"Variável não declarada: '{name.Lexeme}'.");
            return null;
        }

        _references[name] = symbol;
        return symbol;
    }

    private Symbol? ResolveForWriting(Token name)
    {
        Symbol? symbol = Resolve(name);
        if (symbol is not { IsConstant: true })
            return symbol;

        Error(name, $"A constante '{name.Lexeme}' não pode receber um novo valor.");
        return null;
    }

    private void Error(Token token, string message)
        => _diagnostics.Report(DiagnosticKind.Semantic, message, token.Line, token.Column);

    private void Warn(Token token, string message)
        => _diagnostics.Report(DiagnosticKind.Warning, message, token.Line, token.Column);
}
