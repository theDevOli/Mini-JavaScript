using System.Globalization;
using System.Text;
using MiniLinguagem.Compiler.CodeGeneration;
using MiniLinguagem.Compiler.Semantics;

namespace MiniLinguagem.Compiler.Execution;

/// <summary>
/// Executa o código de três endereços, uma instrução por vez.
/// Os valores são guardados como <c>double</c>, <c>string</c> ou <c>bool</c>.
/// </summary>
public sealed class Interpreter
{
    private readonly IReadOnlyList<Instruction> _code;
    private readonly TextReader _input;
    private readonly TextWriter _output;
    private readonly Dictionary<string, DataType> _types;
    private readonly Dictionary<string, int> _labels = [];
    private readonly Dictionary<string, object> _memory = [];
    private readonly List<object> _parameters = [];
    private int _next;

    public Interpreter(IReadOnlyList<Instruction> code, SemanticModel model, TextReader input, TextWriter output)
    {
        _code = code ?? throw new ArgumentNullException(nameof(code));
        _input = input ?? throw new ArgumentNullException(nameof(input));
        _output = output ?? throw new ArgumentNullException(nameof(output));
        _types = model.Symbols.ToDictionary(s => s.UniqueName, s => s.Type);

        for (int i = 0; i < code.Count; i++)
        {
            if (code[i] is LabelInstruction label)
                _labels[label.Name] = i;
        }
    }

    public void Run()
    {
        _next = 0;
        while (_next < _code.Count)
            Execute(_code[_next++]);
    }

    private void Execute(Instruction instruction)
    {
        switch (instruction)
        {
            case AssignInstruction assign:
                _memory[assign.Target] = Evaluate(assign.Value);
                break;
            case GotoInstruction jump:
                _next = _labels[jump.Label];
                break;
            case IfFalseInstruction jump:
                if (!Expect<bool>(ValueOf(jump.Condition), "a condição"))
                    _next = _labels[jump.Label];
                break;
            case ReadInstruction read:
                _memory[read.Target] = Read(read.Target);
                break;
            case ParamInstruction param:
                _parameters.Add(ValueOf(param.Argument));
                break;
            case WriteInstruction:
                _output.WriteLine(string.Join(' ', _parameters.Select(Format)));
                _parameters.Clear();
                break;
            case LabelInstruction:
                break; // só marca uma posição
            default:
                throw new InvalidOperationException($"Instrução desconhecida: {instruction}.");
        }
    }

    // ----- Operações -----

    private object Evaluate(Value value) => value switch
    {
        Operand operand => ValueOf(operand),
        UnaryOperation unary => Apply(unary.Operator, ValueOf(unary.Operand)),
        BinaryOperation binary => Apply(ValueOf(binary.Left), binary.Operator, ValueOf(binary.Right)),
        _ => throw new InvalidOperationException($"Valor desconhecido: {value}.")
    };

    private static object Apply(string op, object value)
        => op == "nao" ? !Expect<bool>(value, $"'{op}'") : -Expect<double>(value, $"'{op}'");

    private static object Apply(object left, string op, object right)
    {
        // O tipo de um valor lido do teclado pode só ser conhecido agora.
        if (left.GetType() != right.GetType())
            throw new ExecutionException($"'{op}' recebeu valores de tipos diferentes: "
                + $"{TypeName(left)} e {TypeName(right)}.");

        switch (op)
        {
            case "==": return AreEqual(left, right);
            case "!=": return !AreEqual(left, right);
            case "+" when left is string text: return text + (string)right;
            case "e": return Expect<bool>(left, "'e'") & (bool)right;
            case "ou": return Expect<bool>(left, "'ou'") | (bool)right;
        }

        double a = Expect<double>(left, $"'{op}'");
        double b = (double)right;
        return op switch
        {
            "+" => a + b,
            "-" => a - b,
            "*" => a * b,
            "/" => a / b, // como no JavaScript, dividir por zero resulta em infinito
            ">" => a > b,
            "<" => a < b,
            ">=" => a >= b,
            "<=" => a <= b,
            _ => throw new InvalidOperationException($"Operador desconhecido: {op}.")
        };
    }

    private static bool AreEqual(object left, object right)
        => left is double number ? number == (double)right : left.Equals(right);

    private static T Expect<T>(object value, string user)
        => value is T typed
            ? typed
            : throw new ExecutionException($"{user} não aceita um valor do tipo {TypeName(value)}.");

    // ----- Operandos -----

    /// <summary>O operando é um literal, escrito como no código-fonte, ou o nome de uma variável.</summary>
    private object ValueOf(Operand operand)
    {
        string text = operand.Text;
        if (text[0] == '"')
            return Unquote(text);
        if (char.IsDigit(text[0]))
            return double.Parse(text, CultureInfo.InvariantCulture);
        if (text is "verdadeiro" or "falso")
            return text == "verdadeiro";

        return _memory.TryGetValue(text, out object? value)
            ? value
            : throw new ExecutionException($"'{text}' foi usada antes de receber um valor.");
    }

    /// <summary>Remove as aspas e troca as sequências de escape pelos caracteres delas.</summary>
    private static string Unquote(string text)
    {
        var result = new StringBuilder();
        for (int i = 1; i < text.Length - 1; i++)
        {
            char c = text[i];
            if (c == '\\')
            {
                c = text[++i] switch
                {
                    'n' => '\n',
                    't' => '\t',
                    var other => other
                };
            }

            result.Append(c);
        }

        return result.ToString();
    }

    // ----- Entrada e saída -----

    private object Read(string variable)
    {
        DataType type = _types[variable];

        while (true)
        {
            string line = _input.ReadLine()
                ?? throw new ExecutionException($"A entrada terminou antes de 'leia' receber o valor de '{variable}'.");
            if (Parse(line, type) is { } value)
                return value;

            _output.WriteLine($"Valor inválido: '{line}'. Digite um valor do tipo {type.ToPortuguese()}.");
        }
    }

    /// <summary>
    /// Converte a linha para o tipo da variável. Se o tipo é indefinido, usa o que a linha parecer.
    /// Devolve <c>null</c> se a linha não serve.
    /// </summary>
    private static object? Parse(string line, DataType type)
    {
        string text = line.Trim();

        if (type is DataType.Number or DataType.Unknown
            && double.TryParse(text.Replace(',', '.'),
                NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out double number)
            && double.IsFinite(number))
            return number;

        if (type is DataType.Boolean or DataType.Unknown && text is ("verdadeiro" or "falso"))
            return text == "verdadeiro";

        return type is DataType.Text or DataType.Unknown ? line : null;
    }

    private static string Format(object value) => value switch
    {
        bool boolean => boolean ? "verdadeiro" : "falso",
        double number => Format(number),
        _ => (string)value
    };

    private static string Format(double number)
    {
        if (double.IsNaN(number))
            return "indefinido";
        if (double.IsInfinity(number))
            return number > 0 ? "infinito" : "-infinito";

        // Inteiros grandes, como um fatorial, aparecem por extenso; somar 0 evita escrever "-0".
        bool isInteger = number == Math.Truncate(number) && Math.Abs(number) < 1e21;
        return (number + 0.0).ToString(isInteger ? "F0" : "R", CultureInfo.InvariantCulture);
    }

    private static string TypeName(object value) => value switch
    {
        double => DataType.Number.ToPortuguese(),
        bool => DataType.Boolean.ToPortuguese(),
        _ => DataType.Text.ToPortuguese()
    };
}
