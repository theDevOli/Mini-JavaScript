using MiniLinguagem.Compiler.Lexing;

Console.WriteLine("Mini-Linguagem em Português — Analisador Léxico");
Console.WriteLine("Digite o código-fonte e finalize com EOF (Ctrl+D no Linux/macOS).");
Console.WriteLine();

string source = Console.In.ReadToEnd();

try
{
    var lexer = new Lexer(source);
    IReadOnlyList<Token> tokens = lexer.ScanTokens();

    Console.WriteLine("TOKENS ENCONTRADOS:");
    foreach (Token token in tokens)
        Console.WriteLine(token);
}
catch (LexicalException ex)
{
    Console.Error.WriteLine(ex.Message);
    Environment.ExitCode = 1;
}
