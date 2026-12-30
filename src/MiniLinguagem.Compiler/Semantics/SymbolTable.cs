using MiniLinguagem.Compiler.Lexing;

namespace MiniLinguagem.Compiler.Semantics;

/// <summary>Tabela de símbolos com uma pilha de escopos; cada bloco abre um escopo.</summary>
public sealed class SymbolTable
{
    private readonly List<Dictionary<string, Symbol>> _scopes = [[]];
    private readonly List<Symbol> _all = [];
    private readonly Dictionary<string, int> _declarationsByName = [];

    /// <summary>Todos os símbolos, inclusive os de escopos já fechados.</summary>
    public IReadOnlyList<Symbol> All => _all;

    public void EnterScope() => _scopes.Add([]);

    public void ExitScope() => _scopes.RemoveAt(_scopes.Count - 1);

    public Symbol? FindInCurrentScope(string name) => _scopes[^1].GetValueOrDefault(name);

    /// <summary>Procura do escopo mais interno para o mais externo.</summary>
    public Symbol? Find(string name)
    {
        for (int i = _scopes.Count - 1; i >= 0; i--)
        {
            if (_scopes[i].TryGetValue(name, out Symbol? symbol))
                return symbol;
        }

        return null;
    }

    /// <summary>Última declaração do nome, mesmo que o escopo dela já tenha sido fechado.</summary>
    public Symbol? FindLastDeclared(string name) => _all.FindLast(s => s.Name == name);

    public Symbol Declare(Token name, bool isConstant)
    {
        int count = _declarationsByName.GetValueOrDefault(name.Lexeme) + 1;
        _declarationsByName[name.Lexeme] = count;

        string uniqueName = count == 1 ? name.Lexeme : $"{name.Lexeme}#{count}";
        var symbol = new Symbol(name, uniqueName, isConstant, _scopes.Count - 1);
        _scopes[^1].Add(name.Lexeme, symbol);
        _all.Add(symbol);
        return symbol;
    }
}
