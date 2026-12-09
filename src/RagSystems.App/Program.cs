using Microsoft.Extensions.AI;
using OllamaSharp;
using Qdrant.Client;
using RagSystems.App.Services;

const string BySizeCollection = "chunks-by-size";
const string BySectionCollection = "chunks-by-section";

var ollamaUri = new Uri("http://localhost:11434/");

var loader = new DocumentLoader();
var documents = await loader.LoadAsync("Documents");

var chunker = new TextChunker();
var chunksBySize = documents.SelectMany(document => chunker.ChunkBySize(document)).ToList();
var chunksBySection = documents.SelectMany(document => chunker.ChunkBySection(document)).ToList();

IEmbeddingGenerator<string, Embedding<float>> generator = new OllamaApiClient(ollamaUri, "embeddinggemma:300m");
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

// Same Ollama server, different model: one interface for vectors, another for conversation
IChatClient chatClient = new OllamaApiClient(ollamaUri, "gemma3:4b");
var ragService = new RagService(embeddingService, vectorStore, chatClient);

string[] questions =
[
    "Quantos dias de férias eu tenho?",
    "Qual o prazo para pedir reembolso de uma despesa?",
    "Qual o valor do auxílio para home office?",
    "Quem precisa aprovar uma despesa de R$ 2.000,00?",
    "A empresa oferece plano de saúde?",
];

foreach (var question in questions)
{
    var answer = await ragService.AskAsync(BySectionCollection, question);

    Console.WriteLine($"\nPergunta: {question}");
    Console.WriteLine($"Resposta: {answer.Answer.Trim()}");
    Console.WriteLine($"Fontes: {string.Join(", ", answer.Sources.Select(source => $"{source.Source} #{source.Index} ({source.Score:F3})"))}");
}
