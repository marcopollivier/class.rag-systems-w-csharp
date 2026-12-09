# Passo 0: Primeiro embedding

## Program.cs: início do código

Primeira versão do `Program.cs`, para deixar de ter um "Hello, World!" e ter o código interagindo com o Ollama.

```cs
using Microsoft.Extensions.AI;
using OllamaSharp;

IEmbeddingGenerator<string, Embedding<float>> generator = new OllamaApiClient(
    new Uri("http://localhost:11434/"),
    "embeddinggemma:300m"
    );

// Pega essa frase e transforma em um vetor numérico
var vector = await generator.GenerateVectorAsync("O funcionário tem direito a 30 dias de férias.");

Console.WriteLine($"Dimensão: {vector.Length}");
```

## Testar

```bash
dotnet run --project src/RagSystems.App
```

## Onde estamos

```markdown
Pulamos direto para os embeddings
- Não fizemos a ingestão de arquivos (sem ingestão)
- Não fizemos quebra de um documento, pois a frase é fixa
- ✅ Fizemos um embedding funcionando com o Ollama (embeddinggemma:300m, 768 dimensões)
- Armazenamento vetorial não existe ainda, pois não chamamos o Qdrant
- Não fizemos busca
- Não fizemos geração

ingestão → chunking → [embeddings] → armazenamento vetorial → busca → geração
                          ↑ você está aqui (com uma frase fixa)
```

---

[Índice](README.md) · [Passo 1: Ingestão →](01-ingestao.md)
