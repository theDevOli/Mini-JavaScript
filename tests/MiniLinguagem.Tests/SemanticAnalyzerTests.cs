using MiniLinguagem.Compiler;
using MiniLinguagem.Compiler.Diagnostics;
using MiniLinguagem.Compiler.Semantics;
using NUnit.Framework;

namespace MiniLinguagem.Tests;

[TestFixture]
public class SemanticAnalyzerTests
{
    private static DataType TypeOf(string name, string source)
    {
        var result = MiniCompiler.Compile(source);
        Assert.That(result.Diagnostics.Where(d => d.IsError), Is.Empty);
        return result.Model!.Symbols.Single(s => s.UniqueName == name).Type;
    }

    [TestCase("seja x = 1 + 2.5;", DataType.Number)]
    [TestCase("seja x = -1;", DataType.Number)]
    [TestCase("seja x = \"a\" + \"b\";", DataType.Text)]
    [TestCase("seja x = 1 < 2;", DataType.Boolean)]
    [TestCase("seja x = \"a\" == \"b\" ou falso;", DataType.Boolean)]
    [TestCase("seja x; x = \"a\";", DataType.Text)]
    [TestCase("seja y = 1; seja x = y;", DataType.Number)]
    [TestCase("seja x;", DataType.Unknown)]
    public void InfersTypes(string source, DataType expected)
    {
        Assert.That(TypeOf("x", source), Is.EqualTo(expected));
    }

    [TestCase("x = 1;", "Variável não declarada: 'x'")]
    [TestCase("escreva(x);", "Variável não declarada: 'x'")]
    [TestCase("leia(x);", "Variável não declarada: 'x'")]
    [TestCase("seja x = x + 1;", "Variável não declarada: 'x'")]
    [TestCase("{ seja x = 1; } escreva(x);", "Variável não declarada: 'x'")]
    [TestCase("seja x = 1; variavel x = 2;", "já foi declarada")]
    [TestCase("constante X = 1; X = 2;", "constante 'X' não pode receber")]
    [TestCase("constante X = 1; leia(X);", "constante 'X' não pode receber")]
    [TestCase("seja x = 1; x = \"a\";", "é do tipo número e não pode receber um valor do tipo texto")]
    [TestCase("seja x; x = 1; x = verdadeiro;", "é do tipo número")]
    [TestCase("escreva(1 + \"a\");", "recebeu número e texto")]
    [TestCase("escreva(verdadeiro + falso);", "'+' exige")]
    [TestCase("escreva(\"a\" - \"b\");", "'-' exige operandos do tipo número")]
    [TestCase("escreva(\"a\" < \"b\");", "'<' exige operandos do tipo número")]
    [TestCase("escreva(1 == \"1\");", "'==' exige valores do mesmo tipo")]
    [TestCase("escreva(1 e verdadeiro);", "'e' exige operandos do tipo booleano")]
    [TestCase("escreva(nao 1);", "'nao' exige booleano")]
    [TestCase("escreva(-\"a\");", "'-' exige número")]
    [TestCase("se (1) { }", "condição de 'se' deve ser booleana")]
    [TestCase("enquanto (\"a\") { }", "condição de 'enquanto' deve ser booleana")]
    public void ReportsSemanticError(string source, string message)
    {
        var result = MiniCompiler.Compile(source);
        var error = result.Diagnostics.Single(d => d.IsError);
        Assert.That(error.Kind, Is.EqualTo(DiagnosticKind.Semantic));
        Assert.That(error.Message, Does.Contain(message));
        Assert.That(result.Success, Is.False);
    }

    [Test]
    public void AllowsRedeclarationInInnerScope()
    {
        const string source = "seja x = 1; { seja x = \"a\"; } x = 2;";
        Assert.That(TypeOf("x", source), Is.EqualTo(DataType.Number));
        Assert.That(TypeOf("x#2", source), Is.EqualTo(DataType.Text));
    }

    [Test]
    public void ReadValueOfUnknownTypeIsAcceptedInAnyOperation()
    {
        var result = MiniCompiler.Compile("seja x; leia(x); escreva(x + 1, x + \"a\", nao x);");
        Assert.That(result.Diagnostics, Is.Empty);
    }

    [TestCase("seja x; escreva(x);", "antes de receber um valor")]
    [TestCase("escreva(1 / 0);", "Divisão por zero")]
    [TestCase("escreva(1 / 0.0);", "Divisão por zero")]
    public void WarningsDoNotStopCompilation(string source, string message)
    {
        var result = MiniCompiler.Compile(source);
        Assert.That(result.Success, Is.True);
        Assert.That(result.Diagnostics.Single().ToString(), Does.StartWith("Aviso").And.Contain(message));
    }

    [Test]
    public void ReportsPositionOfOperator()
    {
        var error = MiniCompiler.Compile("seja a = 1;\nescreva(a + \"b\");").Diagnostics.Single();
        Assert.That((error.Line, error.Column), Is.EqualTo((2, 11)));
    }
}
