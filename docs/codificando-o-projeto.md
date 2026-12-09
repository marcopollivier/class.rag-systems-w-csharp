# Codificando o projeto

## Program.cs: início do código

Primeira versão do `Program.cs`, para deixar de ter um "Hello, World!" e ter o código interagindo com o Ollama.

```cs
using Microsoft.Extensions.AI;
using OllamaSharp;

IEmbeddingGenerator<string, Embedding<float>> generator = new OllamaApiClient(new Uri("http://localhost:11434/"), "embeddinggemma:300m");

var vector = await generator.GenerateVectorAsync("O funcionário tem direito a 30 dias de férias.");

Console.WriteLine($"Dimensão: {vector.Length}");
```

## Modelos

### Models/DocumentChunk.cs

Representa um pedaço de um documento que será transformado em embedding.

```cs
namespace RagSystems.App.Models;

/// <summary>
/// A piece of a source document, small enough to fit the embedding model's
/// context window (2048 tokens for embeddinggemma).
/// </summary>
public record DocumentChunk(
    Guid Id,
    string Content,
    string Source,
    int Index
);
```

### Models/RetrievedChunk.cs

Representa um trecho recuperado pelo banco vetorial, incluindo sua pontuação de similaridade.

```cs
namespace RagSystems.App.Models;

public record RetrievedChunk(
    string Content,
    string Source,
    int Index,
    float Score
);
```
