using Microsoft.Extensions.AI;
using OllamaSharp;
using RagSystems.App.Services;

var loader = new DocumentLoader();
var documents = await loader.LoadAsync("Documents");

var chunker = new TextChunker();
var chunksBySize = documents.SelectMany(document => chunker.ChunkBySize(document)).ToList();
var chunksBySection = documents.SelectMany(document => chunker.ChunkBySection(document)).ToList();

Console.WriteLine($"Por tamanho: {chunksBySize.Count} chunks");
Console.WriteLine($"Por seção: {chunksBySection.Count} chunks");

Console.WriteLine("\n--- Exemplo por tamanho ---");
Console.WriteLine(chunksBySize[1].Content);

Console.WriteLine("\n--- Exemplo por seção ---");
Console.WriteLine(chunksBySection[1].Content);

IEmbeddingGenerator<string, Embedding<float>> generator = new OllamaApiClient(
    new Uri("http://localhost:11434/"),
    "embeddinggemma:300m"
    );

var vector = await generator.GenerateVectorAsync("O funcionário tem direito a 30 dias de férias.");

Console.WriteLine($"Dimensão: {vector.Length}");
