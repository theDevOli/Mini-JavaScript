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
    private readonly List<Token> _undeclared = [];

    /// <summary>Variáveis que com certeza já receberam valor no ponto atual do programa.</summary>
    private HashSet<Symbol> _assigned = [];

    public SemanticAnalyzer(DiagnosticBag diagnostics)
    {
        _diagnostics = diagnostics ?? throw new ArgumentNullException(nameof(diagnostics));
    }

    public SemanticModel Analyze(ProgramNode program)
    {
        foreach (Statement statement in program.Statements)
            statement.Accept(this);

        ReportUndeclared();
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
            Assign(symbol, known);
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

        Assign(symbol, type);
    }

    public void VisitRead(ReadStatement statement)
    {
        if (ResolveForWriting(statement.Name) is { } symbol)
            Assign(symbol, DataType.Unknown);
    }

    public void VisitWrite(WriteStatement statement)
    {
        foreach (Expression argument in statement.Arguments)
            argument.Accept(this);
    }

    public void VisitIf(IfStatement statement)
    {
        CheckCondition(statement.Condition, "se");
        var assignedBefore = new HashSet<Symbol>(_assigned);

        statement.ThenBranch.Accept(this);
        HashSet<Symbol> assignedInThen = _assigned;

        _assigned = assignedBefore;
        statement.ElseBranch?.Accept(this);

        // Só um dos ramos executa: o valor só é garantido se os dois o atribuírem.
        _assigned.IntersectWith(assignedInThen);
    }

    public void VisitWhile(WhileStatement statement)
    {
        CheckCondition(statement.Condition, "enquanto");
        var assignedBefore = new HashSet<Symbol>(_assigned);
        statement.Body.Accept(this);

        // O corpo pode não executar nenhuma vez, então suas atribuições não são garantidas.
        _assigned = assignedBefore;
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

        if (!_assigned.Contains(symbol))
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

    private void Assign(Symbol symbol, DataType type)
    {
        _assigned.Add(symbol);
        symbol.InferType(type);
    }

    private Symbol? Resolve(Token name)
    {
        if (_symbols.Find(name.Lexeme) is not { } symbol)
        {
            if (_symbols.FindLastDeclared(name.Lexeme) is { } outOfScope)
                Error(name, $"Variável não declarada: '{name.Lexeme}'. "
                    + $"A declaração da linha {outOfScope.Line} só vale dentro do bloco em que foi feita.");
            else
                _undeclared.Add(name);
            return null;
        }

        _references[name] = symbol;
        return symbol;
    }

    /// <summary>
    /// Informa os nomes não declarados no fim da análise, quando já se sabe se existe
    /// uma declaração mais abaixo no programa.
    /// </summary>
    private void ReportUndeclared()
    {
        foreach (Token name in _undeclared)
        {
            string message = $"Variável não declarada: '{name.Lexeme}'.";
            if (_symbols.FindInCurrentScope(name.Lexeme) is { } later && later.Line > name.Line)
                message += $" Ela só é declarada depois, na linha {later.Line}.";
            Error(name, message);
        }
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
