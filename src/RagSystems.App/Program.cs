using Microsoft.Extensions.AI;
using OllamaSharp;
using Qdrant.Client;
using RagSystems.App.Services;

const string BySizeCollection = "chunks-by-size";
const string BySectionCollection = "chunks-by-section";

var loader = new DocumentLoader();
var documents = await loader.LoadAsync("Documents");

var chunker = new TextChunker();
var chunksBySize = documents.SelectMany(document => chunker.ChunkBySize(document)).ToList();
var chunksBySection = documents.SelectMany(document => chunker.ChunkBySection(document)).ToList();

IEmbeddingGenerator<string, Embedding<float>> generator = new OllamaApiClient(
    new Uri("http://localhost:11434/"),
    "embeddinggemma:300m"
    );
var embeddingService = new EmbeddingService(generator);

var embeddedBySize = await embeddingService.EmbedChunksAsync(chunksBySize);
var embeddedBySection = await embeddingService.EmbedChunksAsync(chunksBySection);

// 6334 is the gRPC port, the protocol Qdrant.Client speaks (6333 is REST + dashboard)
var vectorStore = new VectorStoreService(new QdrantClient("localhost", 6334));

var vectorSize = embeddedBySection[0].Vector.Length;
await vectorStore.CreateCollectionIfMissingAsync(BySizeCollection, vectorSize);
await vectorStore.CreateCollectionIfMissingAsync(BySectionCollection, vectorSize);

await vectorStore.UpsertAsync(BySizeCollection, embeddedBySize);
await vectorStore.UpsertAsync(BySectionCollection, embeddedBySection);

Console.WriteLine($"{BySizeCollection}: {await vectorStore.CountAsync(BySizeCollection)} pontos");
Console.WriteLine($"{BySectionCollection}: {await vectorStore.CountAsync(BySectionCollection)} pontos");

var question = "Quantos dias de férias eu tenho?";
var questionVector = await embeddingService.EmbedAsync(question);
Console.WriteLine($"\nPergunta: {question}");

foreach (var collection in new[] { BySizeCollection, BySectionCollection })
{
    Console.WriteLine($"\n--- {collection} ---");

    var results = await vectorStore.SearchAsync(collection, questionVector);
    foreach (var result in results)
    {
        Console.WriteLine($"[{result.Score:F3}] {result.Source} #{result.Index}: {Preview(result.Content)}");
    }
}

// One line per result: line breaks removed and long text cut, just enough to recognize the chunk
static string Preview(string text)
{
    var singleLine = text.ReplaceLineEndings(" ");
    return singleLine.Length <= 100 ? singleLine : singleLine[..100] + "...";
}
