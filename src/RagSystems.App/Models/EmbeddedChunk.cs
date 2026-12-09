namespace RagSystems.App.Models;

/// <summary>
/// A chunk paired with its embedding — what gets stored in the vector database.
/// </summary>
public record EmbeddedChunk(DocumentChunk Chunk, float[] Vector);
