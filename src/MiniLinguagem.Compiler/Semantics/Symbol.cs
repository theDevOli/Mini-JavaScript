using MiniLinguagem.Compiler.Lexing;

namespace MiniLinguagem.Compiler.Semantics;

/// <summary>Variável ou constante declarada no programa.</summary>
public sealed class Symbol(Token declaration, string uniqueName, bool isConstant, int scopeLevel)
{
    public string Name { get; } = declaration.Lexeme;

    /// <summary>
    /// Nome sem ambiguidade na tabela de símbolos: uma segunda variável <c>x</c>,
    /// de outro escopo, vira <c>x#2</c>.
    /// </summary>
    public string UniqueName { get; } = uniqueName;

    public bool IsConstant { get; } = isConstant;
    public int ScopeLevel { get; } = scopeLevel;
    public int Line { get; } = declaration.Line;
    public DataType Type { get; private set; } = DataType.Unknown;
    public bool HasValue { get; private set; }

    /// <summary>Registra uma atribuição; o primeiro tipo conhecido passa a ser o da variável.</summary>
    public void Assign(DataType type)
    {
        HasValue = true;
        if (Type == DataType.Unknown)
            Type = type;
    }

    public override string ToString()
        => $"{UniqueName,-15} {(IsConstant ? "constante" : "variável"),-10} {Type.ToPortuguese(),-11} escopo {ScopeLevel}, linha {Line}";
}
