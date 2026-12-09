using System.Globalization;
using Microsoft.Extensions.AI;
using OllamaSharp;
using RagSystems.App.Services;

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

Console.WriteLine($"Por tamanho: {embeddedBySize.Count} chunks com vetor");
Console.WriteLine($"Por seção: {embeddedBySection.Count} chunks com vetor");

var sample = embeddedBySection[0];
// Invariant culture: in pt-BR "F3" would print "0,019", clashing with the comma between values
var firstValues = string.Join(", ", sample.Vector.Take(5).Select(value => value.ToString("F3", CultureInfo.InvariantCulture)));
Console.WriteLine($"{sample.Chunk.Source} #{sample.Chunk.Index}: {sample.Vector.Length} dimensões [{firstValues}, ...]");

var questionVector = await embeddingService.EmbedAsync("Quantos dias de férias eu tenho?");
Console.WriteLine($"Pergunta: {questionVector.Length} dimensões");
