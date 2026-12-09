# Diferença entre chunk por seção e por tamanho

A melhor forma de ver a diferença é no próprio [`politica-ferias.md`](../../Documents/politica-ferias.md). Simulando os cortes com os mesmos parâmetros do código (chunks de 500 caracteres com 100 de sobreposição):

## Por tamanho: o que acontece de fato

```text
chunk 0  [0–500]     # Política de Férias / ## Objetivo / ## Direito a férias / ## Solicitação de férias
                     ... "com antecedência mínima de 30 d"        ← cortou no meio da palavra
chunk 1  [400–900]   " férias\n\nO colaborador deve solicitar..." ← começa no meio de um título
                     ... ## Fracionamento ... "Um dos períodos deve t"
chunk 2  [800–1300]  "té três períodos..." ... ## Venda de férias ... "os prazos leg"
chunk 3  [1200–1583] "sibilidade de converter..." ... ## Pagamento ... ## Dúvidas
```

Aparecem três problemas:

1. **Assuntos misturados.** O chunk 0 junta Objetivo, Direito a férias e o começo de Solicitação. O vetor desse chunk vira uma média dos três assuntos e não representa bem nenhum deles. Quando alguém pergunta "quantos dias de férias eu tenho?", ele compete com chunks que falam de outras coisas.
2. **Cortes no meio.** "30 d|ias" e "deve t|er pelo menos 14 dias" foram partidos. A sobreposição salva a informação: "Um dos períodos deve ter pelo menos 14 dias" aparece inteiro no chunk 2. O custo é que o mesmo trecho aparece em dois chunks.
3. **Ambiguidade.** O chunk 0 tem dois "30 dias": os de direito a férias e os de antecedência do pedido. Um chunk que mistura os dois pode confundir o modelo na hora de gerar a resposta.

Mesmo assim, ele tem vantagens:

- **Funciona com qualquer texto**, inclusive sem títulos: PDF extraído, e-mail, transcrição de reunião.
- **Tamanho previsível**: nunca estoura o limite de 2048 tokens do modelo.
- **É simples** e não depende de como o documento foi escrito.

## Por seção: o mesmo arquivo

```text
chunk 1  # Política de Férias
         ## Direito a férias
         Todos os colaboradores ... possuem direito a 30 dias de férias após cada período aquisitivo de 12 meses...
```

Vantagens:

- **Um assunto por chunk.** O vetor fica focado e casa muito melhor com a pergunta certa.
- **Resposta completa**: a informação não fica partida entre dois chunks.
- **Contexto preservado**: com o título no começo, até "## Pagamento" deixa claro que fala de férias.
- **Citação natural**: dá para dizer "segundo a seção Pagamento da Política de Férias".

Desvantagens:

- **Depende da estrutura.** Um documento sem `##` vira um chunk só, enorme.
- **Tamanhos desiguais**:
  - uma seção muito grande pode passar dos 2048 tokens ou voltar a misturar assuntos;
  - uma seção minúscula, como "Dúvidas", que tem uma linha, gera um vetor com pouco conteúdo.
- **Seções que dependem umas das outras ficam separadas.** "Venda de férias" fala em "um terço do período", mas quem diz que o período é de 30 dias é a seção "Direito a férias", que está em outro chunk.

## Resumo

```text
┌────────────────────────────────┬───────────────────────────────┬──────────────┐
│                                │          Por tamanho          │  Por seção   │
├────────────────────────────────┼───────────────────────────────┼──────────────┤
│ Precisa de estrutura no texto? │ não                           │ sim (##)     │
├────────────────────────────────┼───────────────────────────────┼──────────────┤
│ Um assunto por chunk?          │ raramente                     │ quase sempre │
├────────────────────────────────┼───────────────────────────────┼──────────────┤
│ Corta frases?                  │ sim (a sobreposição compensa) │ não          │
├────────────────────────────────┼───────────────────────────────┼──────────────┤
│ Tamanho dos chunks             │ uniforme                      │ varia muito  │
├────────────────────────────────┼───────────────────────────────┼──────────────┤
│ Texto repetido                 │ sim (sobreposição)            │ só o título  │
└────────────────────────────────┴───────────────────────────────┴──────────────┘
```

É como dividir um livro a cada 2 páginas ou por capítulos. A primeira forma funciona com qualquer livro. A segunda só funciona com livros que têm capítulos, mas aí cada pedaço faz sentido sozinho.

**Na prática:** para os nossos documentos, que foram escritos com seções justamente para isso, o corte por seção deve ganhar. Sistemas reais costumam combinar os dois: cortam pela estrutura e só dividem por tamanho as seções grandes demais.

As duas estratégias ficam no código porque o passo 4 vai mostrar isso com números: a mesma pergunta buscada nas duas coleções, com o *score* de similaridade e o trecho que volta em cada uma.
