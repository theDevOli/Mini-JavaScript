namespace MiniLinguagem.Compiler.Semantics;

public enum DataType
{
    /// <summary>Tipo ainda não inferido ou resultado de uma expressão com erro.</summary>
    Unknown,
    Number,
    Text,
    Boolean
}

public static class DataTypeExtensions
{
    public static string ToPortuguese(this DataType type) => type switch
    {
        DataType.Number => "número",
        DataType.Text => "texto",
        DataType.Boolean => "booleano",
        _ => "indefinido"
    };

    /// <summary>Um tipo desconhecido é aceito em qualquer lugar, para não gerar falsos erros.</summary>
    public static bool Accepts(this DataType expected, DataType actual)
        => expected == actual || expected == DataType.Unknown || actual == DataType.Unknown;
}
