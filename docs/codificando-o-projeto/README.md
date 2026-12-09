# Codificando o projeto

O código da aplicação passo a passo, seguindo o fluxo RAG, com o porquê de cada decisão. Cada passo compila e roda sozinho: digite o código, rode e confira a saída antes de seguir para o próximo.

Pré-requisitos: o [ambiente](../ambiente.md) configurado e a [solution criada](../construindo-o-projeto.md).

```text
ingestão → chunking → embeddings → armazenamento vetorial → busca → geração
```

| Passo | O que acontece |
| --- | --- |
| [0. Primeiro embedding](00-primeiro-embedding.md) | O `Program.cs` deixa de ser um "Hello, World!" e gera o vetor de uma frase fixa com o Ollama. |
| [1. Ingestão](01-ingestao.md) | `DocumentLoader` lê os documentos de `Documents/`. |
| [2. Chunking](02-chunking.md) | `TextChunker` quebra os documentos em pedaços, por tamanho e por seção. |
| [3. Embeddings](03-embeddings.md) | `EmbeddingService` transforma os chunks e a pergunta em vetores. |
| [4. Armazenamento e busca](04-armazenamento-e-busca.md) | `VectorStoreService` grava os chunks no Qdrant e busca os mais parecidos com a pergunta. |
| [5. Modelo de chat](05-modelo-de-chat.md) | Escolha e instalação do `gemma3:4b`, o modelo que vai escrever a resposta. |
| [6. Geração](06-geracao.md) | `RagService` junta busca e modelo de chat: a pergunta recebe uma resposta baseada nos documentos. |
| [7. Testes](07-testes.md) | Testes do `TextChunker` no lugar do `UnitTest1` vazio, e como conferir que eles pegam os erros que prometem pegar. |

Conceitos que merecem mais espaço do que um passo comporta ficam em [`docs/conceitos/`](../conceitos/).
