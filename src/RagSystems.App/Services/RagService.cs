using System.Text;
using Microsoft.Extensions.AI;
using RagSystems.App.Models;

namespace RagSystems.App.Services;

/// <summary>
/// Generation step: retrieves the chunks closest to the question and asks the chat model to answer from them.
/// </summary>
public class RagService
{
    // The prompt is in Portuguese because the documents and the expected answers are
    private const string SystemPrompt = """
        Você responde perguntas sobre as políticas internas da empresa.
        Use apenas as informações dos trechos fornecidos.
        Se a resposta não estiver nos trechos, diga que não encontrou essa informação nas políticas.
        Quando mais de uma regra dos trechos se aplicar à pergunta, inclua todas na resposta.
        Responda em português, de forma direta, e diga de qual arquivo a informação veio.
        """;

    private readonly EmbeddingService _embeddingService;
    private readonly VectorStoreService _vectorStore;
    private readonly IChatClient _chatClient;

    public RagService(EmbeddingService embeddingService, VectorStoreService vectorStore, IChatClient chatClient)
    {
        _embeddingService = embeddingService;
        _vectorStore = vectorStore;
        _chatClient = chatClient;
    }

    public async Task<RagAnswer> AskAsync(string collectionName, string question, int limit = 3)
    {
        var questionVector = await _embeddingService.EmbedAsync(question);
        var chunks = await _vectorStore.SearchAsync(collectionName, questionVector, limit);

        List<ChatMessage> messages =
        [
            new(ChatRole.System, SystemPrompt),
            new(ChatRole.User, BuildUserPrompt(question, chunks)),
        ];

        // Temperature 0: always pick the most likely word — the answer should repeat the documents, not get creative
        var response = await _chatClient.GetResponseAsync(messages, new ChatOptions { Temperature = 0 });

        return new RagAnswer(response.Text, chunks);
    }

    private static string BuildUserPrompt(string question, IReadOnlyList<RetrievedChunk> chunks)
    {
        var prompt = new StringBuilder();
        prompt.AppendLine("Trechos:");

        foreach (var chunk in chunks)
        {
            prompt.AppendLine();
            prompt.AppendLine($"[{chunk.Source}]");
            prompt.AppendLine(chunk.Content);
        }

        prompt.AppendLine();
        prompt.AppendLine($"Pergunta: {question}");

        return prompt.ToString();
    }
}
