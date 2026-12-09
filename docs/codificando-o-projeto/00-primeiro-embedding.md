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

O que vale entender:

- O que é um embedding. Um vetor de números que representa o significado de um texto: textos com significado parecido geram vetores próximos, mesmo sem palavras em comum. A demonstração com `curl` em [Vendo um embedding na prática](../ambiente.md#vendo-um-embedding-na-prática) mostra isso com números.
- A variável é declarada como `IEmbeddingGenerator<string, Embedding<float>>`, e não como `OllamaApiClient`. O código depende da interface do `Microsoft.Extensions.AI`, e o Ollama aparece só no `new`: trocar de provedor muda essa linha e mais nada. O `EmbeddingService` do passo 3 segue o mesmo princípio.
- A tag `embeddinggemma:300m`, e não `latest`. O vetor depende do modelo que o gerou: se o modelo mudar, os vetores já gravados deixam de ser comparáveis com os novos.
- A dimensão é sempre 768, seja a frase curta ou longa. É um número fixo do modelo, e é ele que a coleção do Qdrant vai exigir no passo 4.
- O `await`. Gerar o vetor é uma chamada HTTP ao Ollama, então o código espera a resposta sem travar a thread. Com top-level statements, o `Program.cs` pode usar `await` direto, sem declarar um `Main`.

## Testar

```bash
dotnet run --project src/RagSystems.App
```

A saída é `Dimensão: 768`. A primeira execução demora um pouco mais porque o Ollama carrega o modelo na memória.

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
