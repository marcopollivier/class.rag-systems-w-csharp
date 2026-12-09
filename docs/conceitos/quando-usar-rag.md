# Quando usar (e quando não usar) RAG

RAG não é uma feature de IA que se liga ou desliga. É uma **decisão de arquitetura**, do mesmo tipo de escolher um cache, uma fila ou um banco de dados. Resolve um problema específico, traz um custo operacional e tem alternativas que, em muitos casos, são melhores.

## O que é RAG

*Retrieval-Augmented Generation*, ou geração aumentada por recuperação. O modelo de linguagem não conhece os seus dados: ele foi treinado com textos públicos até uma certa data. O RAG resolve isso **separando o conhecimento (os seus documentos) do raciocínio (o modelo)**. A cada pergunta, o sistema busca os trechos relevantes e os entrega ao modelo junto com a pergunta.

É uma prova com consulta: o modelo não decora o livro, ele recebe as páginas certas na hora de responder. A seção [Vendo por que o RAG existe](../ambiente.md#vendo-por-que-o-rag-existe) mostra isso com dois `curl`: sem contexto, o modelo chuta o valor do auxílio home office; com o trecho certo no prompt, responde R$ 150,00.

Do ponto de vista de arquitetura, são dois fluxos com requisitos diferentes:

```text
Indexação (offline, quando os documentos mudam)
  documentos → chunking → embeddings → banco vetorial

Consulta (online, a cada pergunta)
  pergunta → embedding → busca → trechos + pergunta → modelo de chat → resposta
```

A indexação é um pipeline de dados, que pode rodar em lote, ser reprocessado e ser monitorado como qualquer ETL. A consulta é um caminho síncrono, sensível a latência e custo por requisição. Este projeto implementa os dois: os passos 1 a 4 de [Codificando o projeto](../codificando-o-projeto/) são a indexação, e os passos 3, 4 e 6 são a consulta.

A frase para guardar: **RAG é um problema de busca com um LLM no final.** Se a busca traz o trecho errado, o modelo responde errado com toda a confiança. Por isso, a maior parte do trabalho de um RAG está no retrieval (chunking, embeddings, filtros, ranqueamento), e não no prompt.

## As formas de dar conhecimento a um modelo

RAG é uma entre quatro opções:

| Abordagem | Como funciona |
| --- | --- |
| **Tudo no prompt** | Os documentos inteiros vão no prompt, a cada pergunta. |
| **RAG** | Uma busca escolhe os trechos relevantes, e só eles vão no prompt. |
| **Ferramentas** (*tool calling*) | O modelo chama funções: uma consulta SQL, uma API, uma busca. Pode chamar várias vezes, refinando a busca (busca agêntica). |
| **Fine-tuning** | O modelo é treinado de novo com os seus dados, e o conhecimento vai para os pesos. |

## Por que usar RAG

- **Dados privados ou que mudam com frequência.** Atualizar o índice leva minutos. Fine-tuning leva horas ou dias, e precisa ser refeito a cada mudança.
- **Rastreabilidade.** Cada resposta pode citar o documento e o trecho de onde veio. Para auditoria, compliance ou suporte, isso costuma ser um requisito. No passo 6, o `RagAnswer` devolve as fontes junto com a resposta justamente por isso.
- **Controle de acesso.** Dá para filtrar, na busca, só os documentos que o usuário pode ver, antes que qualquer texto chegue ao modelo. Com fine-tuning isso é impossível: o conhecimento fica misturado nos pesos, e qualquer usuário pode extraí-lo.
- **Volume.** Milhares de documentos não cabem em nenhuma janela de contexto. A busca reduz o volume ao que importa para cada pergunta.
- **Custo por pergunta.** Mandar 3 trechos custa muito menos tokens do que mandar 300 páginas.
- **Menos alucinação.** O modelo responde a partir dos trechos, e não da memória. Mas **reduzir não é eliminar**: se a busca falhar, ou se o prompt não mandar o modelo admitir que não sabe, ele volta a inventar.

## Por que não usar RAG

| Situação | Por que o RAG atrapalha | Alternativa |
| --- | --- | --- |
| A base inteira cabe no contexto | Busca é um ponto de falha que pode deixar de fora o trecho certo. Se tudo cabe, não há o que escolher. | Tudo no prompt, com *prompt caching* para não pagar de novo pelos mesmos tokens |
| Perguntas de agregação sobre dados estruturados ("quanto vendemos em março?") | A busca devolve trechos parecidos com a pergunta. Ela não soma, não conta e não filtra por data. | Ferramentas: o modelo gera ou chama uma consulta SQL |
| Termos exatos: códigos de erro, SKUs, números de contrato | Embeddings capturam significado, e identificadores quase não têm significado. `ERR-4012` e `ERR-4021` podem ficar quase iguais no espaço vetorial. | Busca léxica (BM25) ou busca híbrida, combinando léxica e vetorial |
| O objetivo é mudar estilo, tom ou formato da resposta | RAG adiciona conhecimento, não comportamento | Instruções no prompt, exemplos ou fine-tuning |
| A fonte já tem uma boa interface de busca (código, wiki, API) | Duplicar os dados num índice vetorial cria um segundo lugar para manter sincronizado | Busca agêntica: o modelo usa a busca que já existe, em várias rodadas |
| Os dados são ruins: duplicados, desatualizados, contraditórios | O RAG encontra e repete o erro com cara de resposta oficial | Arrumar os dados primeiro |

Além disso, RAG tem custos que entram em qualquer decisão de arquitetura:

- **Mais um componente com estado.** O banco vetorial precisa de backup, monitoramento e upgrade. Client e servidor do Qdrant precisam ter versões compatíveis (por isso as versões ficam fixadas neste projeto).
- **Um pipeline de dados para manter.** Documento novo, alterado ou apagado precisa chegar ao índice. Um índice desatualizado responde com a política antiga.
- **Acoplamento ao modelo de embedding.** Vetores de modelos diferentes não são comparáveis. Trocar o `embeddinggemma:300m` por outro modelo obriga a reindexar tudo.
- **Latência.** Cada pergunta passa por embedding, busca e geração, em sequência.
- **Avaliação contínua.** Uma mudança no chunking ou no prompt pode piorar respostas que funcionavam. Sem um conjunto de perguntas de teste, ninguém percebe.

## E este projeto?

Os três documentos de `Documents/` somam cerca de 5,3 mil caracteres, menos de 2 mil tokens. Isso cabe com folga na janela de 128 mil tokens do `gemma3:4b`. **Em produção, para esta base, a primeira linha da tabela acima venceria:** colocar as três políticas inteiras no prompt seria mais simples e não correria o risco de a busca deixar uma regra de fora.

O RAG está aqui porque é o assunto da aula, e uma base pequena deixa cada passo fácil de conferir. Ele passaria a fazer sentido de verdade se a empresa tivesse, por exemplo:

- centenas de políticas, que não cabem mais no prompt;
- políticas que só algumas áreas podem ver (controle de acesso na busca);
- atualizações frequentes, com a exigência de citar a versão vigente de cada regra.

## Como decidir

Uma escada de complexidade. Comece no degrau mais baixo que atende o problema, e só suba quando houver evidência de que o degrau atual não basta:

```text
1. Tudo no prompt              a base cabe no contexto?
2. Ferramentas / SQL           a resposta está em dados estruturados?
3. Busca léxica (BM25)         as perguntas usam termos exatos?
4. RAG vetorial                as perguntas usam palavras diferentes das do documento?
5. Híbrida + reranking         a busca vetorial traz trechos parecidos, mas errados?
6. Grafo                       as perguntas cruzam relações entre muitos documentos?
```

Os degraus não são excludentes: um mesmo sistema pode usar SQL para números e RAG para texto. O degrau 6 tem um texto próprio: [RAG vetorial vs. grafo](rag-vetorial-vs-grafo.md).

"Evidência" quer dizer **avaliação**. Antes de escolher, monte um conjunto de perguntas reais com a resposta esperada (um *golden set*) e meça:

- **na busca**: o trecho que contém a resposta aparece entre os *k* primeiros? (*recall@k*);
- **na resposta**: o que o modelo disse está nos trechos, ou ele inventou? (*faithfulness*, ou fidelidade).

As cinco perguntas do `Program.cs` no passo 6 são um golden set em miniatura, incluindo uma pergunta sem resposta nos documentos para testar se o modelo admite que não sabe. Foi rodando essas perguntas que apareceu o problema da despesa de R$ 2.000,00, corrigido no prompt.

## Resumo

```text
┌──────────────────────┬────────────────┬─────────────┬──────────────────┬─────────────┐
│                      │ Tudo no prompt │     RAG     │    Ferramentas   │ Fine-tuning │
├──────────────────────┼────────────────┼─────────────┼──────────────────┼─────────────┤
│ Volume de dados      │ pequeno        │ grande      │ qualquer         │ grande      │
├──────────────────────┼────────────────┼─────────────┼──────────────────┼─────────────┤
│ Atualização          │ imediata       │ reindexar   │ imediata         │ retreinar   │
├──────────────────────┼────────────────┼─────────────┼──────────────────┼─────────────┤
│ Cita a fonte?        │ sim            │ sim         │ sim              │ não         │
├──────────────────────┼────────────────┼─────────────┼──────────────────┼─────────────┤
│ Controle de acesso   │ por prompt     │ na busca    │ na ferramenta    │ impossível  │
├──────────────────────┼────────────────┼─────────────┼──────────────────┼─────────────┤
│ Agregações e números │ ruim           │ ruim        │ bom              │ ruim        │
├──────────────────────┼────────────────┼─────────────┼──────────────────┼─────────────┤
│ Peças novas          │ nenhuma        │ índice e    │ as ferramentas   │ treino e    │
│                      │                │ pipeline    │                  │ deploy      │
└──────────────────────┴────────────────┴─────────────┴──────────────────┴─────────────┘
```

**Na prática:** a pergunta de arquitetura não é "como faço um RAG?", e sim "de onde vem o conhecimento de que o modelo precisa, e qual o jeito mais simples de entregá-lo?". Muitas vezes a resposta é RAG. Muitas vezes não é.
