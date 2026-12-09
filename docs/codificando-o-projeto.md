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

## Passo 2: Chunking

O embedding resume um texto inteiro num único vetor de 768 números. Se o texto é o documento todo, o vetor vira uma média de vários assuntos (férias, fracionamento, pagamento) e a busca perde precisão. Por isso cada documento é quebrado em chunks: pedaços pequenos o bastante para tratar de um assunto só.

Vamos implementar as duas estratégias e comparar os resultados:

```markdown
┌────────────┬───────────────────────────┬─────────────────────┬────────────────────────┐
│ Estratégia │        Como corta         │     Ponto forte     │      Ponto fraco       │
├────────────┼───────────────────────────┼─────────────────────┼────────────────────────┤
│ Por        │ janelas de N caracteres   │ funciona com        │ corta frases e         │
│ tamanho    │ com sobreposição          │ qualquer texto      │ palavras no meio       │
├────────────┼───────────────────────────┼─────────────────────┼────────────────────────┤
│ Por seção  │ a cada título ##          │ cada chunk é um     │ depende de o documento │
│            │                           │ assunto completo    │  ter estrutura         │
└────────────┴───────────────────────────┴─────────────────────┴────────────────────────┘
```

A comparação detalhada, com os cortes reais no `politica-ferias.md`, está em [Chunk por seção vs. por tamanho](conceitos/chunk-secao-vs-tamanho.md).

### Models/DocumentChunk.cs

Representa um pedaço de um documento que será transformado em embedding. `Source` e `Index` dizem de onde o chunk veio e em que posição estava no documento.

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

### Services/TextChunker.cs

```cs
using System.Text;
using RagSystems.App.Models;

namespace RagSystems.App.Services;

/// <summary>
/// Chunking step: splits a document into pieces small enough to embed one topic at a time.
/// </summary>
public class TextChunker
{
    public IReadOnlyList<DocumentChunk> ChunkBySize(SourceDocument document, int chunkSize = 500, int overlap = 100)
    {
        if (overlap >= chunkSize)
        {
            throw new ArgumentException("Overlap must be smaller than the chunk size, or the window never moves forward.", nameof(overlap));
        }

        var text = document.Content;
        var chunks = new List<DocumentChunk>();

        // Each window starts (chunkSize - overlap) characters after the previous one, so the end of
        // one chunk repeats at the start of the next and a sentence cut in half still appears whole somewhere
        for (var start = 0; start < text.Length; start += chunkSize - overlap)
        {
            var length = Math.Min(chunkSize, text.Length - start);
            chunks.Add(new DocumentChunk(Guid.NewGuid(), text.Substring(start, length), document.Source, chunks.Count));

            // Reached the end: another window would only repeat text already covered by the overlap
            if (start + length == text.Length)
            {
                break;
            }
        }

        return chunks;
    }

    public IReadOnlyList<DocumentChunk> ChunkBySection(SourceDocument document)
    {
        var lines = document.Content.Split('\n');

        // "## Pagamento" alone doesn't say which policy it belongs to;
        // repeating the document title keeps each chunk meaningful on its own
        var title = lines.FirstOrDefault(line => line.StartsWith("# "))?.Trim() ?? document.Source;

        var chunks = new List<DocumentChunk>();
        var section = new StringBuilder();

        foreach (var line in lines)
        {
            if (line.StartsWith("# "))
            {
                continue;
            }

            if (line.StartsWith("## "))
            {
                AddSection(chunks, document, title, section);
                section.Clear();
            }

            section.AppendLine(line);
        }

        AddSection(chunks, document, title, section);

        return chunks;
    }

    private static void AddSection(List<DocumentChunk> chunks, SourceDocument document, string title, StringBuilder section)
    {
        var content = section.ToString().Trim();
        if (content.Length == 0)
        {
            return;
        }

        chunks.Add(new DocumentChunk(Guid.NewGuid(), $"{title}\n\n{content}", document.Source, chunks.Count));
    }
}
```

O que vale entender:

- Tamanho em caracteres, não em tokens. O modelo de embedding conta tokens, mas para começar caracteres resolvem e não exigem um tokenizador. 500 caracteres em português dão uns 100 a 150 tokens, bem abaixo do limite de 2048.
- Sobreposição (`overlap`). Se uma frase for cortada no fim de um chunk, ela aparece inteira no começo do seguinte. Sem sobreposição, a informação ficaria partida entre dois pedaços e nenhum dos dois a teria completa.
- A validação `overlap >= chunkSize`. Sem ela, a janela anda zero ou para trás e o `for` nunca termina.
- O `break`. Sem ele, quando o texto acaba no meio de uma janela, sairia mais um chunk só com texto repetido. Exemplo: um texto de 880 caracteres geraria um terceiro chunk (do 800 ao 880) inteiramente contido no segundo.
- O título no começo de cada seção. Esse é o truque mais importante do passo. A pergunta "quando recebo o pagamento das férias?" precisa encontrar um chunk que fale de pagamento e também de férias. Sem o título, a seção "Pagamento" não menciona férias.
- `Guid.NewGuid()`. Gera um id novo a cada execução. Por enquanto não faz diferença, mas no passo 4 vai causar duplicação no Qdrant, e vamos ver isso acontecer na prática.

### Program.cs: chunking

O `foreach` que listava os documentos dá lugar às duas estratégias de chunking. O `SelectMany` junta numa lista só os chunks de todos os documentos.

```cs
using Microsoft.Extensions.AI;
using OllamaSharp;
using RagSystems.App.Services;

var loader = new DocumentLoader();
var documents = await loader.LoadAsync("Documents");

var chunker = new TextChunker();
var chunksBySize = documents.SelectMany(document => chunker.ChunkBySize(document)).ToList();
var chunksBySection = documents.SelectMany(document => chunker.ChunkBySection(document)).ToList();

Console.WriteLine($"Por tamanho: {chunksBySize.Count} chunks");
Console.WriteLine($"Por seção: {chunksBySection.Count} chunks");

Console.WriteLine("\n--- Exemplo por tamanho ---");
Console.WriteLine(chunksBySize[1].Content);

Console.WriteLine("\n--- Exemplo por seção ---");
Console.WriteLine(chunksBySection[1].Content);

IEmbeddingGenerator<string, Embedding<float>> generator = new OllamaApiClient(
    new Uri("http://localhost:11434/"),
    "embeddinggemma:300m"
    );

var vector = await generator.GenerateVectorAsync("O funcionário tem direito a 30 dias de férias.");

Console.WriteLine($"Dimensão: {vector.Length}");
```

### Testar o passo 2: chunking

```bash
dotnet run --project src/RagSystems.App
```

O chunk por tamanho começa no fim de um título cortado e termina no meio de uma palavra.
O chunk por seção traz um assunto completo, com o título do documento no começo.

## Passo 3: Embeddings

Até aqui o `Program.cs` gerava o vetor de uma frase fixa. Agora o código do Ollama vai para um serviço que gera os vetores de todos os chunks. O mesmo serviço também transforma a pergunta do usuário em vetor, que é o que o passo 4 vai precisar para comparar a pergunta com os chunks.

### Models/EmbeddedChunk.cs

Junta o chunk com o seu vetor: é o que vai ser gravado no banco vetorial.

```cs
namespace RagSystems.App.Models;

/// <summary>
/// A chunk paired with its embedding — what gets stored in the vector database.
/// </summary>
public record EmbeddedChunk(DocumentChunk Chunk, float[] Vector);
```

A alternativa seria devolver duas listas paralelas e confiar que o vetor da posição 5 é o do chunk da posição 5. Basta um erro de índice para gravar o texto de um chunk com o vetor de outro, e a busca passa a devolver o trecho errado sem nenhum aviso. Com o `EmbeddedChunk` não há como misturar.

### Services/EmbeddingService.cs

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

### Program.cs: embeddings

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

### Testar o passo 3: embeddings

```bash
dotnet run --project src/RagSystems.App
```

A quantidade de chunks continua a mesma do passo 2 (nenhum se perdeu no caminho) e tudo tem 768 dimensões. Os valores do vetor variam.
