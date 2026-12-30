using System.Text;
using MiniLinguagem.Compiler;
using MiniLinguagem.Compiler.Ast;
using MiniLinguagem.Compiler.CodeGeneration;
using MiniLinguagem.Compiler.Diagnostics;
using MiniLinguagem.Compiler.Lexing;
using MiniLinguagem.Compiler.Semantics;

const int CompilationFailed = 1;
const int InvalidUsage = 2;
const string Usage = """
    Uso: MiniLinguagem.Compiler [arquivo.mini] [opções]

    Sem arquivo, o código é lido da entrada padrão.
    Sem opções, todas as etapas são mostradas.

      --tokens     tokens do analisador léxico
      --ast        árvore sintática abstrata
      --simbolos   tabela de símbolos
      --codigo     código de três endereços
      --ajuda      mostra esta mensagem
    """;

string[] stages = ["--tokens", "--ast", "--simbolos", "--codigo"];
Console.OutputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

if (args.Contains("--ajuda"))
{
    Console.WriteLine(Usage);
    return 0;
}

string[] options = args.Where(a => a.StartsWith("--")).ToArray();
string[] files = args.Except(options).ToArray();

if (options.Except(stages).FirstOrDefault() is { } unknown)
    return Fail($"Opção desconhecida: '{unknown}'.\n\n{Usage}");
if (files.Length > 1)
    return Fail($"Informe apenas um arquivo.\n\n{Usage}");

string source;
try
{
    source = files.Length == 1 ? File.ReadAllText(files[0]) : ReadStandardInput();
}
catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
{
    return Fail($"Não foi possível ler o arquivo '{files.FirstOrDefault()}': {ex.Message}");
}

CompilationResult result = MiniCompiler.Compile(source);

if (Shows("--tokens"))
    PrintSection("TOKENS", result.Tokens);
if (Shows("--ast") && result.Program is not null)
    PrintSection("ÁRVORE SINTÁTICA ABSTRATA", [AstPrinter.Print(result.Program).TrimEnd()]);
if (Shows("--simbolos") && result.Model is not null)
    PrintSection("TABELA DE SÍMBOLOS", result.Model.Symbols);
if (Shows("--codigo") && result.Code is not null)
    PrintSection("CÓDIGO DE TRÊS ENDEREÇOS", CodePrinter.Lines(result.Code));

foreach (Diagnostic diagnostic in result.Diagnostics)
    Console.Error.WriteLine(diagnostic);

int errorCount = result.Diagnostics.Count(d => d.IsError);
Console.Error.WriteLine(result.Success
    ? "Compilação concluída sem erros."
    : $"Compilação interrompida: {errorCount} erro(s) encontrado(s).");
return result.Success ? 0 : CompilationFailed;

bool Shows(string stage) => options.Length == 0 || options.Contains(stage);

static void PrintSection(string title, IEnumerable<object> lines)
{
    Console.WriteLine($"=== {title} ===");
    foreach (object line in lines)
        Console.WriteLine(line);
    Console.WriteLine();
}

static string ReadStandardInput()
{
    if (Console.IsInputRedirected)
    {
        using var reader = new StreamReader(Console.OpenStandardInput(), Encoding.UTF8);
        return reader.ReadToEnd();
    }

    Console.WriteLine("Digite o código-fonte e finalize com Ctrl+Z e Enter (Windows) ou Ctrl+D (Linux/macOS).");
    return Console.In.ReadToEnd();
}

static int Fail(string message)
{
    Console.Error.WriteLine(message);
    return InvalidUsage;
}
