using Qdrant.Client;
using Qdrant.Client.Grpc;
using RagSystems.App.Models;

namespace RagSystems.App.Services;

/// <summary>
/// Vector storage and search step: keeps chunks and their vectors in Qdrant and finds the closest ones to a question.
/// </summary>
public class VectorStoreService
{
    private readonly QdrantClient _client;

    public VectorStoreService(QdrantClient client)
    {
        _client = client;
    }

    public async Task CreateCollectionIfMissingAsync(string collectionName, int vectorSize)
    {
        if (await _client.CollectionExistsAsync(collectionName))
        {
            return;
        }

        // Cosine compares the direction of the vectors, not their length — what matters for meaning
        await _client.CreateCollectionAsync(collectionName, new VectorParams
        {
            Size = (ulong)vectorSize,
            Distance = Distance.Cosine,
        });
    }

    public async Task UpsertAsync(string collectionName, IReadOnlyList<EmbeddedChunk> embeddedChunks)
    {
        var points = embeddedChunks.Select(embedded => new PointStruct
        {
            Id = embedded.Chunk.Id,
            Vectors = embedded.Vector,
            // The payload travels with the vector, so a search hit already brings the text to show
            Payload =
            {
                ["content"] = embedded.Chunk.Content,
                ["source"] = embedded.Chunk.Source,
                ["index"] = embedded.Chunk.Index,
            },
        }).ToList();

        await _client.UpsertAsync(collectionName, points);
    }

    public async Task<ulong> CountAsync(string collectionName)
    {
        return await _client.CountAsync(collectionName);
    }

    public async Task<IReadOnlyList<RetrievedChunk>> SearchAsync(string collectionName, float[] queryVector, int limit = 3)
    {
        var points = await _client.QueryAsync(collectionName, query: queryVector, limit: (ulong)limit, payloadSelector: true);

        return points
            .Select(point => new RetrievedChunk(
                point.Payload["content"].StringValue,
                point.Payload["source"].StringValue,
                (int)point.Payload["index"].IntegerValue,
                point.Score))
            .ToList();
    }
}
