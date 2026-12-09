# Passo 6: Geração

O último passo do fluxo. A pergunta vira vetor (passo 3), a busca encontra os trechos mais parecidos (passo 4) e o modelo de chat (passo 5) recebe esses trechos junto com a pergunta para escrever a resposta. É a automação do segundo `curl` de [Vendo por que o RAG existe](../ambiente.md#vendo-por-que-o-rag-existe).

```text
pergunta → [embedding] → [busca no Qdrant] → trechos + pergunta → [modelo de chat] → resposta
```

## Models/RagAnswer.cs

A resposta gerada junto com os trechos que a embasaram, para quem lê poder conferir as fontes.

```cs
namespace RagSystems.App.Models;

/// <summary>
/// The generated answer together with the chunks it was based on, so the user can check the sources.
/// </summary>
public record RagAnswer(string Answer, IReadOnlyList<RetrievedChunk> Sources);
```

## Services/RagService.cs

```cs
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
```

O que vale entender:

- O `RagService` não fala com o Ollama nem com o Qdrant diretamente: ele orquestra os serviços dos passos anteriores e um `IChatClient`. Cada etapa continua na sua classe, e esta só define a ordem.
- Mensagem de sistema e mensagem do usuário. A de sistema traz as regras (o "como responder"), e a do usuário traz os trechos e a pergunta (o "o quê"). Separar as duas deixa claro para o modelo o que é instrução e o que é conteúdo.
- "Use apenas as informações dos trechos" e "diga que não encontrou". São essas duas frases que impedem o modelo de completar a resposta com o que ele "acha" saber. Sem elas, o RAG volta a ser o modelo chutando, só que com contexto.
- "Quando mais de uma regra se aplicar, inclua todas". Essa regra entrou depois de um teste: sem ela, a pergunta sobre a despesa de R$ 2.000,00 recebia só "O departamento financeiro", esquecendo a aprovação do gestor, mesmo com o trecho certo em mãos. A busca acertou e a geração errou: prompt também se ajusta testando.
- O nome do arquivo antes de cada trecho (`[politica-ferias.md]`) permite ao modelo citar a fonte.
- `Temperature = 0`. O modelo escolhe sempre a palavra mais provável, em vez de sortear entre as prováveis. Para RAG, a resposta deve repetir o documento, não ser criativa — e, de quebra, a mesma pergunta gera sempre a mesma resposta, o que facilita comparar resultados.
- O prompt em português. Código e identificadores seguem em inglês, mas o prompt é conteúdo para o modelo: com documentos e respostas em português, instruções em português funcionam melhor.

## Program.cs: geração

O `Program.cs` indexa os documentos como antes e, no lugar da comparação de buscas do passo 4, faz perguntas ao `RagService` usando a coleção por seção. A URI do Ollama virou uma variável, porque agora dois clientes a usam.

```cs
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
```

- `IChatClient` e `IEmbeddingGenerator` vêm do mesmo `OllamaApiClient`: o mesmo servidor, com o modelo e a interface do `Microsoft.Extensions.AI` mudando conforme o papel.
- As perguntas foram escolhidas para ter resposta exata nos documentos (prazos e valores), mais uma que não está em nenhuma política, para testar se o modelo admite que não sabe.

## Testar o passo 6: geração

```bash
dotnet run --project src/RagSystems.App
```

Saída esperada:

```text
Pergunta: Quantos dias de férias eu tenho?
Resposta: Todos os colaboradores contratados sob o regime CLT possuem direito a 30 dias de férias após cada período aquisitivo de 12 meses de trabalho, respeitando as disposições da legislação trabalhista brasileira. [politica-ferias.md]
Fontes: politica-ferias.md #3 (0,621), politica-ferias.md #1 (0,620), politica-ferias.md #4 (0,568)

Pergunta: Qual o prazo para pedir reembolso de uma despesa?
Resposta: O prazo para solicitar o reembolso é de até 30 dias corridos após a realização da despesa. (Arquivo: politica-reembolso.md)
Fontes: politica-reembolso.md #2 (0,739), politica-reembolso.md #6 (0,608), politica-reembolso.md #5 (0,599)

Pergunta: Qual o valor do auxílio para home office?
Resposta: O valor do auxílio para home office é de R$ 150,00 mensais, referente a internet e energia. (Arquivo: politica-home-office.md)
Fontes: politica-home-office.md #5 (0,558), politica-home-office.md #1 (0,461), politica-home-office.md #8 (0,447)

Pergunta: Quem precisa aprovar uma despesa de R$ 2.000,00?
Resposta: As seguintes aprovações são necessárias:

*   Aprovação pelo gestor responsável pelo centro de custo.
*   Aprovação do departamento financeiro, pois a despesa é superior a R$ 1.000,00.

Fonte: política-reembolso.md
Fontes: politica-reembolso.md #4 (0,650), politica-reembolso.md #3 (0,453), politica-reembolso.md #6 (0,416)

Pergunta: A empresa oferece plano de saúde?
Resposta: Não encontrei essa informação nas políticas.
Fontes: politica-home-office.md #8 (0,433), politica-ferias.md #6 (0,420), politica-home-office.md #5 (0,411)
```

O que observar:

- As quatro perguntas com resposta nos documentos foram respondidas corretamente, com valores exatos (30 dias, R$ 150,00, R$ 1.000,00).
- "Quantos dias de férias eu tenho?" foi respondida mesmo com "Direito a férias" em 2º lugar na busca: o modelo leu os três trechos e usou o que respondia. É o top 3 do passo 4 fazendo o seu papel.
- "A empresa oferece plano de saúde?" recebeu "Não encontrei essa informação nas políticas" — sem as regras do prompt, o modelo inventaria uma resposta genérica, como no `curl` sem contexto.
- A citação escrita pelo modelo nem sempre é fiel: em uma resposta ele escreveu `política-reembolso.md`, com acento, e cada resposta cita num formato diferente. Por isso a linha "Fontes" vem do código (`answer.Sources`), e não do texto gerado: o que o código mostra é o que a busca realmente encontrou.
- A primeira pergunta demora mais, porque o Ollama carrega o `gemma3:4b` na memória; as seguintes levam de 1 a 3 segundos.

---

[← Passo 5: Modelo de chat](05-modelo-de-chat.md) · [Índice](README.md) · [Passo 7: Testes →](07-testes.md)
