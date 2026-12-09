using System.Security.Cryptography;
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
            chunks.Add(new DocumentChunk(CreateId(document.Source, chunks.Count), text.Substring(start, length), document.Source, chunks.Count));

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

        chunks.Add(new DocumentChunk(CreateId(document.Source, chunks.Count), $"{title}\n\n{content}", document.Source, chunks.Count));
    }

    // Same source and index always give the same id, so indexing again overwrites the points instead of duplicating them.
    // SHA-256 here is just a stable fingerprint, not security: the first 16 bytes become the Guid
    private static Guid CreateId(string source, int index)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{source}#{index}"));
        return new Guid(hash.AsSpan(0, 16));
    }
}
