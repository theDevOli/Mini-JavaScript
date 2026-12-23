using MiniLinguagem.Compiler;
using MiniLinguagem.Compiler.Diagnostics;
using MiniLinguagem.Compiler.Semantics;
using NUnit.Framework;

namespace MiniLinguagem.Tests;

/// <summary>Testes de ponta a ponta, com os arquivos da pasta exemplos.</summary>
[TestFixture]
public class MiniCompilerTests
{
    private static string ReadExample(string path)
        => File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "exemplos", path));

    [TestCase("valido.mini")]
    [TestCase("validos/escopos.mini")]
    [TestCase("validos/expressoes.mini")]
    [TestCase("validos/fatorial.mini")]
    [TestCase("validos/media.mini")]
    public void AcceptsValidExample(string example)
    {
        var result = MiniCompiler.Compile(ReadExample(example));
        Assert.That(result.Diagnostics, Is.Empty);
        Assert.That(result.Success, Is.True);
        Assert.That(result.Program!.Statements, Is.Not.Empty);
        Assert.That(result.Model!.Symbols, Is.Not.Empty);
    }

    [Test]
    public void BuildsSymbolTableOfOriginalExample()
    {
        var result = MiniCompiler.Compile(ReadExample("valido.mini"));
        Assert.That(result.Model!.Symbols.Select(s => (s.Name, s.Type, s.IsConstant)), Is.EqualTo(new[]
        {
            ("idade", DataType.Number, false),
            ("nome", DataType.Text, false),
            ("PI", DataType.Number, true),
            ("aprovado", DataType.Boolean, false),
            ("contador", DataType.Number, false)
        }));
    }

    [TestCase("invalidos/lexicos.mini", DiagnosticKind.Lexical, new[] { 2, 3, 4, 5, 6, 7, 8 })]
    [TestCase("invalidos/sintaxe.mini", DiagnosticKind.Syntactic, new[] { 2, 3, 4, 5, 6, 8, 11, 14, 15 })]
    [TestCase("invalidos/semantica.mini", DiagnosticKind.Semantic, new[] { 5, 6, 7, 8, 9, 10, 11, 12, 14, 18 })]
    public void ReportsEveryErrorOfInvalidExample(string example, DiagnosticKind kind, int[] lines)
    {
        var result = MiniCompiler.Compile(ReadExample(example));
        Assert.That(result.Success, Is.False);
        Assert.That(result.Diagnostics.Select(d => d.Kind), Is.All.EqualTo(kind));
        Assert.That(result.Diagnostics.Select(d => d.Line), Is.EqualTo(lines));
    }

    [Test]
    public void ReportsLexicalAndSyntaxErrorsTogether()
    {
        var result = MiniCompiler.Compile(ReadExample("invalido.mini"));
        Assert.That(result.Diagnostics.Select(d => (d.Kind, d.Line)), Is.EqualTo(new[]
        {
            (DiagnosticKind.Syntactic, 2), (DiagnosticKind.Lexical, 4)
        }));
    }

    /// <summary>Programas aleatórios: o compilador pode recusá-los, mas nunca quebrar.</summary>
    [Test]
    public void NeverCrashesWithRandomInput()
    {
        string[] pieces =
        [
            "seja", "variavel", "constante", "se", "senao", "enquanto", "leia", "escreva",
            "verdadeiro", "e", "ou", "nao", "x", "y", "t1", "1", "2.5", "\"a\"", "+", "-", "*", "/",
            ">", "==", "=", "(", ")", "{", "}", ";", ",", "\n", "@", "\"", "\\", "&&", "ção", "/*", "//"
        ];
        var random = new Random(2026);

        for (int i = 0; i < 20_000; i++)
        {
            string source = string.Join(' ',
                Enumerable.Range(0, random.Next(1, 40)).Select(_ => pieces[random.Next(pieces.Length)]));
            Assert.DoesNotThrow(() => MiniCompiler.Compile(source), source);
        }
    }
}
