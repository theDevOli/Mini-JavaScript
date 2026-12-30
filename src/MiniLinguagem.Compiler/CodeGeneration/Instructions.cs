namespace MiniLinguagem.Compiler.CodeGeneration;

/// <summary>Lado direito de uma atribuição: um operando ou uma única operação.</summary>
public abstract record Value;

/// <summary>Variável, temporário ou literal.</summary>
public sealed record Operand(string Text) : Value
{
    public override string ToString() => Text;
}

public sealed record UnaryOperation(string Operator, Operand Operand) : Value
{
    // "nao" é uma palavra e precisa de espaço; "-" não.
    public override string ToString()
        => char.IsLetter(Operator[0]) ? $"{Operator} {Operand}" : $"{Operator}{Operand}";
}

public sealed record BinaryOperation(Operand Left, string Operator, Operand Right) : Value
{
    public override string ToString() => $"{Left} {Operator} {Right}";
}

/// <summary>Instrução do código de três endereços.</summary>
public abstract record Instruction;

/// <summary><c>x = a + b</c></summary>
public sealed record AssignInstruction(string Target, Value Value) : Instruction
{
    public override string ToString() => $"{Target} = {Value}";
}

/// <summary>Ponto do código para onde um desvio pode saltar.</summary>
public sealed record LabelInstruction(string Name) : Instruction
{
    public override string ToString() => $"{Name}:";
}

/// <summary>Desvio incondicional.</summary>
public sealed record GotoInstruction(string Label) : Instruction
{
    public override string ToString() => $"goto {Label}";
}

/// <summary>Desvia quando a condição é falsa; senão, segue para a próxima instrução.</summary>
public sealed record IfFalseInstruction(Operand Condition, string Label) : Instruction
{
    public override string ToString() => $"ifFalse {Condition} goto {Label}";
}

public sealed record ReadInstruction(string Target) : Instruction
{
    public override string ToString() => $"leia {Target}";
}

/// <summary>Passa um argumento para o próximo <c>escreva</c>.</summary>
public sealed record ParamInstruction(Operand Argument) : Instruction
{
    public override string ToString() => $"param {Argument}";
}

/// <summary>Escreve os últimos <c>ArgumentCount</c> argumentos passados com <c>param</c>.</summary>
public sealed record WriteInstruction(int ArgumentCount) : Instruction
{
    public override string ToString() => $"escreva {ArgumentCount}";
}
