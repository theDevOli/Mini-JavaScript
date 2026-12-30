using MiniLinguagem.Compiler.Ast;
using MiniLinguagem.Compiler.Lexing;
using MiniLinguagem.Compiler.Semantics;

namespace MiniLinguagem.Compiler.CodeGeneration;

/// <summary>
/// Traduz a AST para código de três endereços. Só deve receber programas sem erros.
/// Visitar uma expressão gera o código das partes dela e devolve a última operação,
/// ainda sem destino: quem chamou decide se ela vai para uma variável ou um temporário.
/// </summary>
public sealed class CodeGenerator : IStatementVisitor, IExpressionVisitor<Value>
{
    private readonly SemanticModel _model;
    private readonly HashSet<string> _variableNames;
    private readonly List<Instruction> _code = [];
    private int _temporaryCount;
    private int _labelCount;

    public CodeGenerator(SemanticModel model)
    {
        _model = model ?? throw new ArgumentNullException(nameof(model));
        _variableNames = model.Symbols.Select(s => s.UniqueName).ToHashSet();
    }

    public IReadOnlyList<Instruction> Generate(ProgramNode program)
    {
        foreach (Statement statement in program.Statements)
            statement.Accept(this);

        return _code;
    }

    // ----- Comandos -----

    public void VisitDeclaration(DeclarationStatement statement)
    {
        // Uma declaração sem valor só interessa à tabela de símbolos.
        if (statement.Initializer is { } initializer)
            Emit(new AssignInstruction(NameOf(statement.Name), initializer.Accept(this)));
    }

    public void VisitAssignment(AssignmentStatement statement)
        => Emit(new AssignInstruction(NameOf(statement.Name), statement.Value.Accept(this)));

    public void VisitRead(ReadStatement statement)
        => Emit(new ReadInstruction(NameOf(statement.Name)));

    public void VisitWrite(WriteStatement statement)
    {
        // Todos os argumentos são calculados antes do primeiro 'param'.
        Operand[] arguments = statement.Arguments.Select(Evaluate).ToArray();
        foreach (Operand argument in arguments)
            Emit(new ParamInstruction(argument));

        Emit(new WriteInstruction(arguments.Length));
    }

    public void VisitIf(IfStatement statement)
    {
        string elseLabel = NewLabel();
        Emit(new IfFalseInstruction(Evaluate(statement.Condition), elseLabel));
        statement.ThenBranch.Accept(this);

        if (statement.ElseBranch is null)
        {
            Emit(new LabelInstruction(elseLabel));
            return;
        }

        string endLabel = NewLabel();
        Emit(new GotoInstruction(endLabel));
        Emit(new LabelInstruction(elseLabel));
        statement.ElseBranch.Accept(this);
        Emit(new LabelInstruction(endLabel));
    }

    public void VisitWhile(WhileStatement statement)
    {
        string startLabel = NewLabel();
        string endLabel = NewLabel();

        // A condição fica depois do rótulo para ser recalculada a cada repetição.
        Emit(new LabelInstruction(startLabel));
        Emit(new IfFalseInstruction(Evaluate(statement.Condition), endLabel));
        statement.Body.Accept(this);
        Emit(new GotoInstruction(startLabel));
        Emit(new LabelInstruction(endLabel));
    }

    public void VisitBlock(BlockStatement statement)
    {
        foreach (Statement child in statement.Statements)
            child.Accept(this);
    }

    // ----- Expressões -----

    public Value VisitNumber(NumberLiteral expression) => new Operand(expression.Token.Lexeme);

    public Value VisitString(StringLiteral expression)
        => new Operand(TextFormatter.Quote(expression.Token.Lexeme));

    public Value VisitBoolean(BooleanLiteral expression) => new Operand(expression.Token.Lexeme);

    public Value VisitVariable(VariableExpression expression) => new Operand(NameOf(expression.Name));

    public Value VisitUnary(UnaryExpression expression)
    {
        Operand operand = Evaluate(expression.Operand);

        // O '+' unário não altera o valor.
        return expression.Operator.Type == TokenType.Plus
            ? operand
            : new UnaryOperation(expression.Operator.Lexeme, operand);
    }

    public Value VisitBinary(BinaryExpression expression)
    {
        Operand left = Evaluate(expression.Left);
        Operand right = Evaluate(expression.Right);
        return new BinaryOperation(left, expression.Operator.Lexeme, right);
    }

    // ----- Apoio -----

    /// <summary>Reduz a expressão a um operando, guardando a operação em um temporário se preciso.</summary>
    private Operand Evaluate(Expression expression)
    {
        Value value = expression.Accept(this);
        if (value is Operand operand)
            return operand;

        string temporary = NewTemporary();
        Emit(new AssignInstruction(temporary, value));
        return new Operand(temporary);
    }

    /// <summary>Nome único: variáveis de escopos diferentes com o mesmo nome não se misturam.</summary>
    private string NameOf(Token name) => _model.SymbolOf(name).UniqueName;

    private string NewTemporary()
    {
        string name;
        do
            name = $"t{++_temporaryCount}";
        while (_variableNames.Contains(name)); // o programa pode ter uma variável chamada t1

        return name;
    }

    private string NewLabel() => $"L{++_labelCount}";

    private void Emit(Instruction instruction) => _code.Add(instruction);
}
