# RAG vetorial vs. grafo

Este projeto usa RAG vetorial: cada chunk vira um vetor, e a busca devolve os chunks mais parecidos com a pergunta. É a forma mais comum de RAG, mas tem um ponto cego. Os grafos (*GraphRAG*) surgiram para cobrir esse ponto cego, e cobram caro por isso.

## O que a busca vetorial enxerga

A busca vetorial compara a pergunta com **cada chunk isoladamente** e devolve os *k* mais parecidos (no passo 6, `limit = 3`). Ela funciona muito bem quando a resposta está **num lugar só**: "quantos dias de férias eu tenho?" tem resposta inteira na seção "Direito a férias".

Ela não sabe nada sobre como os chunks se relacionam entre si. Para a busca, a seção "Aprovação" da política de reembolso e a seção "Solicitação de férias" são dois pontos soltos no espaço vetorial, mesmo que as duas falem do papel do gestor.

## Onde ela falha

**Perguntas globais**, cuja resposta está espalhada pela base inteira. Pegue "quem precisa aprovar o quê nas políticas da empresa?". A resposta está em cinco seções de três arquivos:

```text
politica-ferias.md        ## Solicitação de férias      → gestor imediato
politica-reembolso.md     ## Aprovação                  → gestor do centro de custo; financeiro acima de R$ 1.000,00
politica-home-office.md   ## Elegibilidade              → gestor da equipe
politica-home-office.md   ## Trabalho remoto integral   → liderança e RH
politica-home-office.md   ## Mudança de cidade          → gestor e RH
```

Com `limit = 3`, a busca devolve no máximo três trechos. Pelo menos duas regras ficam de fora, e o modelo responde com segurança a partir de uma resposta incompleta. Aumentar o `limit` ajuda nesta base, mas não escala: numa base com 10 mil documentos, a pergunta "quais são os principais temas destes documentos?" não tem um chunk que se pareça com ela.

**Perguntas com vários saltos** (*multi-hop*), em que a resposta de uma parte é a entrada da outra. Num sistema de contratos: "quais fornecedores seriam afetados se a subsidiária X for vendida?". É preciso descobrir os contratos da subsidiária X, depois os fornecedores desses contratos, depois as cláusulas de mudança de controle de cada um. Cada salto está num documento diferente, e o texto da pergunta não se parece com nenhum deles.

## O que é GraphRAG

A ideia é guardar, além dos trechos, as **entidades e as relações** entre elas. Com as nossas políticas:

```text
(Férias)                    -[APROVADO_POR]-> (Gestor imediato)
(Reembolso)                 -[APROVADO_POR]-> (Gestor do centro de custo)
(Reembolso > R$ 1.000)      -[APROVADO_POR]-> (Financeiro)
(Home office)               -[APROVADO_POR]-> (Gestor da equipe)
(Trabalho remoto integral)  -[APROVADO_POR]-> (Liderança)
(Trabalho remoto integral)  -[APROVADO_POR]-> (RH)
(Mudança de cidade)         -[APROVADO_POR]-> (Gestor)
(Mudança de cidade)         -[APROVADO_POR]-> (RH)
```

"Quem aprova o quê?" deixa de ser uma busca por similaridade e vira um percurso no grafo: todas as arestas `APROVADO_POR`. Nenhuma regra fica de fora por falta de espaço no `limit`.

O nome GraphRAG cobre duas coisas bem diferentes, e vale separá-las:

**1. Grafo extraído por LLM.** O GraphRAG da Microsoft (2024) e variações como LightRAG automatizam a construção do grafo:

1. um LLM lê cada chunk e extrai entidades e relações;
2. um algoritmo de detecção de comunidades agrupa entidades muito conectadas;
3. o LLM escreve um resumo de cada comunidade.

Na consulta, há dois modos. A **busca local** parte das entidades citadas na pergunta e expande para os vizinhos. A **busca global** usa os resumos das comunidades para responder perguntas sobre a base inteira, que é justamente o ponto cego do vetor.

**2. Grafo de conhecimento curado.** Pessoas modelam o domínio (uma ontologia: quais tipos de entidade e de relação existem) e o grafo fica num banco como Neo4j. Na consulta, o LLM traduz a pergunta para uma consulta no grafo (Cypher, por exemplo), parecido com text-to-SQL. Às vezes esse grafo já existe na empresa: um catálogo de serviços com dependências, um organograma, um cadastro de clientes e contratos.

## O preço do grafo

| | Grafo extraído por LLM | Grafo curado |
| --- | --- | --- |
| Custo de indexação | Alto: várias chamadas de LLM por chunk, contra uma chamada de embedding no vetorial | Baixo em máquina, alto em pessoas |
| Atualização | Difícil: um documento novo pode mudar entidades, comunidades e resumos | Controlada, mas manual ou por integração |
| Qualidade | Herda os erros da extração: entidade duplicada ("RH" e "Recursos Humanos"), relação inventada | Tão boa quanto a modelagem |
| Explicabilidade | Média: dá para mostrar o caminho, mas ele foi gerado por LLM | Alta: o caminho no grafo é a justificativa |
| Quando compensa | Perguntas globais sobre um corpus grande e estável | Domínio com relações importantes e bem definidas |

O RAG vetorial, em comparação, indexa com uma chamada de embedding por chunk, atualiza um documento sem mexer nos outros e não depende de ninguém modelar o domínio.

## Híbrido: o mais comum em produção

Vetor e grafo não competem: cada um responde bem a um tipo de pergunta. O arranjo mais comum usa os dois:

```text
pergunta → busca vetorial → chunks de entrada → entidades desses chunks
         → vizinhos no grafo → chunks relacionados → modelo de chat
```

O vetor encontra **por onde entrar** (o que se parece com a pergunta) e o grafo encontra **o que está ligado** a esse ponto, mesmo sem se parecer com a pergunta.

## Antes de ir para o grafo

Muitos problemas que parecem pedir um grafo se resolvem com ajustes mais baratos na busca vetorial:

- **Metadados e filtros.** Guardar arquivo, área, data e versão junto com o vetor e filtrar na busca. "Políticas de RH vigentes" é um filtro, não uma relação.
- **Busca híbrida.** Combinar a busca vetorial com a busca léxica (BM25), que acerta termos exatos.
- **Reranking.** Buscar 20 candidatos e usar um modelo mais preciso para escolher os 3 melhores.
- **Chunk com contexto.** Repetir no chunk de onde ele veio. O `ChunkBySection` do passo 2 já faz isso ao colocar o título do documento no começo de cada seção.
- **Decompor a pergunta.** O modelo quebra a pergunta multi-hop em perguntas menores e faz uma busca para cada uma, em sequência (busca agêntica). Resolve muitos casos de vários saltos sem construir grafo nenhum, ao custo de mais latência.

## Resumo

```text
┌───────────────────────────────┬──────────────────────┬──────────────────────┐
│                               │     RAG vetorial     │       GraphRAG       │
├───────────────────────────────┼──────────────────────┼──────────────────────┤
│ Resposta num trecho só        │ bom                  │ bom                  │
├───────────────────────────────┼──────────────────────┼──────────────────────┤
│ Resposta espalhada (global)   │ ruim                 │ bom                  │
├───────────────────────────────┼──────────────────────┼──────────────────────┤
│ Vários saltos (multi-hop)     │ ruim (melhora com    │ bom                  │
│                               │ busca agêntica)      │                      │
├───────────────────────────────┼──────────────────────┼──────────────────────┤
│ Custo de indexação            │ baixo                │ alto                 │
├───────────────────────────────┼──────────────────────┼──────────────────────┤
│ Atualizar um documento        │ simples              │ difícil              │
├───────────────────────────────┼──────────────────────┼──────────────────────┤
│ Complexidade operacional      │ um banco vetorial    │ grafo + extração +   │
│                               │                      │ (quase sempre) vetor │
└───────────────────────────────┴──────────────────────┴──────────────────────┘
```

É a diferença entre o índice remissivo e o mapa de um livro. O índice remissivo (o vetor) leva direto à página que fala de um assunto. O mapa (o grafo) mostra como os lugares se ligam, mas alguém precisa desenhá-lo, e redesenhar quando a cidade muda.

**Na prática:** comece pelo vetorial e pelos ajustes da seção anterior. Vá para o grafo quando o seu conjunto de perguntas de teste mostrar que as falhas são de **relação** (respostas espalhadas, vários saltos), e não de **busca** (trecho certo fora do top *k* por causa de vocabulário ou ranqueamento). Se um grafo do domínio já existe na empresa, ele costuma ser um ponto de partida melhor do que extrair um novo com LLM.
