# Codificando o projeto

## Program.cs: início do código

Primeira versão do `Program.cs`, para deixar de ter um "Hello, World!" e ter o código interagindo com o Ollama.

```cs
using Microsoft.Extensions.AI;
using OllamaSharp;

IEmbeddingGenerator<string, Embedding<float>> generator = new OllamaApiClient(
    new Uri("http://localhost:11434/"),
    "embeddinggemma:300m"
    );

// Pega essa frase e transforma em um vetor numérico
var vector = await generator.GenerateVectorAsync("O funcionário tem direito a 30 dias de férias.");

Console.WriteLine($"Dimensão: {vector.Length}");
```

### Testar

```bash
dotnet run --project src/RagSystems.App
```

### Onde estamos

```markdown
Pulamos direto para os embeddings
- Não fizemos a ingestão de arquivos (sem ingestão)
- Não fizemos quebra de um documento, pois a frase é fixa
- ✅ Fizemos um embedding funcionando com o Ollama (embeddinggemma:300m, 768 dimensões)
- Armazenamento vetorial não existe ainda, pois não chamamos o Qdrant
- Não fizemos busca
- Não fizemos geração

ingestão → chunking → [embeddings] → armazenamento vetorial → busca → geração
                          ↑ você está aqui (com uma frase fixa)
```

## Passo 1: Ingestão

### Models/SourceDocument.cs

O loader precisa devolver duas informações: o nome do arquivo e o conteúdo. Vale criarmos um modelo só para isso.

```cs
namespace RagSystems.App.Models;

/// <summary>
/// A file from the knowledge base, before chunking.
/// </summary>
public record SourceDocument(string Source, string Content);
```

### Services/DocumentLoader.cs

```cs
using RagSystems.App.Models;

namespace RagSystems.App.Services;

/// <summary>
/// Ingestion step: reads the knowledge base files from disk.
/// </summary>
public class DocumentLoader
{
    public async Task<IReadOnlyList<SourceDocument>> LoadAsync(string directory)
    {
        if (!Directory.Exists(directory))
        {
            throw new DirectoryNotFoundException(
                $"Knowledge base not found at '{Path.GetFullPath(directory)}'. Run the app from the repository root.");
        }

        // The file system doesn't guarantee an order; sorting keeps every run identical
        var files = Directory.GetFiles(directory, "*.md").Order();

        var documents = new List<SourceDocument>();
        foreach (var file in files)
        {
            var content = await File.ReadAllTextAsync(file);
            documents.Add(new SourceDocument(Path.GetFileName(file), content));
        }

        return documents;
    }
}
```

### Program.cs: ingestão

```cs
using Microsoft.Extensions.AI;
using OllamaSharp;
using RagSystems.App.Services;

var loader = new DocumentLoader();
var documents = await loader.LoadAsync("Documents");

foreach (var document in documents)
{
    Console.WriteLine($"{document.Source}: {document.Content.Length} caracteres");
}

IEmbeddingGenerator<string, Embedding<float>> generator = new OllamaApiClient(
    new Uri("http://localhost:11434/"),
    "embeddinggemma:300m"
    );

var vector = await generator.GenerateVectorAsync("O funcionário tem direito a 30 dias de férias.");

Console.WriteLine($"Dimensão: {vector.Length}");
```

### Testar o passo 1: ingestão

```bash
dotnet run --project src/RagSystems.App
```
