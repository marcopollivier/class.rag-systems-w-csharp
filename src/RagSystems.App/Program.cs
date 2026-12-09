using Microsoft.Extensions.AI;
using OllamaSharp;

IEmbeddingGenerator<string, Embedding<float>> generator = new OllamaApiClient(new Uri("http://localhost:11434/"), "embeddinggemma:300m");

var vector = await generator.GenerateVectorAsync("O funcionário tem direito a 30 dias de férias.");

Console.WriteLine($"Dimensão: {vector.Length}");
