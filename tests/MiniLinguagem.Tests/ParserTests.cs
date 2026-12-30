using MiniLinguagem.Compiler.Ast;
using MiniLinguagem.Compiler.Diagnostics;
using MiniLinguagem.Compiler.Lexing;
using MiniLinguagem.Compiler.Parsing;
using NUnit.Framework;

namespace MiniLinguagem.Tests;

[TestFixture]
public class ParserTests
{
    private static (ProgramNode Program, IReadOnlyList<Diagnostic> Errors) Parse(string source)
    {
        var diagnostics = new DiagnosticBag();
        var tokens = new Lexer(source, diagnostics).ScanTokens();
        var program = new Parser(tokens, diagnostics).Parse();
        return (program, diagnostics.InSourceOrder());
    }

    private static T ParseSingle<T>(string source) where T : Statement
    {
        var (program, errors) = Parse(source);
        Assert.That(errors, Is.Empty);
        Assert.That(program.Statements, Has.Count.EqualTo(1));
        Assert.That(program.Statements[0], Is.TypeOf<T>());
        return (T)program.Statements[0];
    }

    /// <summary>Escreve a expressão com todos os parênteses, revelando a forma da árvore.</summary>
    private static string Shape(Expression expression) => expression switch
    {
        BinaryExpression b => $"({Shape(b.Left)} {b.Operator.Lexeme} {Shape(b.Right)})",
        UnaryExpression u => $"({u.Operator.Lexeme} {Shape(u.Operand)})",
        _ => expression.Token.Lexeme
    };

    [TestCase("2 + 3 * 4", "(2 + (3 * 4))")]
    [TestCase("(2 + 3) * 4", "((2 + 3) * 4)")]
    [TestCase("10 - 4 - 3", "((10 - 4) - 3)")]
    [TestCase("8 / 4 * 2", "((8 / 4) * 2)")]
    [TestCase("-a * b", "((- a) * b)")]
    [TestCase("- -a", "(- (- a))")]
    [TestCase("a + 1 > b * 2", "((a + 1) > (b * 2))")]
    [TestCase("a > b == c < d", "((a > b) == (c < d))")]
    [TestCase("a ou b e c", "(a ou (b e c))")]
    [TestCase("nao a e b", "((nao a) e b)")]
    [TestCase("a == b e c != d", "((a == b) e (c != d))")]
    public void RespectsPrecedenceAndAssociativity(string expression, string expected)
    {
        var assignment = ParseSingle<AssignmentStatement>($"x = {expression};");
        Assert.That(Shape(assignment.Value), Is.EqualTo(expected));
    }

    [TestCase("seja x = 1;", false, true)]
    [TestCase("variavel x;", false, false)]
    [TestCase("constante x = 1;", true, true)]
    public void ParsesDeclarations(string source, bool isConstant, bool hasInitializer)
    {
        var declaration = ParseSingle<DeclarationStatement>(source);
        Assert.That(declaration.Name.Lexeme, Is.EqualTo("x"));
        Assert.That(declaration.IsConstant, Is.EqualTo(isConstant));
        Assert.That(declaration.Initializer is not null, Is.EqualTo(hasInitializer));
    }

    [Test]
    public void ParsesReadAndWrite()
    {
        Assert.That(ParseSingle<ReadStatement>("leia(x);").Name.Lexeme, Is.EqualTo("x"));
        Assert.That(ParseSingle<WriteStatement>("escreva(\"a\", x, 1 + 2);").Arguments, Has.Count.EqualTo(3));
        Assert.That(ParseSingle<WriteStatement>("escreva();").Arguments, Is.Empty);
    }

    [Test]
    public void ParsesIfElseChain()
    {
        var statement = ParseSingle<IfStatement>("se (a) { x = 1; } senao se (b) { } senao { y = 2; }");
        Assert.That(statement.ThenBranch.Statements, Has.Count.EqualTo(1));

        var chained = (IfStatement)statement.ElseBranch!;
        Assert.That(chained.ElseBranch, Is.TypeOf<BlockStatement>());
    }

    [Test]
    public void ParsesWhileAndNestedBlocks()
    {
        var statement = ParseSingle<WhileStatement>("enquanto (x < 3) { { x = x + 1; } }");
        Assert.That(statement.Body.Statements[0], Is.TypeOf<BlockStatement>());
    }

    [TestCase("")]
    [TestCase("// só comentário")]
    public void AcceptsEmptyProgram(string source)
    {
        var (program, errors) = Parse(source);
        Assert.That(program.Statements, Is.Empty);
        Assert.That(errors, Is.Empty);
    }

    [TestCase("seja x = 1\nseja y = 2;", 1, "Faltou ';'")]
    [TestCase("constante X;", 1, "precisa receber um valor")]
    [TestCase("seja x = 10 + ;", 1, "Esperada uma expressão, mas foi encontrado ';'")]
    [TestCase("se (x > 1 {\n}", 1, "Faltou ')'")]
    [TestCase("se x > 1) { }", 1, "Esperado '(' depois de 'se'")]
    [TestCase("se (x)\n  y = 1;", 1, "o corpo precisa estar entre chaves")]
    [TestCase("enquanto (x) {\n y = 1;", 2, "Faltou '}' para fechar o bloco aberto na linha 1")]
    [TestCase("x = 1;\n}", 2, "'}' sem '{'")]
    [TestCase("senao { }", 1, "'senao' sem um 'se'")]
    [TestCase("x = 1;;", 1, "';' sobrando")]
    [TestCase("x = 5 5;", 1, "Foi encontrado o número '5'")]
    [TestCase("x 5;", 1, "Esperado '=' depois de 'x'")]
    [TestCase("leia(10);", 1, "Esperado o nome de uma variável")]
    [TestCase("seja = 10;", 1, "Esperado o nome da variável")]
    [TestCase("let x = 10;", 1, "'let' não é um comando")]
    [TestCase("for (i = 0; i < 3; i = i + 1) { x = 1; }", 1, "'for' não é um comando")]
    [TestCase("escreva(\"a\"", 1, "Faltou ')'")]
    [TestCase("+ 1;", 1, "Esperado um comando")]
    [TestCase("seja se = 1;", 1, "'se' é uma palavra reservada")]
    [TestCase("leia(enquanto);", 1, "'enquanto' é uma palavra reservada")]
    [TestCase("se (x = 1) { }", 1, "Para comparar, use '=='")]
    [TestCase("x = 10 +\nseja y = 2;", 1, "Esperada uma expressão depois de '+'")]
    public void ReportsSyntaxError(string source, int line, string message)
    {
        var errors = Parse(source).Errors;
        Assert.That(errors[0].Kind, Is.EqualTo(DiagnosticKind.Syntactic));
        Assert.That(errors[0].Line, Is.EqualTo(line));
        Assert.That(errors[0].Message, Does.Contain(message));
    }

    [TestCase("se (x > ) { x = 1; } senao { x = 2; }")]
    [TestCase("if (x) { x = 1; } y = 2;")]
    [TestCase("let x = 10; seja y = 1;")]
    [TestCase("seja x = 1\nseja y = 2;")]
    [TestCase("seja se = 1; seja y = 2;")]
    [TestCase("leia(senao); seja y = 2;")]
    [TestCase("constante e = 1; seja y = 2;")]
    [TestCase("constante X 5; seja y = 2;")]
    [TestCase("enquanto (x = 1) { y = 2; } y = 3;")]
    [TestCase("x = 10 *\nseja y = 2;")]
    public void OneMistakeProducesOneError(string source)
    {
        Assert.That(Parse(source).Errors, Has.Count.EqualTo(1));
    }

    [Test]
    public void PointsMissingSemicolonToEndOfPreviousToken()
    {
        var error = Parse("seja texto = \"a\\n\"\nleia(texto);").Errors.Single();
        Assert.That((error.Line, error.Column), Is.EqualTo((1, 19)));
        Assert.That(error.ToString(), Does.StartWith("Erro sintático na linha 1, coluna 19:"));
    }

    [Test]
    public void ContinuesAfterErrorsAndReportsAll()
    {
        var (program, errors) = Parse("seja = 1;\nseja a = 1;\nseja b = ;\nleia();\nseja c = 2;");
        Assert.That(errors.Select(e => e.Line), Is.EqualTo(new[] { 1, 3, 4 }));
        Assert.That(program.Statements, Has.Count.EqualTo(2));
    }

    [Test]
    public void ConstantWithoutValueDoesNotHideErrorOnNextLine()
    {
        var errors = Parse("constante X\ny = ;").Errors;
        Assert.That(errors.Select(e => e.Line), Is.EqualTo(new[] { 1, 2 }));
    }

    [TestCase("(")]
    [TestCase("-")]
    [TestCase("nao ")]
    public void RejectsExcessiveExpressionNestingWithoutCrashing(string prefix)
    {
        var source = "x = " + string.Concat(Enumerable.Repeat(prefix, 100_000)) + "1;";
        Assert.That(Parse(source).Errors.Single().Message, Does.Contain("aninhado demais"));
    }

    [Test]
    public void RejectsHugeExpressionAndBlockNestingWithoutCrashing()
    {
        var sum = "x = 1" + string.Concat(Enumerable.Repeat(" + 1", 100_000)) + ";";
        Assert.That(Parse(sum).Errors.Single().Message, Does.Contain("grande demais"));
        Assert.That(Parse(new string('{', 100_000)).Errors.Single().Message, Does.Contain("aninhado demais"));
    }

    [Test]
    public void PrintsTree()
    {
        var program = Parse("se (a) { x = -1; } senao { escreva(\"oi\"); }").Program;
        var expected = string.Join(Environment.NewLine,
            "Programa",
            "└── Se",
            "    ├── Condição",
            "    │   └── Variável a",
            "    ├── Então",
            "    │   └── Atribuição x",
            "    │       └── Unário -",
            "    │           └── Número 1",
            "    └── Senão",
            "        └── Escreva",
            "            └── Texto \"oi\"",
            "");
        Assert.That(AstPrinter.Print(program), Is.EqualTo(expected));
    }
}
