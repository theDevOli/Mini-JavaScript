# Funcionamento do compilador

`MiniCompiler.Compile` executa as etapas em sequência. Todas registram mensagens no mesmo `DiagnosticBag`, por isso uma compilação mostra vários erros de uma vez.

Se houver erro léxico ou sintático, a análise semântica não roda, porque a árvore está incompleta.

## 1. Análise léxica (`Lexing/`)

O `Lexer` lê um caractere por vez e agrupa os caracteres em tokens. `seja x = 10;` vira `Seja`, `Identifier`, `Equal`, `Number`, `Semicolon`. Espaços e comentários são descartados, e cada token guarda linha e coluna.

Ao encontrar um erro, o `Lexer` o registra e continua com o token mais provável. Por exemplo, `senão` gera um erro e segue como `senao`.

## 2. Análise sintática (`Parsing/` e `Ast/`)

O `Parser` é **descendente recursivo**: cada regra da gramática é um método (`ParseIf`, `ParseWhile`, `ParseDeclaration`...).

A precedência vem da ordem das chamadas. `ParseOr` chama `ParseAnd`, que chama `ParseEquality`, e assim por diante até `ParsePrimary`. Quem está mais fundo é agrupado primeiro, então `2 + 3 * 4` vira:

```text
Binário +
├── Número 2
└── Binário *
    ├── Número 3
    └── Número 4
```

**Recuperação de erros:** se só faltou um `;` ou `)`, o `Parser` registra o erro e continua como se ele estivesse lá. Nos outros casos, avança até o início do próximo comando (modo pânico).

**Mensagens:** o erro aponta para onde está o engano, não para onde o `Parser` percebeu. Um `;` esquecido ou uma expressão incompleta no fim da linha são indicados nessa linha, e não na seguinte. Enganos comuns têm mensagem própria:

| Código             | Mensagem                                                             |
| ------------------ | -------------------------------------------------------------------- |
| `seja x = 10`      | Faltou ';' no fim da declaração.                                     |
| `constante X;`     | A constante 'X' precisa receber um valor na declaração.              |
| `seja se = 1;`     | 'se' é uma palavra reservada e não pode ser usada como nome.         |
| `se (x = 1) { }`   | '=' atribui um valor. Para comparar, use '=='.                       |
| `for (...) { }`    | 'for' não é um comando da linguagem.                                 |

**Proteção:** há limites de 200 níveis de aninhamento e 1000 operadores por expressão, para que uma entrada absurda gere uma mensagem, não um estouro de pilha.

## 3. Análise semântica (`Semantics/`)

O `SemanticAnalyzer` percorre a AST com o padrão **Visitor**. Visitar uma expressão devolve o seu tipo: em `1 + "a"`, os lados devolvem número e texto, e o `+` acusa o erro.

A `SymbolTable` é uma **pilha de escopos**. Um bloco `{ }` empilha um escopo e o desempilha no fim; a busca vai do escopo mais interno para o mais externo.

Como a linguagem não tem tipos explícitos, o tipo da variável é **inferido** do primeiro valor. A tabela completa de regras está em [gramatica.md](gramatica.md#7-regras-semânticas).

**Escopo:** um nome não encontrado gera erro. Se a variável existe, mas em um bloco já fechado ou mais abaixo no programa, a mensagem diz em que linha ela foi declarada.

**Variáveis sem valor:** o analisador guarda o conjunto de variáveis que **com certeza** já receberam valor. Depois de um `se`, ficam só as atribuídas nos dois ramos; depois de um `enquanto`, as que já tinham valor antes dele, porque o corpo pode não executar. Usar uma variável fora desse conjunto gera um aviso:

```javascript
seja x;
se (condicao) { x = 1; }
escreva(x);   // aviso: 'x' pode estar sendo usada antes de receber um valor
```

**Sem erros em cascata:** uma expressão com erro recebe o tipo indefinido, aceito em qualquer operação. Assim, um engano não provoca outros erros falsos no resto do comando.

## 4. Geração de código intermediário (`CodeGeneration/`)

O `CodeGenerator` percorre a AST com o mesmo padrão **Visitor** e produz **código de três endereços**: uma lista linear em que cada instrução faz no máximo uma operação. Ele só roda se não houver erros; avisos não o impedem.

| Instrução             | Significado                                         |
| --------------------- | --------------------------------------------------- |
| `x = y`               | cópia                                               |
| `x = y op z`          | operação binária                                    |
| `x = -y`, `x = nao y` | operação unária                                     |
| `L1:`                 | rótulo                                              |
| `goto L1`             | desvio incondicional                                |
| `ifFalse x goto L1`   | desvia se `x` for falso                             |
| `leia x`              | entrada                                             |
| `param x`             | passa um argumento para o próximo `escreva`         |
| `escreva n`           | escreve os últimos `n` argumentos                   |

**Expressões:** visitar uma expressão gera primeiro o código das partes e devolve a última operação, sem destino. Se ela está dentro de outra expressão, vai para um temporário (`t1`, `t2`...); se é o valor de uma atribuição, vai direto para a variável. Por isso `x = a + b * c` usa um temporário só.

**Controle de fluxo:** `se` e `enquanto` viram rótulos e desvios.

```text
enquanto (x < 3) {          L1:
    x = x + 1;                  t1 = x < 3
}                               ifFalse t1 goto L2
                                x = x + 1
                                goto L1
                            L2:
```

**Nomes:** blocos deixam de existir nesta etapa. Uma segunda variável `x`, de outro escopo, aparece como `x#2`, o nome único dado pela tabela de símbolos. Os temporários pulam nomes já usados no programa, como uma variável chamada `t1`.

**`e` e `ou`:** os dois lados são sempre calculados. Como as expressões da linguagem não têm efeitos colaterais, o resultado é o mesmo de uma avaliação em curto-circuito, exceto se o lado direito causar um erro de execução.

## 5. Execução (`Execution/`), opcional

Com `--executar`, o `Interpreter` executa o código de três endereços. Ele não faz parte do escopo obrigatório: serve para demonstrar que o código gerado está correto.

Ele guarda a posição da próxima instrução e uma memória com o valor de cada variável e temporário. `goto` e `ifFalse` só mudam essa posição para a do rótulo.

- `leia` converte o que foi digitado para o tipo da variável e pede de novo se não servir. Se o tipo é indefinido, usa o que o valor parecer.
- `escreva` separa os argumentos com um espaço, como o `console.log`.
- Dividir por zero resulta em `infinito`, como no JavaScript (`0 / 0` resulta em `indefinido`).
- Um erro que só aparece com o valor digitado, como somar um texto a um número, interrompe a execução com uma mensagem.

## 6. Testes

Há um arquivo de testes por etapa e `MiniCompilerTests` para o conjunto. Os programas de `exemplos` também são testados: os válidos precisam ser aceitos e os inválidos precisam ter cada erro apontado na linha certa. Outro teste compila 20 mil programas aleatórios para garantir que o compilador nunca quebra.
