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
