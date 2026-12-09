namespace RagSystems.App.Models;

/// <summary>
/// A file from the knowledge base, before chunking.
/// </summary>
public record SourceDocument(string Source, string Content);
