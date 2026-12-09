# Passo 1: Ingestão

O primeiro passo do fluxo RAG: ler os documentos da base de conhecimento, em [`Documents/`](../../Documents). A ingestão só pega os arquivos e devolve o texto de cada um, junto com o nome do arquivo de onde ele veio. Ela ainda não quebra o texto em pedaços nem gera vetores.

## Models/SourceDocument.cs

O loader precisa devolver duas informações: o nome do arquivo e o conteúdo. Vale criarmos um modelo só para isso.

Um `record` em vez de uma tupla `(string, string)`: o nome do tipo deixa o fluxo claro (um `SourceDocument` vira vários `DocumentChunk` no passo 2), e o `Source` passa adiante até a resposta, permitindo dizer "isso está na `politica-ferias.md`".

```cs
namespace RagSystems.App.Models;

/// <summary>
/// A file from the knowledge base, before chunking.
/// </summary>
public record SourceDocument(string Source, string Content);
```

## Services/DocumentLoader.cs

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

O que vale entender:

- Caminho relativo a partir da raiz. O `dotnet run` não muda de pasta: `"Documents"` é procurado a partir de onde o comando foi executado. Rodando de outro lugar, a mensagem de erro mostra o caminho completo em que procurou, em vez de um "arquivo não encontrado" genérico.
- `.Order()`. Sem ordenar, a sequência dos arquivos pode variar entre sistemas operacionais. Com tudo determinístico, os resultados de uma execução batem com os da próxima, o que ajuda a comparar.
- `Path.GetFileName`. O `Source` guarda só `politica-ferias.md`, e não `/Users/.../Documents/politica-ferias.md`: funciona igual em qualquer máquina e serve para citar a fonte na resposta.
- `ReadAllTextAsync`. Mantém o código assíncrono até o fim. Lê o arquivo inteiro de uma vez, o que funciona bem para documentos pequenos como estes.
- Sem chunking aqui. Cada classe cuida de uma etapa do RAG: dá para trocar a estratégia de chunking no passo 2 sem mexer na leitura.

## Program.cs: ingestão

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

## Testar o passo 1: ingestão

```bash
dotnet run --project src/RagSystems.App
```

A saída lista as três políticas, com o número de caracteres de cada uma, seguidas de `Dimensão: 768`.

Para ver o erro tratado, rode a partir de outra pasta:

```bash
cd src && dotnet run --project RagSystems.App
```

A mensagem mostra o caminho completo em que o loader procurou, `.../src/Documents`.

---

[← Passo 0: Primeiro embedding](00-primeiro-embedding.md) · [Índice](README.md) · [Passo 2: Chunking →](02-chunking.md)
