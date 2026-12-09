# Passo 7: Testes

O fluxo RAG está completo, mas até aqui só foi conferido rodando o `Program.cs` e lendo a saída. Este passo troca o `UnitTest1` vazio, que veio do template do xUnit, por testes do `TextChunker`.

## Por que começar pelo TextChunker

- Ele não depende de nada externo: recebe texto e devolve chunks. Os testes rodam em milissegundos, sem Ollama nem Qdrant no ar.
- É onde estão as regras mais fáceis de quebrar sem perceber: a sobreposição, o `break` do fim, o título em cada seção e os ids determinísticos. Um erro em qualquer uma delas não derruba o programa — só piora a busca em silêncio.
- Os ids determinísticos protegem contra a duplicação do passo 4. Se alguém voltar a usar `Guid.NewGuid()`, um teste falha antes de o problema chegar ao Qdrant.

## tests/RagSystems.Tests/TextChunkerTests.cs

```cs
using RagSystems.App.Models;
using RagSystems.App.Services;

namespace RagSystems.Tests;

public class TextChunkerTests
{
    private readonly TextChunker _chunker = new();

    [Fact]
    public void ChunkBySize_OverlapNotSmallerThanChunkSize_Throws()
    {
        var document = new SourceDocument("test.md", new string('a', 1000));

        Assert.Throws<ArgumentException>(() => _chunker.ChunkBySize(document, chunkSize: 100, overlap: 100));
    }

    [Fact]
    public void ChunkBySize_ConsecutiveChunks_RepeatTheOverlap()
    {
        var document = new SourceDocument("test.md", Digits(1000));

        var chunks = _chunker.ChunkBySize(document, chunkSize: 500, overlap: 100);

        // The last 100 characters of one chunk are the first 100 of the next
        Assert.Equal(chunks[0].Content[^100..], chunks[1].Content[..100]);
    }

    [Fact]
    public void ChunkBySize_TextEndsInsideAWindow_DoesNotCreateAChunkMadeOnlyOfOverlap()
    {
        // 880 characters: windows at 0 and 400 already cover everything; a window at 800 would repeat text
        var text = Digits(880);
        var document = new SourceDocument("test.md", text);

        var chunks = _chunker.ChunkBySize(document, chunkSize: 500, overlap: 100);

        Assert.Equal(2, chunks.Count);
        Assert.EndsWith(text[^80..], chunks[^1].Content);
    }

    [Fact]
    public void ChunkBySection_CreatesOneChunkPerSection_WithTheDocumentTitle()
    {
        var document = new SourceDocument("politica.md", """
            # Política de Teste

            ## Prazo

            O prazo é de 30 dias.

            ## Pagamento

            O pagamento é feito em 10 dias úteis.
            """);

        var chunks = _chunker.ChunkBySection(document);

        Assert.Equal(2, chunks.Count);
        Assert.All(chunks, chunk => Assert.StartsWith("# Política de Teste", chunk.Content));
        Assert.Contains("O prazo é de 30 dias.", chunks[0].Content);
        Assert.DoesNotContain("Pagamento", chunks[0].Content);
        Assert.Contains("O pagamento é feito em 10 dias úteis.", chunks[1].Content);
    }

    [Fact]
    public void ChunkBySection_DocumentWithoutTitle_UsesTheSourceAsTitle()
    {
        var document = new SourceDocument("politica.md", "## Prazo\n\nO prazo é de 30 dias.");

        var chunks = _chunker.ChunkBySection(document);

        Assert.StartsWith("politica.md", Assert.Single(chunks).Content);
    }

    [Fact]
    public void Chunk_SameDocumentTwice_ProducesTheSameIds()
    {
        // Stable ids are what make indexing again overwrite the points in Qdrant instead of duplicating them
        var document = new SourceDocument("politica.md", "# Política\n\n## A\n\nTexto A.\n\n## B\n\nTexto B.");

        Assert.Equal(
            _chunker.ChunkBySection(document).Select(chunk => chunk.Id),
            _chunker.ChunkBySection(document).Select(chunk => chunk.Id));
        Assert.Equal(
            _chunker.ChunkBySize(document, chunkSize: 20, overlap: 5).Select(chunk => chunk.Id),
            _chunker.ChunkBySize(document, chunkSize: 20, overlap: 5).Select(chunk => chunk.Id));
    }

    [Fact]
    public void Chunk_DifferentPositions_ProduceDifferentIds()
    {
        var first = new SourceDocument("a.md", "# A\n\n## Um\n\nTexto.\n\n## Dois\n\nTexto.");
        var second = new SourceDocument("b.md", "# B\n\n## Um\n\nTexto.\n\n## Dois\n\nTexto.");

        var ids = _chunker.ChunkBySection(first)
            .Concat(_chunker.ChunkBySection(second))
            .Select(chunk => chunk.Id)
            .ToList();

        Assert.Equal(ids.Count, ids.Distinct().Count());
    }

    // "0123456789012..." — every position has a predictable character, so overlaps are easy to compare
    private static string Digits(int length)
    {
        return string.Concat(Enumerable.Range(0, length).Select(position => (char)('0' + position % 10)));
    }
}
```

O que vale entender:

- O nome de cada teste segue o padrão `Método_Cenário_ResultadoEsperado`. Quando um teste falha, o nome já diz o que quebrou, sem precisar abrir o código.
- Cada teste tem três blocos separados por linha em branco: monta o documento, chama o chunker e confere o resultado (*arrange, act, assert*).
- Os documentos de teste são pequenos e escritos no próprio teste, e não os arquivos de `Documents/`. Assim os testes não quebram quando alguém editar uma política, e cada um mostra exatamente o caso que está testando.
- O `Digits` gera `0123456789012...`: cada posição tem um caractere previsível, então dá para comparar o fim de um chunk com o começo do próximo.
- As verificações de seção usam `StartsWith` e `Contains` em vez de comparar o texto inteiro. O `AppendLine` usa a quebra de linha do sistema operacional (`\r\n` no Windows), e comparar o texto exato faria o teste passar no Mac e falhar no Windows.
- O `CreateId` é privado e não é testado diretamente: os testes conferem o comportamento que importa (o mesmo documento gera os mesmos ids, posições diferentes geram ids diferentes), e não como o id é calculado.

## Testar o passo 7: testes

```bash
dotnet test
```

```text
Aprovado!  – Com falha:     0, Aprovado:     7, Ignorado:     0, Total:     7, Duração: 17 ms - RagSystems.Tests.dll (net10.0)
```

## Testando os testes

Um teste que nunca falha não protege nada. Para conferir que cada um pega o problema que promete pegar, vale quebrar o `TextChunker` de propósito, rodar `dotnet test` e desfazer a mudança:

```text
┌─────────────────────────────────────┬────────────────────────────────────────────────────────────────────────┐
│ Sabotagem no TextChunker            │ Teste que falha                                                        │
├─────────────────────────────────────┼────────────────────────────────────────────────────────────────────────┤
│ Remover o break do ChunkBySize      │ ChunkBySize_TextEndsInsideAWindow_DoesNotCreateAChunkMadeOnlyOfOverlap │
├─────────────────────────────────────┼────────────────────────────────────────────────────────────────────────┤
│ Voltar para Guid.NewGuid()          │ Chunk_SameDocumentTwice_ProducesTheSameIds                             │
├─────────────────────────────────────┼────────────────────────────────────────────────────────────────────────┤
│ Tirar o título do começo das seções │ ChunkBySection_CreatesOneChunkPerSection_WithTheDocumentTitle          │
│                                     │ ChunkBySection_DocumentWithoutTitle_UsesTheSourceAsTitle               │
└─────────────────────────────────────┴────────────────────────────────────────────────────────────────────────┘
```

## O que ficou sem teste

O `EmbeddingService`, o `VectorStoreService` e o `RagService` dependem do Ollama e do Qdrant. Há dois caminhos para testá-los:

- **Testes de integração**: sobem o Qdrant e o Ollama e rodam o fluxo de verdade. Mais fiéis, porém lentos e dependentes do ambiente.
- **Dublês** (*fakes*): como o `EmbeddingService` recebe um `IEmbeddingGenerator` e o `RagService` recebe um `IChatClient`, um teste pode passar implementações falsas que devolvem vetores e respostas fixos. É mais uma vantagem de depender das interfaces do `Microsoft.Extensions.AI`, e não do `OllamaApiClient`.

Para a qualidade das respostas, nenhum dos dois substitui o golden set: as perguntas do passo 6, com a resposta esperada, rodadas a cada mudança no chunking ou no prompt. Ver [Quando usar (e quando não usar) RAG](../conceitos/quando-usar-rag.md#como-decidir).

---

[← Passo 6: Geração](06-geracao.md) · [Índice](README.md)
