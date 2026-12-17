namespace MiniLinguagem.Compiler.Lexing;

public enum TokenType
{
    // Palavras reservadas
    Seja,
    Variavel,
    Constante,
    Se,
    Senao,
    Enquanto,
    Leia,
    Escreva,
    Verdadeiro,
    Falso,

    // Operadores lógicos escritos como palavras
    E,
    Ou,
    Nao,

    // Elementos léxicos
    Identifier,
    Number,
    String,

    // Operadores aritméticos
    Plus,
    Minus,
    Star,
    Slash,

    // Operadores relacionais e igualdade
    Greater,
    Less,
    GreaterEqual,
    LessEqual,
    EqualEqual,
    BangEqual,


    // Atribuição
    Equal,

    // Pontuação e delimitadores
    LeftParen,
    RightParen,
    LeftBrace,
    RightBrace,
    Semicolon,
    Comma,

    EndOfFile
}
