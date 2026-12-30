using MiniLinguagem.Compiler.Ast;
using MiniLinguagem.Compiler.CodeGeneration;
using MiniLinguagem.Compiler.Diagnostics;
using MiniLinguagem.Compiler.Lexing;
using MiniLinguagem.Compiler.Parsing;
using MiniLinguagem.Compiler.Semantics;

namespace MiniLinguagem.Compiler;

/// <summary>
/// Resultado de uma compilação. As etapas que não chegaram a rodar ficam <c>null</c>.
/// </summary>
public sealed record CompilationResult(
    IReadOnlyList<Token> Tokens,
    ProgramNode? Program,
    SemanticModel? Model,
    IReadOnlyList<Instruction>? Code,
    IReadOnlyList<Diagnostic> Diagnostics)
{
    public bool Success => !Diagnostics.Any(d => d.IsError);
}

/// <summary>Encadeia as etapas: léxica, sintática, semântica e geração de código.</summary>
public static class MiniCompiler
{
    public static CompilationResult Compile(string source)
    {
        var diagnostics = new DiagnosticBag();
        IReadOnlyList<Token> tokens = new Lexer(source, diagnostics).ScanTokens();
        ProgramNode program = new Parser(tokens, diagnostics).Parse();

        // Com erro léxico ou sintático a AST está incompleta; analisá-la geraria erros falsos.
        if (diagnostics.HasErrors)
            return new CompilationResult(tokens, null, null, null, diagnostics.InSourceOrder());

        SemanticModel model = new SemanticAnalyzer(diagnostics).Analyze(program);
        IReadOnlyList<Instruction>? code = diagnostics.HasErrors
            ? null
            : new CodeGenerator(model).Generate(program);
        return new CompilationResult(tokens, program, model, code, diagnostics.InSourceOrder());
    }
}
