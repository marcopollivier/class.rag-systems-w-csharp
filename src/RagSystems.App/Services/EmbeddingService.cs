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
