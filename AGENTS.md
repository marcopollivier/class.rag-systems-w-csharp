# AGENTS.md

Instruções para agentes de IA (Claude Code, Copilot, Codex, Cursor etc.) que trabalham neste
repositório. É a fonte única de verdade — ferramentas específicas apenas apontam para cá
(ex.: `CLAUDE.md` importa este arquivo).

## Sobre o projeto

Repositório base da aula **Sistemas RAG (Retrieval-Augmented Generation) com C#/.NET**.
O código é material didático: será lido, digitado e alterado por alunos durante a aula.
Clareza vale mais do que esperteza.

## Idioma

- Conteúdo para pessoas (README, docs de aula, PRs, explicações): **português (pt-BR)**.
- Código, identificadores, mensagens de log e commits: **inglês**.

## Stack e ambiente

- **.NET 10 (LTS)**, fixado em `global.json` (`rollForward: latestFeature`).
- Toolchain via [`mise`](https://mise.jdx.dev): `mise install` na raiz instala o SDK de `mise.toml`.
  Não instale runtimes globalmente por fora.
- Containers: docker ou podman — verifique qual existe na máquina antes de assumir.
- Nullable habilitado e async até o fim (sem `.Result`/`.Wait()`).
- Solution `RagSystems.slnx`: app em `src/RagSystems.App`, testes (xUnit) em `tests/RagSystems.Tests`.
- Dependências de RAG com versão fixada no `.csproj`: `Microsoft.Extensions.AI`, `OllamaSharp`,
  `Qdrant.Client`. Ao adicionar pacotes, use sempre `--version`.

## Serviços locais

| Serviço | Endereço | Como sobe |
| --- | --- | --- |
| Qdrant 1.20.3 | REST/dashboard `localhost:6333`, gRPC `localhost:6334` | `docker compose up -d` |
| Ollama | `localhost:11434` | app nativo (não usar container no macOS: sem GPU) |

- Modelo de embedding: `embeddinggemma:300m` — vetores de **768** dimensões, contexto de 2048 tokens.
- Modelo de chat: `gemma3:4b` — 3.9B parâmetros, contexto de 128K tokens, responde sem etapa de raciocínio.
- Versões de servidor, imagem e modelo são fixadas de propósito (nada de `latest`): client e
  servidor do Qdrant precisam casar, e trocar o modelo de embedding invalida coleções já indexadas.
- Detalhes em [`docs/ambiente.md`](docs/ambiente.md) e [`docs/construindo-o-projeto.md`](docs/construindo-o-projeto.md).
- O código é documentado passo a passo em [`docs/codificando-o-projeto/`](docs/codificando-o-projeto/), um arquivo por passo (`NN-slug.md`, listado no `README.md` da pasta); aprofundamentos de conceitos ficam em `docs/conceitos/` e atividades para os alunos em `docs/exercicios/`. Ao mudar o código de uma etapa, mantenha o arquivo do passo correspondente em sincronia.

## Comandos

```bash
dotnet build
dotnet test
dotnet format --verify-no-changes
```

Antes de declarar uma tarefa concluída, rode os três e reporte falhas com o output.

## Convenções de git

- Uma branch por escopo, criada a partir da `main` atualizada. Nada de commit direto na `main`.
- Commits em [Conventional Commits](https://www.conventionalcommits.org/) (`feat:`, `fix:`,
  `docs:`, `refactor:`, `test:`, `chore:`), pequenos e coesos.
- Toda mudança entra via Pull Request (`gh pr create`).
- Só commite / abra PR quando a pessoa pedir.

## Princípios didáticos

- Passos pequenos: cada etapa da aula deve compilar e rodar sozinha.
- Prefira código explícito a abstrações prematuras; o aluno precisa enxergar o fluxo
  RAG (ingestão → chunking → embeddings → armazenamento vetorial → busca → geração).
- Comentário explica o **porquê** (decisão, trade-off), não o quê.
- Siga o estilo de `.editorconfig` e os padrões já existentes antes de introduzir libs novas.

## Segurança

- **Nunca** commite segredos. Chaves de LLM/embedding vêm de variável de ambiente ou
  `dotnet user-secrets`; use `.env.example` para documentar as variáveis.
- Valide input e use queries parametrizadas ao falar com bancos (inclusive vetoriais).

## Skills disponíveis

Skills ficam em `.claude/skills/<nome>/SKILL.md` (formato Markdown + frontmatter, legível por
qualquer agente):

- `dotnet-check` — format, build e testes antes de dar algo como pronto.
- `open-pr` — branch, commit convencional, push e PR.
- `lesson-step` — planejar/documentar uma etapa da aula em `docs/aulas/`.
