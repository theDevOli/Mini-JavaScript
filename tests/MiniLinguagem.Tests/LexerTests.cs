using MiniLinguagem.Compiler.Lexing;
using MiniLinguagem.Compiler.Diagnostics;
using NUnit.Framework;

namespace MiniLinguagem.Tests;

[TestFixture]
public class LexerTests
{
    private static IReadOnlyList<Token> Scan(string source)
        => new Lexer(source).ScanTokens();

    [Test]
    public void RecognizesPortugueseReservedWords()
    {
        var tokens = Scan("seja variavel constante se senao enquanto leia escreva verdadeiro falso e ou nao");
        Assert.That(tokens.Select(t => t.Type), Is.EqualTo(new[]
        {
            TokenType.Seja, TokenType.Variavel, TokenType.Constante,
            TokenType.Se, TokenType.Senao, TokenType.Enquanto,
            TokenType.Leia, TokenType.Escreva, TokenType.Verdadeiro,
            TokenType.Falso, TokenType.E, TokenType.Ou, TokenType.Nao,
            TokenType.EndOfFile
        }));
    }

    [Test]
    public void RecognizesIdentifierWithoutConfusingItWithKeyword()
    {
        var tokens = Scan("seja sejaId nome_2");
        Assert.That(tokens[0].Type, Is.EqualTo(TokenType.Seja));
        Assert.That(tokens[1].Type, Is.EqualTo(TokenType.Identifier));
        Assert.That(tokens[1].Lexeme, Is.EqualTo("sejaId"));
        Assert.That(tokens[2].Lexeme, Is.EqualTo("nome_2"));
    }

    [Test]
    public void RecognizesIntegerAndDecimalNumbers()
    {
        var tokens = Scan("123 45.67");
        Assert.That(tokens[0].Type, Is.EqualTo(TokenType.Number));
        Assert.That(tokens[0].Lexeme, Is.EqualTo("123"));
        Assert.That(tokens[1].Type, Is.EqualTo(TokenType.Number));
        Assert.That(tokens[1].Lexeme, Is.EqualTo("45.67"));
    }

    [Test]
    public void RecognizesStringAndDecodesEscapes()
    {
        var tokens = Scan("\"Oi\\n\\\"mundo\\\"\"");
        Assert.That(tokens[0].Type, Is.EqualTo(TokenType.String));
        Assert.That(tokens[0].Lexeme, Is.EqualTo("Oi\n\"mundo\""));
    }

    [Test]
    public void RecognizesArithmeticAndRelationalOperators()
    {
        var tokens = Scan("+ - * / = == != > >= < <=");
        Assert.That(tokens.Select(t => t.Type), Is.EqualTo(new[]
        {
            TokenType.Plus, TokenType.Minus, TokenType.Star, TokenType.Slash,
            TokenType.Equal, TokenType.EqualEqual, TokenType.BangEqual,
            TokenType.Greater, TokenType.GreaterEqual, TokenType.Less,
            TokenType.LessEqual, TokenType.EndOfFile
        }));
    }

    [Test]
    public void RecognizesPunctuation()
    {
        var tokens = Scan("( ) { } ; ,");
        Assert.That(tokens.Select(t => t.Type), Is.EqualTo(new[]
        {
            TokenType.LeftParen, TokenType.RightParen,
            TokenType.LeftBrace, TokenType.RightBrace,
            TokenType.Semicolon, TokenType.Comma, TokenType.EndOfFile
        }));
    }

    [Test]
    public void IgnoresLineAndBlockComments()
    {
        var tokens = Scan("seja x = 1; // comentário\n/* bloco\ncomentário */ escreva(x);");
        Assert.That(tokens.Select(t => t.Type), Is.EqualTo(new[]
        {
            TokenType.Seja, TokenType.Identifier, TokenType.Equal,
            TokenType.Number, TokenType.Semicolon, TokenType.Escreva,
            TokenType.LeftParen, TokenType.Identifier, TokenType.RightParen,
            TokenType.Semicolon, TokenType.EndOfFile
        }));
    }

    [Test]
    public void TracksLineAndColumn()
    {
        var tokens = Scan("seja x;\n  escreva(x);");
        Assert.That(tokens[0].Line, Is.EqualTo(1));
        Assert.That(tokens[0].Column, Is.EqualTo(1));
        Assert.That(tokens[3].Line, Is.EqualTo(2));
        Assert.That(tokens[3].Column, Is.EqualTo(3));
    }

    [Test]
    public void AlwaysAddsEndOfFileToken()
    {
        var tokens = Scan("");
        Assert.That(tokens, Has.Count.EqualTo(1));
        Assert.That(tokens[0].Type, Is.EqualTo(TokenType.EndOfFile));
    }

    [TestCase("@")]
    [TestCase("&")]
    [TestCase("|")]
    [TestCase("!")]
    public void RejectsUnsupportedCharactersOrOperators(string source)
    {
        Assert.Throws<LexicalException>(() => Scan(source));
    }

    [Test]
    public void RejectsUnterminatedString()
    {
        var error = Assert.Throws<LexicalException>(() => Scan("\"texto"));
        Assert.That(error!.Message, Does.Contain("Texto não terminado"));
    }

    [Test]
    public void RejectsUnterminatedBlockComment()
    {
        var error = Assert.Throws<LexicalException>(() => Scan("/* comentário"));
        Assert.That(error!.Message, Does.Contain("Comentário de bloco não terminado"));
    }

    [Test]
    public void RejectsInvalidStringEscape()
    {
        Assert.Throws<LexicalException>(() => Scan("\"\\q\""));
    }

    [Test]
    public void RejectsNewLineInsideString()
    {
        Assert.Throws<LexicalException>(() => Scan("\"linha 1\nlinha 2\""));
    }

    [TestCase("2nome", "não podem começar com número")]
    [TestCase("opção", "Identificador inválido: 'opção'")]
    [TestCase("senão", "A palavra reservada é 'senao'")]
    public void RejectsInvalidWords(string source, string message)
    {
        var error = Assert.Throws<LexicalException>(() => Scan(source));
        Assert.That(error!.Message, Does.Contain(message));
    }

    [Test]
    public void WithDiagnosticsReportsAllErrorsAndKeepsScanning()
    {
        var diagnostics = new DiagnosticBag();
        var tokens = new Lexer("@ a && b\n\"x\\q\" \"aberta\nnão fim", diagnostics).ScanTokens();

        Assert.That(diagnostics.InSourceOrder().Select(d => d.Line), Is.EqualTo(new[] { 1, 1, 2, 2, 3 }));
        Assert.That(tokens.Select(t => t.Type), Is.EqualTo(new[]
        {
            TokenType.Identifier, TokenType.E, TokenType.Identifier,
            TokenType.String, TokenType.String,
            TokenType.Nao, TokenType.Identifier, TokenType.EndOfFile
        }));
    }
}
