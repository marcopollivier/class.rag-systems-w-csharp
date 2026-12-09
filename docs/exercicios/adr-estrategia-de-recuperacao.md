# Exercício: ADR de estratégia de recuperação

Ao longo da aula construímos um RAG vetorial. Agora o papel é o de quem decide **se** e **como** usar RAG num sistema real. A entrega é um ADR (*Architecture Decision Record*): o registro de uma decisão de arquitetura, com o contexto, as alternativas consideradas e as consequências.

Leitura de apoio:

- [Quando usar (e quando não usar) RAG](../conceitos/quando-usar-rag.md)
- [RAG vetorial vs. grafo](../conceitos/rag-vetorial-vs-grafo.md)

## Como funciona

- Grupos de 3 a 4 pessoas, cada um com **um cenário** abaixo.
- 40 minutos para escrever o ADR, a partir do modelo no fim desta página.
- 5 minutos de apresentação por grupo. Os outros grupos fazem o papel de comitê de arquitetura e questionam a decisão.

Não existe uma resposta única certa para cada cenário. Mas existem respostas mal justificadas: uma decisão que ignora uma restrição do cenário ou que não descarta as alternativas com um motivo concreto.

## As opções na mesa

Combine quantas forem necessárias. Um mesmo sistema pode usar mais de uma, cada uma para um tipo de pergunta:

- tudo no prompt (com *prompt caching*);
- ferramentas: SQL, APIs, busca agêntica;
- busca léxica (BM25);
- RAG vetorial;
- busca híbrida, reranking e filtros por metadados;
- GraphRAG: grafo extraído por LLM ou grafo curado;
- fine-tuning;
- não usar LLM.

## Cenários

### 1. Assistente de RH

Empresa com 200 pessoas quer um assistente para dúvidas sobre políticas internas.

- **Dados:** 15 políticas em Markdown, cerca de 40 páginas no total. Mudam umas duas vezes por ano.
- **Perguntas típicas:** "quantos dias de férias posso vender?", "o que o reembolso não cobre?".
- **Restrições:** todas as políticas valem para todos os colaboradores. Equipe de TI de 2 pessoas, sem experiência com IA. A diretoria já anunciou internamente que "vamos ter um RAG".

### 2. Suporte técnico de um ERP

Uma software house quer ajudar seus analistas de suporte a resolver chamados mais rápido.

- **Dados:** manual do produto com 8 mil páginas, em 3 versões do produto ainda suportadas. 50 mil chamados resolvidos, com descrição e solução. O manual é atualizado a cada release, todo mês.
- **Perguntas típicas:** "cliente na versão 2025.2 recebe ERR-4012 ao fechar o caixa, o que fazer?", "como configurar a integração com o banco X?".
- **Restrições:** os analistas colam mensagens de erro e códigos exatamente como o cliente mandou. Uma resposta para a versão errada do produto pode causar perda de dados. Latência aceitável: até 10 segundos.

### 3. Assistente comercial

Uma rede varejista quer que gerentes regionais façam perguntas sobre vendas em linguagem natural.

- **Dados:** data warehouse com vendas, metas e estoque, atualizado de hora em hora. Um glossário de 120 métricas com a definição de cada uma ("ticket médio", "venda comparável").
- **Perguntas típicas:** "quanto a região Sul vendeu em março em comparação com fevereiro?", "quais lojas estão abaixo da meta de ticket médio?", "o que é venda comparável?".
- **Restrições:** cada gerente só pode ver as lojas da própria região. Os números vão parar em apresentações para a diretoria: um número errado é um incidente.

### 4. Contratos com fornecedores

O jurídico de um grupo empresarial com 12 empresas quer consultar a base de contratos.

- **Dados:** 30 mil contratos em PDF, com aditivos. Cada contrato liga uma empresa do grupo a um fornecedor, e fornecedores atendem várias empresas do grupo. Entram cerca de 200 contratos novos por mês.
- **Perguntas típicas:** "o contrato com o fornecedor X tem cláusula de multa por rescisão?", "quais fornecedores seriam afetados se vendermos a empresa Y?", "quais contratos têm cláusula de mudança de controle e vencem em 2027?".
- **Restrições:** toda resposta precisa citar o contrato e a cláusula. Advogados de cada empresa só podem ver os contratos dela. O orçamento de indexação é limitado: não dá para pagar chamadas de um LLM grande para cada página de cada contrato.

### 5. Base de conhecimento de engenharia

Uma empresa com 300 microsserviços quer um assistente para os times de engenharia.

- **Dados:** ADRs, postmortems de incidentes e READMEs, espalhados em 300 repositórios no GitHub. Um catálogo de serviços (com dono e dependências de cada serviço) que já existe e é mantido atualizado.
- **Perguntas típicas:** "por que o serviço de pagamentos usa Kafka e não RabbitMQ?", "quais incidentes do último ano envolveram o serviço de checkout ou alguma dependência dele?", "quem é dono do serviço de antifraude?".
- **Restrições:** os documentos mudam todo dia, a cada merge. Os repositórios já têm busca de código. Dois repositórios são restritos ao time de segurança.

## Modelo do ADR

Um arquivo Markdown por grupo, com o nome `NNNN-titulo-da-decisao.md`:

```markdown
# NNNN. <Título: a decisão, não o problema>

- **Status:** proposto
- **Data:** AAAA-MM-DD
- **Autores:** <nomes do grupo>

## Contexto

O problema, os dados (volume, formato, frequência de mudança), os tipos de pergunta
e as restrições que pesam na decisão. Quem lê deve entender por que existe uma
decisão a tomar, sem precisar do enunciado do cenário.

## Decisão

O que será feito, em uma ou duas frases. Depois, os detalhes: quais abordagens,
para quais tipos de pergunta, onde fica o controle de acesso, como os dados chegam
ao sistema e com que frequência.

## Alternativas consideradas

Para cada alternativa descartada: o que é e o motivo concreto, ligado ao contexto,
de não ter sido escolhida. "É mais complexo" não é motivo; "o grafo precisaria ser
reconstruído a cada um dos 200 contratos novos por mês" é.

Inclua obrigatoriamente "não usar RAG" (ou, se a decisão foi não usar, "usar RAG").

## Consequências

- **Positivas:** o que melhora.
- **Negativas:** o que custa: componentes novos, pipeline de dados, dependências,
  latência, o que fica mais difícil de mudar depois.
- **Riscos:** o que pode dar errado e como será mitigado.

## Como vamos validar

As perguntas de teste (pelo menos 5, com a resposta esperada), as métricas e o
resultado mínimo para considerar a decisão bem-sucedida. E o gatilho para revisar
a decisão: que número ou acontecimento faria a equipe mudar de ideia?
```

## O que será avaliado

- **A decisão segue do contexto.** Cada restrição do cenário aparece no ADR e pesa em alguma escolha.
- **As alternativas foram de fato consideradas.** Cada uma tem um motivo concreto de descarte, incluindo a opção de não usar RAG.
- **O custo aparece nas consequências.** Componentes novos, pipeline de atualização, acoplamento ao modelo de embedding, controle de acesso.
- **Tipos de pergunta diferentes podem ter respostas diferentes.** Um sistema que usa SQL para números e RAG para texto é uma boa decisão, não indecisão.
- **A validação é verificável.** Perguntas de teste reais e um gatilho de revisão objetivo.

## Para o debate final

- Algum grupo decidiu não usar RAG? O que convenceu o grupo?
- Em quais cenários o controle de acesso mudou a arquitetura?
- Qual decisão seria a primeira a ser revista daqui a um ano, e por quê?
- Em que cenário um grafo se paga? Em qual ele já existia, pronto para ser usado?
