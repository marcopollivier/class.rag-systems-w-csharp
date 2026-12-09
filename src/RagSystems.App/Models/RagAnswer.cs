namespace RagSystems.App.Models;

/// <summary>
/// The generated answer together with the chunks it was based on, so the user can check the sources.
/// </summary>
public record RagAnswer(string Answer, IReadOnlyList<RetrievedChunk> Sources);
