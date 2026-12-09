# Passo 4: Armazenamento e busca

Até aqui os vetores só existiam na memória e se perdiam quando o programa terminava. Agora eles vão para o Qdrant, junto com o texto de cada chunk. A busca faz o caminho inverso: transforma a pergunta em vetor e pede ao Qdrant os pontos mais próximos dele.

Cada estratégia de chunking ganha a sua coleção (o equivalente a uma tabela no Qdrant), para que a mesma pergunta possa ser feita nas duas e os resultados, comparados.

## Models/RetrievedChunk.cs

Representa um trecho devolvido pela busca no banco vetorial. Tem o mesmo conteúdo do `DocumentChunk` (texto, origem e posição), mais o `Score`: o quanto o trecho se parece com a pergunta. Não tem `Id`, porque quem recebe o resultado da busca não precisa dele.

```cs
namespace RagSystems.App.Models;

public record RetrievedChunk(
    string Content,
    string Source,
    int Index,
    float Score
);
```

## Services/VectorStoreService.cs

```cs
using Qdrant.Client;
using Qdrant.Client.Grpc;
using RagSystems.App.Models;

namespace RagSystems.App.Services;

/// <summary>
/// Vector storage and search step: keeps chunks and their vectors in Qdrant and finds the closest ones to a question.
/// </summary>
public class VectorStoreService
{
    private readonly QdrantClient _client;

    public VectorStoreService(QdrantClient client)
    {
        _client = client;
    }

    public async Task CreateCollectionIfMissingAsync(string collectionName, int vectorSize)
    {
        if (await _client.CollectionExistsAsync(collectionName))
        {
            return;
        }

        // Cosine compares the direction of the vectors, not their length — what matters for meaning
        await _client.CreateCollectionAsync(collectionName, new VectorParams
        {
            Size = (ulong)vectorSize,
            Distance = Distance.Cosine,
        });
    }

    public async Task UpsertAsync(string collectionName, IReadOnlyList<EmbeddedChunk> embeddedChunks)
    {
        var points = embeddedChunks.Select(embedded => new PointStruct
        {
            Id = embedded.Chunk.Id,
            Vectors = embedded.Vector,
            // The payload travels with the vector, so a search hit already brings the text to show
            Payload =
            {
                ["content"] = embedded.Chunk.Content,
                ["source"] = embedded.Chunk.Source,
                ["index"] = embedded.Chunk.Index,
            },
        }).ToList();

        await _client.UpsertAsync(collectionName, points);
    }

    public async Task<ulong> CountAsync(string collectionName)
    {
        return await _client.CountAsync(collectionName);
    }

    public async Task<IReadOnlyList<RetrievedChunk>> SearchAsync(string collectionName, float[] queryVector, int limit = 3)
    {
        var points = await _client.QueryAsync(collectionName, query: queryVector, limit: (ulong)limit, payloadSelector: true);

        return points
            .Select(point => new RetrievedChunk(
                point.Payload["content"].StringValue,
                point.Payload["source"].StringValue,
                (int)point.Payload["index"].IntegerValue,
                point.Score))
            .ToList();
    }
}
```

O que vale entender:

- O que é um ponto. No Qdrant, cada registro é um ponto com id, vetor e payload. O payload é um JSON livre, onde guardamos o texto, o arquivo de origem e a posição do chunk. Sem ele, a busca devolveria só ids e vetores, e o texto teria de ser buscado em outro lugar.
- O tamanho da coleção é fixo e precisa ser igual ao do vetor do modelo (768). Trocar o modelo de embedding exige recriar a coleção, e é por isso que a tag `:300m` está fixada.
- Distância de cosseno. Compara a direção dos vetores, não o tamanho deles: é a mesma métrica da demonstração com `curl` em [`docs/ambiente.md`](../ambiente.md). O score vai de -1 a 1, e quanto maior, mais parecidos.
- `Upsert`, não `Insert`. Se já existe um ponto com o mesmo id, ele é sobrescrito; se não existe, é criado. Isso vai importar daqui a pouco.
- `QueryAsync` em vez de `SearchAsync`. O `QueryAsync` é a API de busca atual do Qdrant; o `SearchAsync` é a antiga. Sem `payloadSelector: true`, os pontos voltam sem o payload, ou seja, sem o texto.
- O `RetrievedChunk` volta à cena. A busca devolve esse modelo, com o `Score`, e não um tipo do Qdrant. Assim o resto do código não sabe que o Qdrant existe, do mesmo jeito que o `EmbeddingService` não sabe que o Ollama existe.

## Program.cs: armazenamento e busca

Os prints de amostra do passo 3 saem, e com eles o `using System.Globalization`.

```cs
using Microsoft.Extensions.AI;
using OllamaSharp;
using Qdrant.Client;
using RagSystems.App.Services;

const string BySizeCollection = "chunks-by-size";
const string BySectionCollection = "chunks-by-section";

var loader = new DocumentLoader();
var documents = await loader.LoadAsync("Documents");

var chunker = new TextChunker();
var chunksBySize = documents.SelectMany(document => chunker.ChunkBySize(document)).ToList();
var chunksBySection = documents.SelectMany(document => chunker.ChunkBySection(document)).ToList();

IEmbeddingGenerator<string, Embedding<float>> generator = new OllamaApiClient(
    new Uri("http://localhost:11434/"),
    "embeddinggemma:300m"
    );
var embeddingService = new EmbeddingService(generator);

var embeddedBySize = await embeddingService.EmbedChunksAsync(chunksBySize);
var embeddedBySection = await embeddingService.EmbedChunksAsync(chunksBySection);

// 6334 is the gRPC port, the protocol Qdrant.Client speaks (6333 is REST + dashboard)
var vectorStore = new VectorStoreService(new QdrantClient("localhost", 6334));

var vectorSize = embeddedBySection[0].Vector.Length;
await vectorStore.CreateCollectionIfMissingAsync(BySizeCollection, vectorSize);
await vectorStore.CreateCollectionIfMissingAsync(BySectionCollection, vectorSize);

await vectorStore.UpsertAsync(BySizeCollection, embeddedBySize);
await vectorStore.UpsertAsync(BySectionCollection, embeddedBySection);

Console.WriteLine($"{BySizeCollection}: {await vectorStore.CountAsync(BySizeCollection)} pontos");
Console.WriteLine($"{BySectionCollection}: {await vectorStore.CountAsync(BySectionCollection)} pontos");

var question = "Quantos dias de férias eu tenho?";
var questionVector = await embeddingService.EmbedAsync(question);
Console.WriteLine($"\nPergunta: {question}");

foreach (var collection in new[] { BySizeCollection, BySectionCollection })
{
    Console.WriteLine($"\n--- {collection} ---");

    var results = await vectorStore.SearchAsync(collection, questionVector);
    foreach (var result in results)
    {
        Console.WriteLine($"[{result.Score:F3}] {result.Source} #{result.Index}: {Preview(result.Content)}");
    }
}

// One line per result: line breaks removed and long text cut, just enough to recognize the chunk
static string Preview(string text)
{
    var singleLine = text.ReplaceLineEndings(" ");
    return singleLine.Length <= 100 ? singleLine : singleLine[..100] + "...";
}
```

- O tamanho do vetor sai do próprio embedding (`Vector.Length`), não de um 768 digitado à mão: se o modelo mudar, o tamanho acompanha.
- `Preview` é uma função local. Em top-level statements, funções podem ficar no fim do arquivo.

## Testar o passo 4: o problema da duplicação

Com o `TextChunker` ainda usando `Guid.NewGuid()` (como ficou no passo 2), rode duas vezes:

```bash
dotnet run --project src/RagSystems.App
dotnet run --project src/RagSystems.App
```

A primeira execução grava 14 e 24 pontos. A segunda mostra o problema:

```text
chunks-by-size: 28 pontos
chunks-by-section: 48 pontos
...
[0,621] politica-ferias.md #3: # Política de Férias  ## Fracionamento ...
[0,621] politica-ferias.md #3: # Política de Férias  ## Fracionamento ...    ← o mesmo chunk duas vezes
```

O `Guid.NewGuid()` gera ids novos a cada execução, então o `Upsert` nunca encontra um ponto com o mesmo id e só cria pontos novos. Pior que ocupar espaço: os duplicados tomam vagas no top 3 que deveriam ir para outros chunks.

No dashboard, em <http://localhost:6333/dashboard>, dá para ver as duas coleções e os pontos com o payload.

## Services/TextChunker.cs: ids determinísticos

Os dois `Guid.NewGuid()` dão lugar a `CreateId(document.Source, chunks.Count)`, e a classe ganha um método novo (mais o `using System.Security.Cryptography;` no topo):

```cs
    // Same source and index always give the same id, so indexing again overwrites the points instead of duplicating them.
    // SHA-256 here is just a stable fingerprint, not security: the first 16 bytes become the Guid
    private static Guid CreateId(string source, int index)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{source}#{index}"));
        return new Guid(hash.AsSpan(0, 16));
    }
```

O mesmo arquivo na mesma posição gera sempre o mesmo id, e o `Upsert` passa a sobrescrever o ponto em vez de criar outro.

Limitação: se um documento perder uma seção, o chunk que sobrava continua no banco, porque ninguém o apaga. Sistemas reais resolvem isso apagando os pontos do documento antes de reindexá-lo; aqui não vale a complexidade.

## Testar de novo

A correção não remove os duplicados que já estão no banco, então as coleções precisam ser apagadas antes:

```bash
curl -X DELETE http://localhost:6333/collections/chunks-by-size
curl -X DELETE http://localhost:6333/collections/chunks-by-section

dotnet run --project src/RagSystems.App
dotnet run --project src/RagSystems.App
```

Agora as duas execuções mostram 14 e 24 pontos:

```text
chunks-by-size: 14 pontos
chunks-by-section: 24 pontos

Pergunta: Quantos dias de férias eu tenho?

--- chunks-by-size ---
[0,596] politica-ferias.md #0: # Política de Férias  ## Objetivo  Esta política estabelece as regras para concessão, solicitação e ...
[0,587] politica-ferias.md #2: té três períodos, desde que exista concordância entre colaborador e empresa.  Um dos períodos deve t...
[0,554] politica-ferias.md #3: sibilidade de converter até 10 dias em abono pecuniário.  A solicitação deve respeitar os prazos leg...

--- chunks-by-section ---
[0,621] politica-ferias.md #3: # Política de Férias  ## Fracionamento  As férias podem ser divididas em até três períodos, desde qu...
[0,620] politica-ferias.md #1: # Política de Férias  ## Direito a férias  Todos os colaboradores contratados sob o regime CLT possu...
[0,568] politica-ferias.md #4: # Política de Férias  ## Venda de férias  O colaborador pode converter até um terço do período de fé...
```

## O que os resultados ensinam

- Por seção, a resposta certa ("Direito a férias") ficou em 2º lugar, com 0,620, perdendo por um milésimo para "Fracionamento" (0,621), que também fala de dias de férias. A busca semântica mede parecença, não correção. É por isso que a busca traz um top 3, e não só o primeiro: no passo 6, o modelo de chat lê os três chunks e usa o que responde a pergunta.
- Por tamanho, a resposta está no chunk #0, mas misturada com "Objetivo" e com o começo de "Solicitação": o modelo de chat vai receber texto que não tem nada a ver com a pergunta.
- Os scores por seção são um pouco maiores (0,62 contra 0,60): vetores mais focados se aproximam mais da pergunta.

Vale testar outras perguntas trocando a variável `question`, como "Qual o valor do auxílio para home office?" ou "Com quanta antecedência preciso pedir férias?".

---

[← Passo 3: Embeddings](03-embeddings.md) · [Índice](README.md) · [Passo 5: Modelo de chat →](05-modelo-de-chat.md)
