# Mini-Linguagem em Português

Compilador acadêmico implementado em C#/.NET 10.0. A linguagem fonte é um subconjunto imperativo inspirado na estrutura do JavaScript, mas com palavras reservadas e comandos em português.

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

`seja` e `variavel` declaram variáveis mutáveis. `constante` exige inicialização e não pode receber nova atribuição; essa última regra é verificada na análise semântica, não no Scanner.

Não há declaração de funções pelo usuário, arrays, matrizes, classes, structs ou ponteiros. Não há tipos explícitos obrigatórios.

## Etapas do compilador

```text
código-fonte → Lexer → tokens → Parser → AST → SemanticAnalyzer → CodeGenerator → código de três endereços
```

Por exemplo, `x = a + b * c;` se torna:

```text
t1 = b * c
x = a + t1
```

- Gramática EBNF, precedência e regras semânticas: [docs/gramatica.md](docs/gramatica.md)
- Funcionamento de cada etapa: [docs/arquitetura.md](docs/arquitetura.md)

## Requisitos

.NET SDK 10.0.

## Executar

```bash
dotnet run --project src/MiniLinguagem.Compiler -- exemplos/valido.mini
```

Sem opções, o programa mostra tokens, AST, tabela de símbolos e código intermediário. Para ver só algumas etapas:

```bash
dotnet run --project src/MiniLinguagem.Compiler -- exemplos/valido.mini --ast --simbolos
```

| Opção        | Mostra                                 |
| ------------ | -------------------------------------- |
| `--tokens`   | tokens do analisador léxico            |
| `--ast`      | árvore sintática abstrata              |
| `--simbolos` | tabela de símbolos com tipos e escopos |
| `--codigo`   | código de três endereços               |
| `--executar` | executa o programa, pedindo os valores de `leia` |
| `--ajuda`    | instruções de uso                      |

Sem arquivo, o código é lido do teclado; finalize com Ctrl+Z e Enter (Windows) ou Ctrl+D (Linux/macOS).

Sem `--executar`, o compilador só verifica e traduz o programa. Para executá-lo:

```bash
dotnet run --project src/MiniLinguagem.Compiler -- exemplos/validos/fatorial.mini --executar
```

Os erros são mostrados todos de uma vez, com linha e coluna:

```text
Erro sintático na linha 2, coluna 16: Faltou ';' no fim da declaração.
Erro semântico na linha 5, coluna 15: Tipos incompatíveis: '+' exige dois números ou dois textos, mas recebeu número e texto.
```

O código de saída é `0` em caso de sucesso, `1` se houver erros no programa `2` se os argumentos forem inválidos e `3` se houver erro durante a execução.

## Testes

Na raiz do projeto:

```bash
dotnet test
```

Os testes NUnit cobrem casos de sucesso e de falha de cada etapa, além dos programas da pasta `exemplos`.

## Estrutura

```text
MiniLinguagem/
├── docs/
│   ├── gramatica.md
│   └── arquitetura.md
├── exemplos/
│   ├── valido.mini, invalido.mini
│   ├── validos/                  programas corretos
│   └── invalidos/                erros léxicos, sintáticos e semânticos
├── src/MiniLinguagem.Compiler/
│   ├── Lexing/                   caracteres → tokens
│   ├── Parsing/                  tokens → AST
│   ├── Ast/                      nós da árvore e impressão
│   ├── Semantics/                tipos, escopos e tabela de símbolos
│   ├── CodeGeneration/           AST → código de três endereços
│   ├── Execution/                executa o código de três endereços
│   ├── Diagnostics/              mensagens de erro e avisos
│   ├── MiniCompiler.cs           encadeia as etapas
│   └── Program.cs                linha de comando
└── tests/MiniLinguagem.Tests/    testes de cada etapa
```
