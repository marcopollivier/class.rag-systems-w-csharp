# Construindo o projeto

Como a solução foi criada, quais dependências ela usa e como o código vai ser organizado. Os passos reproduzem o projeto do zero e servem de referência para criar os seus.

Pré-requisito: o [ambiente](ambiente.md) configurado.

## 1. Solution e projetos

A solução base foi criada só com a CLI do .NET.

### Pasta, git e solution

```bash
mkdir class.rag-systems-w-csharp && cd class.rag-systems-w-csharp
git init
dotnet new gitignore
dotnet new sln -n RagSystems
```

No SDK 10 a solution é criada no formato novo `.slnx`, um XML curto e bem mais legível que o `.sln` antigo. Ela só agrupa projetos. Com um projeto só ela não é obrigatória, mas vale ter desde o começo.

### Projeto da aplicação

```bash
dotnet new console -n RagSystems.App -o src/RagSystems.App
dotnet sln add src/RagSystems.App
```

Troque `console` pelo template que você precisa: `webapi` para uma API HTTP, `worker` para um serviço em background, `classlib` para uma biblioteca. O `dotnet new list` mostra todos.

### Rodar

```bash
dotnet run --project src/RagSystems.App
```

Enquanto estiver desenvolvendo, use `dotnet watch --project src/RagSystems.App`. Ele recompila e reinicia o programa sempre que você salva um arquivo.

### Projeto de testes

```bash
dotnet new xunit -n RagSystems.Tests -o tests/RagSystems.Tests
dotnet sln add tests/RagSystems.Tests
dotnet add tests/RagSystems.Tests reference src/RagSystems.App
dotnet test
```

## 2. Dependências

```bash
dotnet add src/RagSystems.App package Microsoft.Extensions.AI --version 11.0.1
dotnet add src/RagSystems.App package OllamaSharp --version 5.5.2
dotnet add src/RagSystems.App package Qdrant.Client --version 1.20.0
dotnet build
```

| Pacote | Para quê |
| --- | --- |
| `Microsoft.Extensions.AI` | Abstrações padrão de IA no .NET: `IEmbeddingGenerator` (texto → vetor) e `IChatClient` (conversa com o LLM). O código depende dessas interfaces, não de um provedor específico. |
| `OllamaSharp` | Implementa essas interfaces falando com o Ollama local. Trocar por outro provedor (OpenAI, Azure etc.) não muda o resto do código. |
| `Qdrant.Client` | Client gRPC do Qdrant: criar coleções, gravar e buscar vetores. Versão casada com o servidor (`1.20.x`). |

Alguns pontos sobre esses comandos:

- **Rode da raiz, apontando o projeto.** Pacote é sempre instalado em um projeto (`.csproj`), nunca na solution. Da raiz, sem informar o projeto, o `dotnet add package` falha com *"Não foi possível encontrar nenhum projeto"*.
- **Sempre com `--version`.** Sem ela, cada pessoa recebe a versão mais nova do dia e o projeto deixa de ser reproduzível. Quem só clona o repositório nem precisa desses comandos: as versões já estão no `.csproj` e o `dotnet build` restaura tudo.
- **Conflito de versão esperado.** O `OllamaSharp` 5.5.2 pede `Microsoft.Extensions.AI.Abstractions` ≥ 10.8.0 e o `Microsoft.Extensions.AI` 11.0.1 pede 11.0.1. O NuGet resolve para a maior (11.0.1), que satisfaz os dois. Compilar não prova compatibilidade em tempo de execução — a primeira chamada real ao Ollama é o teste definitivo.
- **Os testes não precisam dos pacotes.** O `RagSystems.Tests` referencia o `RagSystems.App` e herda as dependências dele.

Para conferir o que ficou instalado e se há vulnerabilidades conhecidas:

```bash
dotnet list src/RagSystems.App package
dotnet list src/RagSystems.App package --vulnerable
```

## 3. Arquitetura da solução

### Base de conhecimento

Os documentos que o RAG vai pesquisar ficam em [`Documents/`](../Documents), na raiz do repositório — políticas de RH fictícias:

```text
Documents/
├── politica-ferias.md
├── politica-home-office.md
└── politica-reembolso.md
```

Ficam fora do projeto C# de propósito: são **dados, não código**. Dá para trocar a base de conhecimento sem mexer na aplicação, e outros projetos (uma API, por exemplo) podem usar os mesmos documentos.

Os documentos foram escritos para facilitar os testes do RAG:

- **Seções com `##`** — permitem comparar chunking por tamanho com chunking por seção.
- **Fatos específicos** (prazos, valores, quantidades) — perguntas com resposta exata mostram se a busca trouxe o trecho certo e se o modelo inventou algo.

### Aplicação

Estrutura de pastas da aplicação, construída passo a passo em [Codificando o projeto](codificando-o-projeto/):

```text
src/RagSystems.App/
│
├── Models/
│   ├── SourceDocument.cs           # um arquivo da base de conhecimento, antes do chunking
│   ├── DocumentChunk.cs            # um pedaço de documento + metadados
│   ├── EmbeddedChunk.cs            # um chunk + o seu vetor
│   ├── RetrievedChunk.cs           # trecho devolvido pela busca + score
│   └── RagAnswer.cs                # resposta gerada + trechos usados como fonte
│
├── Services/
│   ├── DocumentLoader.cs           # ingestão: lê os documentos
│   ├── TextChunker.cs              # chunking: quebra o texto em pedaços
│   ├── EmbeddingService.cs         # embeddings: texto → vetor (Ollama)
│   ├── VectorStoreService.cs       # armazenamento e busca vetorial (Qdrant)
│   └── RagService.cs               # orquestra busca + geração da resposta
│
└── Program.cs
```

Cada serviço corresponde a uma etapa do fluxo RAG:

| Etapa | Serviço |
| --- | --- |
| Ingestão | `DocumentLoader` |
| Chunking | `TextChunker` |
| Embeddings | `EmbeddingService` |
| Armazenamento vetorial e busca | `VectorStoreService` |
| Geração da resposta | `RagService` |
