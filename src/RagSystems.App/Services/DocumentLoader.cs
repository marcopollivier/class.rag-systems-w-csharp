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
