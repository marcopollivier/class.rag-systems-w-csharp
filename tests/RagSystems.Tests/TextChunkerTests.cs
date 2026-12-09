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
