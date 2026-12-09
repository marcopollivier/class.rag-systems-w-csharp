# Passo 3: Embeddings

Até aqui o `Program.cs` gerava o vetor de uma frase fixa. Agora o código do Ollama vai para um serviço que gera os vetores de todos os chunks. O mesmo serviço também transforma a pergunta do usuário em vetor, que é o que o passo 4 vai precisar para comparar a pergunta com os chunks.

## Models/EmbeddedChunk.cs

Junta o chunk com o seu vetor: é o que vai ser gravado no banco vetorial.

```cs
namespace RagSystems.App.Models;

/// <summary>
/// A chunk paired with its embedding — what gets stored in the vector database.
/// </summary>
public record EmbeddedChunk(DocumentChunk Chunk, float[] Vector);
```

A alternativa seria devolver duas listas paralelas e confiar que o vetor da posição 5 é o do chunk da posição 5. Basta um erro de índice para gravar o texto de um chunk com o vetor de outro, e a busca passa a devolver o trecho errado sem nenhum aviso. Com o `EmbeddedChunk` não há como misturar.

## Services/EmbeddingService.cs

```cs
using Microsoft.Extensions.AI;
using RagSystems.App.Models;

namespace RagSystems.App.Services;

/// <summary>
/// Embedding step: turns text into vectors with whatever model the generator points to.
/// </summary>
public class EmbeddingService
{
    private readonly IEmbeddingGenerator<string, Embedding<float>> _generator;

    public EmbeddingService(IEmbeddingGenerator<string, Embedding<float>> generator)
    {
        _generator = generator;
    }

    public async Task<float[]> EmbedAsync(string text)
    {
        var vector = await _generator.GenerateVectorAsync(text);
        return vector.ToArray();
    }

    public async Task<IReadOnlyList<EmbeddedChunk>> EmbedChunksAsync(IReadOnlyList<DocumentChunk> chunks)
    {
        // One request for the whole batch instead of one per chunk; vectors come back in the same order
        var embeddings = await _generator.GenerateAsync(chunks.Select(chunk => chunk.Content));

        if (embeddings.Count != chunks.Count)
        {
            throw new InvalidOperationException(
                $"Expected {chunks.Count} embeddings but got {embeddings.Count}; chunks and vectors would be mismatched.");
        }

        return chunks
            .Zip(embeddings, (chunk, embedding) => new EmbeddedChunk(chunk, embedding.Vector.ToArray()))
            .ToList();
    }
}
```

O que vale entender:

- O serviço recebe um `IEmbeddingGenerator`, não um `OllamaApiClient`. Ele não sabe que o Ollama existe: trocar por OpenAI ou Azure muda só a linha do `Program.cs` que cria o gerador. É para isso que serve o `Microsoft.Extensions.AI`.
- O gerador vem pelo construtor. Quem cria o `EmbeddingService` decide qual gerador usar, e não o próprio serviço. Isso é injeção de dependência, sem nenhum framework.
- Uma requisição para todos os chunks. O `GenerateAsync` com uma lista manda tudo de uma vez para o Ollama: com 24 chunks, 1 requisição HTTP em vez de 24. Numa base com milhares de documentos, o envio seria em lotes de algumas centenas.
- A checagem do `Count` antes do `Zip`. O `Zip` junta duas listas posição a posição e, se uma for menor, descarta o resto em silêncio. Sem a checagem, uma resposta incompleta viraria chunks faltando no banco, sem erro nenhum.
- `.ToArray()`. O `Microsoft.Extensions.AI` devolve o vetor como `ReadOnlyMemory<float>`, uma visão somente leitura de um bloco de memória. Converter para `float[]` deixa o tipo mais familiar, e é com ele que os vetores vão para o Qdrant no passo 4.
- `_generator` com underscore. É a convenção de campos privados definida no `.editorconfig` do projeto.

## Program.cs: embeddings

O código do Ollama sai do fim do arquivo e passa a alimentar o serviço. Os exemplos de chunk do passo 2 já cumpriram o seu papel e saem também, para a saída não ficar poluída.

```cs
using System.Globalization;
using Microsoft.Extensions.AI;
using OllamaSharp;
using RagSystems.App.Services;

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

Console.WriteLine($"Por tamanho: {embeddedBySize.Count} chunks com vetor");
Console.WriteLine($"Por seção: {embeddedBySection.Count} chunks com vetor");

var sample = embeddedBySection[0];
// Invariant culture: in pt-BR "F3" would print "0,019", clashing with the comma between values
var firstValues = string.Join(", ", sample.Vector.Take(5).Select(value => value.ToString("F3", CultureInfo.InvariantCulture)));
Console.WriteLine($"{sample.Chunk.Source} #{sample.Chunk.Index}: {sample.Vector.Length} dimensões [{firstValues}, ...]");

var questionVector = await embeddingService.EmbedAsync("Quantos dias de férias eu tenho?");
Console.WriteLine($"Pergunta: {questionVector.Length} dimensões");
```

A pergunta ainda não é usada para buscar nada. Ela está aí para mostrar que pergunta e chunks viram vetores do mesmo tamanho, gerados pelo mesmo modelo: é isso que permite compará-los no passo 4.

O `CultureInfo.InvariantCulture` no `ToString` evita uma pegadinha: numa máquina em pt-BR, `"F3"` escreve `0,019` com vírgula, e a lista de valores, que também é separada por vírgula, fica ilegível (`-0,019, -0,030`). Com a cultura invariante sai sempre `-0.019, -0.030`.

## Testar o passo 3: embeddings

```bash
dotnet run --project src/RagSystems.App
```

A quantidade de chunks continua a mesma do passo 2 (nenhum se perdeu no caminho) e tudo tem 768 dimensões. Os valores do vetor variam.

---

[← Passo 2: Chunking](02-chunking.md) · [Índice](README.md) · [Passo 4: Armazenamento e busca →](04-armazenamento-e-busca.md)
