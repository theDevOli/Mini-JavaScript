using System.Text;

namespace MiniLinguagem.Compiler.Ast;

/// <summary>Desenha a AST em texto, com um nó por linha.</summary>
public sealed class AstPrinter : IStatementVisitor, IExpressionVisitor<AstPrinter.TreeNode>
{
    public sealed record TreeNode(string Label, params TreeNode[] Children);

    private TreeNode _lastStatement = new(string.Empty);

    public static string Print(ProgramNode program)
    {
        var printer = new AstPrinter();
        var output = new StringBuilder("Programa").AppendLine();
        AppendChildren(output, printer.BuildAll(program.Statements), string.Empty);
        return output.ToString();
    }

    private static void AppendChildren(StringBuilder output, TreeNode[] children, string indent)
    {
        for (int i = 0; i < children.Length; i++)
        {
            bool isLast = i == children.Length - 1;
            output.Append(indent).Append(isLast ? "└── " : "├── ").AppendLine(children[i].Label);
            AppendChildren(output, children[i].Children, indent + (isLast ? "    " : "│   "));
        }
    }

    private TreeNode Build(Statement statement)
    {
        statement.Accept(this);
        return _lastStatement;
    }

    private TreeNode[] BuildAll(IEnumerable<Statement> statements)
        => statements.Select(Build).ToArray();

    public void VisitDeclaration(DeclarationStatement statement)
    {
        string label = $"Declaração ({statement.Keyword.Lexeme}) {statement.Name.Lexeme}";
        _lastStatement = statement.Initializer is null
            ? new TreeNode(label)
            : new TreeNode(label, statement.Initializer.Accept(this));
    }

    public void VisitAssignment(AssignmentStatement statement)
        => _lastStatement = new TreeNode($"Atribuição {statement.Name.Lexeme}", statement.Value.Accept(this));

    public void VisitRead(ReadStatement statement)
        => _lastStatement = new TreeNode($"Leia {statement.Name.Lexeme}");

    public void VisitWrite(WriteStatement statement)
        => _lastStatement = new TreeNode("Escreva",
            statement.Arguments.Select(a => a.Accept(this)).ToArray());

    public void VisitIf(IfStatement statement)
    {
        var children = new List<TreeNode>
        {
            new("Condição", statement.Condition.Accept(this)),
            new("Então", BuildAll(statement.ThenBranch.Statements))
        };

        if (statement.ElseBranch is BlockStatement block)
            children.Add(new TreeNode("Senão", BuildAll(block.Statements)));
        else if (statement.ElseBranch is not null)
            children.Add(new TreeNode("Senão", Build(statement.ElseBranch)));

        _lastStatement = new TreeNode("Se", children.ToArray());
    }

    public void VisitWhile(WhileStatement statement)
        => _lastStatement = new TreeNode("Enquanto",
            new TreeNode("Condição", statement.Condition.Accept(this)),
            new TreeNode("Corpo", BuildAll(statement.Body.Statements)));

    public void VisitBlock(BlockStatement statement)
        => _lastStatement = new TreeNode("Bloco", BuildAll(statement.Statements));

    public TreeNode VisitNumber(NumberLiteral expression) => new($"Número {expression.Token.Lexeme}");

    public TreeNode VisitString(StringLiteral expression)
        => new($"Texto {TextFormatter.Quote(expression.Token.Lexeme)}");

    public TreeNode VisitBoolean(BooleanLiteral expression) => new($"Booleano {expression.Token.Lexeme}");

    public TreeNode VisitVariable(VariableExpression expression) => new($"Variável {expression.Name.Lexeme}");

    public TreeNode VisitUnary(UnaryExpression expression)
        => new($"Unário {expression.Operator.Lexeme}", expression.Operand.Accept(this));

    public TreeNode VisitBinary(BinaryExpression expression)
        => new($"Binário {expression.Operator.Lexeme}",
            expression.Left.Accept(this), expression.Right.Accept(this));
}
