using MiniLinguagem.Compiler;
using MiniLinguagem.Compiler.CodeGeneration;
using NUnit.Framework;

namespace MiniLinguagem.Tests;

[TestFixture]
public class CodeGeneratorTests
{
    private static string[] Generate(string source)
    {
        var result = MiniCompiler.Compile(source);
        Assert.That(result.Success, Is.True);
        return result.Code!.Select(i => i.ToString()).ToArray();
    }

    /// <summary>Exemplo do enunciado: x = a + b * c.</summary>
    [Test]
    public void TranslatesExampleOfAssignment()
    {
        var code = Generate("seja a = 1; seja b = 2; seja c = 3; seja x = a + b * c;");
        Assert.That(code, Is.EqualTo(new[] { "a = 1", "b = 2", "c = 3", "t1 = b * c", "x = a + t1" }));
    }

    [TestCase("x = 5;", new[] { "x = 5" })]
    [TestCase("x = x + 1;", new[] { "x = x + 1" })]
    [TestCase("x = (x + 1) * (x - 2);", new[] { "t1 = x + 1", "t2 = x - 2", "x = t1 * t2" })]
    [TestCase("x = 10 - 4 - 3;", new[] { "t1 = 10 - 4", "x = t1 - 3" })]
    [TestCase("x = 10 - (4 - 3);", new[] { "t1 = 4 - 3", "x = 10 - t1" })]
    [TestCase("x = -x;", new[] { "x = -x" })]
    [TestCase("x = - -x * 2;", new[] { "t1 = -x", "t2 = -t1", "x = t2 * 2" })]
    [TestCase("x = +x;", new[] { "x = x" })]
    public void TranslatesArithmetic(string assignment, string[] expected)
    {
        Assert.That(Generate("seja x = 0; " + assignment).Skip(1), Is.EqualTo(expected));
    }

    [Test]
    public void TranslatesLogicalAndRelationalOperators()
    {
        Assert.That(Generate("seja a = 1; seja b = nao (a > 0) ou a == 2 e a <= 3;"), Is.EqualTo(new[]
        {
            "a = 1", "t1 = a > 0", "t2 = nao t1", "t3 = a == 2", "t4 = a <= 3", "t5 = t3 e t4", "b = t2 ou t5"
        }));
    }

    [Test]
    public void TranslatesReadAndWrite()
    {
        Assert.That(Generate("seja x; leia(x); escreva(\"a\\n\", x + 1, verdadeiro); escreva();"), Is.EqualTo(new[]
        {
            "leia x", "t1 = x + 1", "param \"a\\n\"", "param t1", "param verdadeiro", "escreva 3", "escreva 0"
        }));
    }

    [Test]
    public void TranslatesIfWithoutElse()
    {
        Assert.That(Generate("seja x = 1; se (x > 0) { x = 2; } x = 3;"), Is.EqualTo(new[]
        {
            "x = 1", "t1 = x > 0", "ifFalse t1 goto L1", "x = 2", "L1:", "x = 3"
        }));
    }

    [Test]
    public void TranslatesIfElseChain()
    {
        const string source = "seja x = 1; se (x > 5) { x = 1; } senao se (x > 3) { x = 2; } senao { x = 3; }";
        Assert.That(Generate(source), Is.EqualTo(new[]
        {
            "x = 1", "t1 = x > 5", "ifFalse t1 goto L1", "x = 1", "goto L2",
            "L1:", "t2 = x > 3", "ifFalse t2 goto L3", "x = 2", "goto L4",
            "L3:", "x = 3", "L4:", "L2:"
        }));
    }

    [Test]
    public void RecalculatesWhileConditionOnEachRepetition()
    {
        Assert.That(Generate("seja x = 0; enquanto (x < 3) { x = x + 1; }"), Is.EqualTo(new[]
        {
            "x = 0", "L1:", "t1 = x < 3", "ifFalse t1 goto L2", "x = x + 1", "goto L1", "L2:"
        }));
    }

    [Test]
    public void DoesNotMixVariablesOfDifferentScopes()
    {
        Assert.That(Generate("seja x = 1; { seja x = x + 1; x = 5; } x = 2;"), Is.EqualTo(new[]
        {
            "x = 1", "x#2 = x + 1", "x#2 = 5", "x = 2"
        }));
    }

    [Test]
    public void TemporariesDoNotUseNamesOfTheProgram()
    {
        Assert.That(Generate("seja t1 = 1; seja x = (t1 + 1) * 2;"), Is.EqualTo(new[]
        {
            "t1 = 1", "t2 = t1 + 1", "x = t2 * 2"
        }));
    }

    [Test]
    public void DeclarationWithoutValueGeneratesNoCode()
    {
        Assert.That(Generate("seja x;"), Is.Empty);
    }

    [TestCase("seja x = 1")]
    [TestCase("x = 1;")]
    [TestCase("seja x = 1 @;")]
    public void ProgramWithErrorsGeneratesNoCode(string source)
    {
        Assert.That(MiniCompiler.Compile(source).Code is null, Is.True);
    }

    [Test]
    public void PrintsLabelsAtMargin()
    {
        var code = MiniCompiler.Compile("se (verdadeiro) { escreva(); }").Code!;
        Assert.That(CodePrinter.Lines(code), Is.EqualTo(new[]
        {
            "    ifFalse verdadeiro goto L1", "    escreva 0", "L1:"
        }));
    }
}
