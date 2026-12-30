namespace MiniLinguagem.Compiler.CodeGeneration;

/// <summary>Escreve o código intermediário com uma instrução por linha e os rótulos na margem.</summary>
public static class CodePrinter
{
    public static IEnumerable<string> Lines(IEnumerable<Instruction> code)
        => code.Select(i => i is LabelInstruction ? i.ToString() : $"    {i}");
}
