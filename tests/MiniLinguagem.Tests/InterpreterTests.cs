using MiniLinguagem.Compiler;
using MiniLinguagem.Compiler.Execution;
using NUnit.Framework;

namespace MiniLinguagem.Tests;

[TestFixture]
public class InterpreterTests
{
    /// <summary>Compila, executa e devolve as linhas escritas pelo programa.</summary>
    private static string[] Run(string source, params string[] input)
    {
        var result = MiniCompiler.Compile(source);
        Assert.That(result.Success, Is.True);

        var output = new StringWriter { NewLine = "\n" };
        new Interpreter(result.Code!, result.Model!, new StringReader(string.Join('\n', input)), output).Run();
        return output.ToString().Split('\n').SkipLast(1).ToArray();
    }

    private static string[] RunExample(string path, params string[] input)
        => Run(File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "exemplos", path)), input);

    [TestCase("2 + 3 * 4", "14")]
    [TestCase("(2 + 3) * 4", "20")]
    [TestCase("10 - 4 - 3", "3")]
    [TestCase("7 / 2", "3.5")]
    [TestCase("- -5", "5")]
    [TestCase("0 * -1", "0")]
    [TestCase("1000000 * 1000000 * 1000000", "1000000000000000000")]
    [TestCase("1 / 0", "infinito")]
    [TestCase("\"a\" + \"b\"", "ab")]
    [TestCase("\"aspas \\\" e barra \\\\\"", "aspas \" e barra \\")]
    [TestCase("1 < 2 e nao falso", "verdadeiro")]
    [TestCase("1 >= 2 ou falso", "falso")]
    [TestCase("\"a\" == \"a\"", "verdadeiro")]
    [TestCase("1 != 1", "falso")]
    public void EvaluatesExpression(string expression, string expected)
    {
        Assert.That(Run($"escreva({expression});"), Is.EqualTo(new[] { expected }));
    }

    [Test]
    public void SeparatesArgumentsWithSpace()
    {
        Assert.That(Run("escreva(\"x:\", 1, verdadeiro); escreva();"), Is.EqualTo(new[] { "x: 1 verdadeiro", "" }));
    }

    [TestCase("20", "Maior de idade")]
    [TestCase("17", "Menor de idade")]
    public void RunsOriginalExample(string age, string expected)
    {
        Assert.That(RunExample("valido.mini", age), Is.EqualTo(new[]
        {
            $"Nome: Ana Idade: {age}", expected, "0", "1", "2"
        }));
    }

    [Test]
    public void RunsFactorialExample()
    {
        Assert.That(RunExample("validos/fatorial.mini", "5"), Is.EqualTo(new[] { "Digite um número:", "Fatorial: 120" }));
    }

    [Test]
    public void RunsAverageExampleRepeatingInvalidGrade()
    {
        Assert.That(RunExample("validos/media.mini", "8", "11", "6", "10"),
            Is.EqualTo(new[] { "Nota inválida: 11", "Aprovado com 8" }));
    }

    [Test]
    public void KeepsVariablesOfDifferentScopesApart()
    {
        Assert.That(RunExample("validos/escopos.mini"), Is.EqualTo(new[] { "interno", "1", "11" }));
    }

    [Test]
    public void AsksAgainWhenInputHasWrongType()
    {
        Assert.That(Run("seja n = 0; leia(n); escreva(n);", "abc", "7,5"), Is.EqualTo(new[]
        {
            "Valor inválido: 'abc'. Digite um valor do tipo número.", "7.5"
        }));
    }

    [Test]
    public void TextVariableKeepsDigitsAsText()
    {
        Assert.That(Run("seja s = \"\"; leia(s); escreva(s + \"!\");", "10"), Is.EqualTo(new[] { "10!" }));
    }

    [TestCase("10", "11")]
    [TestCase("-2.5", "-1.5")]
    public void InfersTypeOfInputWhenUnknown(string input, string expected)
    {
        Assert.That(Run("seja x; leia(x); escreva(x + 1);", input), Is.EqualTo(new[] { expected }));
    }

    [TestCase("seja x; leia(x); escreva(x + 1);", "abc", "tipos diferentes: texto e número")]
    [TestCase("seja x; leia(x); se (x) { }", "5", "a condição não aceita um valor do tipo número")]
    [TestCase("seja x; leia(x); escreva(-x);", "abc", "'-' não aceita um valor do tipo texto")]
    [TestCase("seja x; escreva(x);", "", "antes de receber um valor")]
    public void ReportsExecutionError(string source, string input, string message)
    {
        var error = Assert.Throws<ExecutionException>(() => Run(source, input));
        Assert.That(error!.Message, Does.Contain(message));
    }

    [Test]
    public void ReportsEndOfInput()
    {
        var error = Assert.Throws<ExecutionException>(() => Run("seja x = 0; leia(x);"));
        Assert.That(error!.Message, Does.Contain("A entrada terminou"));
    }
}
