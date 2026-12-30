# Entrega 1 — Gramática da Mini-Linguagem em Português

**Linguagem fonte:** Mini-JavaScript em português (Mini-Linguagem)  
**Linguagem de implementação:** C#  
**Integrantes:** Daniel, Carla e Jardiene

## 1. Objetivo

Definir formalmente um subconjunto imperativo inspirado na estrutura sintática do JavaScript, utilizando palavras reservadas e comandos em português. A linguagem permite declarar variáveis e constantes, atribuir valores, realizar operações, ler e exibir dados, tomar decisões e repetir comandos.

A linguagem não exige declaração explícita de tipos. Os tipos básicos reconhecidos são número, texto e booleano. A inferência e a compatibilidade de tipos serão verificadas na análise semântica.

## 2. Decisões léxicas e sintáticas

- Variáveis podem ser declaradas com `seja` ou `variavel`.
- Constantes são declaradas com `constante` e precisam receber um valor na declaração.
- `seja` e `variavel` representam variáveis mutáveis; `constante` representa um identificador que não poderá receber nova atribuição.
- Condicionais usam `se` e `senao`.
- Repetições usam `enquanto`.
- Entrada e saída usam `leia(...)` e `escreva(...)`.
- Valores booleanos são `verdadeiro` e `falso`.
- Operadores lógicos são as palavras `e`, `ou` e `nao`.
- Operadores aritméticos e relacionais usam símbolos convencionais.
- Identificadores começam com letra sem acento ou `_`, seguidos de letras, números ou `_`.
- Strings são delimitadas por aspas duplas.
- Comandos simples terminam obrigatoriamente em `;`.
- Blocos são delimitados por `{` e `}`.
- Comentários de linha usam `//`; comentários de bloco usam `/*` e `*/`.

## 3. Gramática EBNF

Terminais aparecem entre aspas. `{ x }` significa zero ou mais repetições, `[ x ]` opcional, `|` alternativa, `,` sequência e `? ... ?` uma descrição em texto.

```ebnf
programa              = { comando } ;

comando               = declaracao_variavel
                      | declaracao_constante
                      | atribuicao
                      | entrada
                      | saida
                      | condicional
                      | repeticao
                      | bloco ;

declaracao_variavel   = ("seja" | "variavel"),
                        identificador,
                        [ "=", expressao ],
                        ";" ;

declaracao_constante  = "constante",
                        identificador,
                        "=",
                        expressao,
                        ";" ;

atribuicao            = identificador, "=", expressao, ";" ;

entrada               = "leia", "(", identificador, ")", ";" ;

saida                 = "escreva", "(", [ lista_argumentos ], ")", ";" ;

lista_argumentos      = expressao, { ",", expressao } ;

condicional           = "se", "(", expressao, ")", bloco,
                        [ "senao", ( bloco | condicional ) ] ;

repeticao             = "enquanto", "(", expressao, ")", bloco ;

bloco                 = "{", { comando }, "}" ;

expressao             = expressao_ou ;

expressao_ou          = expressao_e, { "ou", expressao_e } ;

expressao_e           = expressao_igualdade, { "e", expressao_igualdade } ;

expressao_igualdade   = expressao_relacional,
                        { ( "==" | "!=" ), expressao_relacional } ;

expressao_relacional  = expressao_aditiva,
                        { ( ">" | "<" | ">=" | "<=" ), expressao_aditiva } ;

expressao_aditiva     = expressao_multiplicativa,
                        { ( "+" | "-" ), expressao_multiplicativa } ;

expressao_multiplicativa
                      = expressao_unaria,
                        { ( "*" | "/" ), expressao_unaria } ;

expressao_unaria      = ( "nao" | "-" | "+" ), expressao_unaria
                      | primario ;

primario              = numero
                      | string
                      | "verdadeiro"
                      | "falso"
                      | identificador
                      | "(", expressao, ")" ;

identificador         = letra_ou_sublinhado,
                        { letra_ou_sublinhado | digito } ;

numero                = digito, { digito },
                        [ ".", digito, { digito } ] ;

string                = '"', { caractere_string | sequencia_escape }, '"' ;

caractere_string      = ? qualquer caractere, exceto '"', "\" e quebra de linha ? ;

sequencia_escape      = "\\", ( "\\" | '"' | "n" | "t" ) ;

letra_ou_sublinhado   = letra | "_" ;
letra                 = "A"…"Z" | "a"…"z" ;
digito                = "0"…"9" ;

(* Ignorados pelo Scanner, assim como espaços e quebras de linha *)
comentario_linha      = "//", { ? qualquer caractere, exceto quebra de linha ? } ;
comentario_bloco      = "/*", { ? qualquer sequência sem "*/" ? }, "*/" ;
```

## 4. Precedência e associatividade

Da maior para a menor precedência:

| Nível | Operadores                    | Associatividade |
| ----- | ----------------------------- | --------------- |
| 1     | `nao`, unário `-`, unário `+` | Direita         |
| 2     | `*`, `/`                      | Esquerda        |
| 3     | `+`, `-`                      | Esquerda        |
| 4     | `>`, `<`, `>=`, `<=`          | Esquerda        |
| 5     | `==`, `!=`                    | Esquerda        |
| 6     | `e`                           | Esquerda        |
| 7     | `ou`                          | Esquerda        |

Exemplo: `2 + 3 * 4` é interpretado como `2 + (3 * 4)`. Parênteses podem alterar a ordem padrão.

## 5. Exemplos válidos

```javascript
// Declarações
seja idade = 20;
variavel nome = "Ana";
constante PI = 3.14159;
seja aprovado = verdadeiro;

// Entrada e saída
leia(idade);
escreva("Nome:", nome);
escreva("Idade:", idade);

// Condicional
se (idade >= 18 e aprovado) {
    escreva("Maior de idade");
} senao {
    escreva("Menor de idade");
}

// Repetição
seja contador = 0;
enquanto (contador < 3) {
    escreva(contador);
    contador = contador + 1;
}
```

## 6. Exemplos inválidos

### 6.1 Falta de ponto e vírgula

```javascript
seja idade = 20
```

Motivo: toda declaração simples exige `;`.

### 6.2 Constante sem inicialização

```javascript
constante LIMITE;
```

Motivo: a gramática exige `=` e uma expressão na declaração de constante.

### 6.3 Expressão incompleta

```javascript
seja total = 10 + ;
```

Motivo: depois do operador `+` deve existir outra expressão.

### 6.4 Parêntese não fechado

```javascript
se (idade >= 18 {
    escreva("Maior");
}
```

Motivo: falta `)` antes do bloco.

### 6.5 String não terminada

```javascript
escreva("Olá);
```

Motivo: a string precisa terminar com aspas duplas.

### 6.6 Identificador inválido

```javascript
seja 2nome = "Ana";
```

Motivo: identificadores não podem começar com número.

## 7. Regras semânticas

A gramática define a forma dos comandos. As regras abaixo dependem do contexto e são verificadas pelo analisador semântico:

1. Uma variável precisa ser declarada antes de ser utilizada.
2. O mesmo nome não pode ser declarado duas vezes no mesmo escopo. Cada bloco `{ }` cria um escopo, tanto para `seja` quanto para `variavel`; um bloco interno pode redeclarar um nome externo.
3. Uma constante não pode receber novo valor, nem por atribuição nem por `leia`. (A inicialização obrigatória já é garantida pela produção `declaracao_constante`.)
4. O tipo da variável é inferido do primeiro valor atribuído e não muda depois.
5. A condição de `se` e `enquanto` deve ser booleana.
6. Os operandos precisam ter tipos compatíveis:

| Operadores                | Operandos                     | Resultado       |
| ------------------------- | ----------------------------- | --------------- |
| `+`                       | dois números ou dois textos   | o mesmo tipo    |
| `-`, `*`, `/`             | dois números                  | número          |
| `-` e `+` unários         | número                        | número          |
| `>`, `<`, `>=`, `<=`      | dois números                  | booleano        |
| `==`, `!=`                | dois valores do mesmo tipo    | booleano        |
| `e`, `ou`, `nao`          | booleanos                     | booleano        |

Uma variável declarada sem valor (`seja x;`) tem tipo indefinido até a primeira atribuição. `leia(x)` não define o tipo, porque ele depende do que for digitado; enquanto isso, a variável é aceita em qualquer operação.

Usar uma variável que pode não ter recebido valor (por exemplo, atribuída só dentro de um `se` sem `senao` ou de um `enquanto`) e dividir pelo literal zero geram **avisos**, que não impedem a compilação.
