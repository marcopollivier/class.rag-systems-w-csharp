# Coleção do Bruno

Requisições prontas para explorar à mão os dois serviços que a aplicação usa: o Ollama (modelos) e o Qdrant (banco vetorial). Serve para ver de perto o que o código faz em cada passo: gerar um embedding, contar os pontos, buscar os chunks mais parecidos com uma pergunta, conversar com o modelo com e sem contexto.

A aplicação em si não aparece aqui: ela é um app de console, que roda o fluxo e termina, sem expor endpoints HTTP.

## Como abrir

1. Instale o [Bruno](https://www.usebruno.com) (`brew install --cask bruno` no macOS).
2. *Open Collection* e escolha esta pasta (`bruno/`).
3. No canto superior direito, selecione o ambiente **local**.
4. Com o [ambiente](../docs/ambiente.md) no ar (`docker compose up -d` e o Ollama aberto), qualquer requisição pode ser enviada.

## O que tem

| Pasta | Requisições |
| --- | --- |
| Ollama | saúde e versão; modelos baixados e carregados; detalhes de um modelo; embedding de um texto, de vários e da pergunta; chat sem e com contexto (o RAG feito à mão); generate; pull; a API compatível com a OpenAI (`/v1`) |
| Qdrant | versão e saúde; coleções; contagem e listagem de pontos; ponto por id; busca por ponto, por pergunta e por pergunta com filtro; criar, gravar e apagar uma coleção de teste; telemetria e métricas |
| qdrant-standalone | para brincar com o Qdrant **antes de codificar**, sem a aplicação nem o Ollama: uma coleção `playground` com vetores de 4 dimensões escritos à mão; criar, inserir, contar, listar, buscar por similaridade, filtrar, alterar, apagar |
| qdrant-app | o essencial para a aula, direto nas coleções da aplicação: ver as coleções, contar os pontos (24 e 14), ver os chunks, os chunks de um arquivo, um chunk pelo id, chunks parecidos e **apagar as coleções para recomeçar** |

Cada requisição tem uma aba *Docs* explicando o que ela faz e com qual passo do [guia](../docs/codificando-o-projeto/) se relaciona.

## Variáveis do ambiente `local`

| Variável | Valor | Para quê |
| --- | --- | --- |
| `ollamaUrl` | `http://localhost:11434` | servidor do Ollama |
| `qdrantUrl` | `http://localhost:6333` | API REST do Qdrant (a aplicação usa o gRPC, na 6334) |
| `embeddingModel` | `embeddinggemma:300m` | modelo de embedding |
| `chatModel` | `gemma3:4b` | modelo de chat |
| `collection` | `chunks-by-section` | coleção consultada nas requisições do Qdrant |
| `testCollection` | `bruno-test` | coleção descartável para criar, gravar e apagar |
| `pointId` | `49edac19-...` | o chunk `politica-ferias.md #1` ("Direito a férias") |
| `question` | `Quantos dias de férias eu tenho?` | pergunta usada nas buscas |

O `pointId` é o mesmo em qualquer máquina porque os ids dos chunks são determinísticos (passo 4 do guia). Troque `collection` por `chunks-by-size` para comparar as duas estratégias de chunking.

## A ordem importa em um caso

As buscas por pergunta do Qdrant (`Query by question`, `Query by question (filter by source)` e `Upsert test point`) usam a variável `questionVector`, que é preenchida por **`Ollama > Embed question`**. Rode essa primeiro. Para buscar outra pergunta, mude a variável `question` e rode `Embed question` de novo.

O *Runner* do Bruno roda tudo nessa ordem: a pasta Ollama antes da Qdrant.

A pasta `qdrant-standalone` é independente de tudo: só precisa do Qdrant no ar. Rode na ordem numerada; ela termina apagando a coleção `playground`, então pode ser repetida quantas vezes quiser.

**Cuidado com o *Runner* na pasta `qdrant-app`:** as duas últimas requisições apagam as coleções da aplicação. Rodar a pasta inteira termina com o Qdrant vazio. Para recriar as coleções, rode a aplicação de novo (`dotnet run --project src/RagSystems.App`).

## O que ficou de fora

- Endpoints destrutivos ou de administração do Ollama: `DELETE /api/delete` (apagar modelo), `/api/create`, `/api/copy` e `/api/push`. Apagar um modelo pelo *Runner* por engano obrigaria a baixar gigabytes de novo; para remover, use `ollama rm` (ver [Desinstalando tudo](../docs/ambiente.md#desinstalando-tudo)).
- Endpoints do Qdrant que a aula não usa: snapshots, cluster, índices de payload, aliases e as variantes em lote.
- O dashboard do Qdrant, que é uma interface, e não uma API: <http://localhost:6333/dashboard>.
