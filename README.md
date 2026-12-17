# Mini-Linguagem em Português

Compilador acadêmico implementado em C#/.NET 10.0 A linguagem fonte é um subconjunto imperativo inspirado na estrutura do JavaScript, mas com palavras reservadas e comandos em português.

## Decisões da linguagem

| Recurso                 | Sintaxe                                  |
| ----------------------- | ---------------------------------------- |
| Variável (estilo `let`) | `seja idade = 20;`                       |
| Variável (estilo `var`) | `variavel nome = "Ana";`                 |
| Constante               | `constante PI = 3.14159;`                |
| Condicional             | `se (idade >= 18) { ... } senao { ... }` |
| Repetição               | `enquanto (contador < 10) { ... }`       |
| Entrada                 | `leia(idade);`                           |
| Saída                   | `escreva("Idade:", idade);`              |
| Booleanos               | `verdadeiro`, `falso`                    |
| Operadores lógicos      | `e`, `ou`, `nao`                         |
| Comentários             | `// ...` e `/* ... */`                   |

`seja` e `variavel` declaram variáveis mutáveis. `constante` exige inicialização e não pode receber nova atribuição; essa última regra será verificada na análise semântica, não no Scanner.

Não há declaração de funções pelo usuário, arrays, matrizes, classes, structs ou ponteiros. Não há tipos explícitos obrigatórios.

## Requisitos

.NET SDK 10.0.

## Executar

```bash
dotnet run --project src/MiniLinguagem.Compiler < exemplos/valido.mini
```

Ou executar interativamente:

```bash
dotnet run --project src/MiniLinguagem.Compiler
```

Digite o código e finalize a entrada com EOF (Ctrl+D no Linux/macOS).

## Testes

Na raiz do projeto:

```bash
dotnet test
```

Os testes NUnit verificam palavras reservadas, identificadores, números, strings, operadores, pontuação, comentários, posição dos tokens e erros léxicos.

## Estrutura

```text
MiniLinguagem/
├── docs/gramatica.md
├── exemplos/valido.mini
├── exemplos/invalido.mini
├── src/MiniLinguagem.Compiler/
│   ├── Lexing/
│   │   ├── Lexer.cs
│   │   ├── Token.cs
│   │   ├── TokenType.cs
│   │   └── LexicalException.cs
│   └── Program.cs
└── tests/MiniLinguagem.Tests/
    └── LexerTests.cs
```
