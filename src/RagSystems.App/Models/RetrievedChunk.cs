namespace RagSystems.App.Models;

public record RetrievedChunk(
    string Content,
    string Source,
    int Index,
    float Score
);
