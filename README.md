# class.rag-systems-w-csharp
Projeto base de utilização de RAG com C#.Net

## Sobre

Repositório base da aula de **Sistemas RAG (Retrieval-Augmented Generation) com C#/.NET**. Ao longo da aula vamos construir, passo a passo, um fluxo RAG completo, rodando 100% local: modelos de IA no [Ollama](https://ollama.com) e banco vetorial no [Qdrant](https://qdrant.tech).

> Por enquanto o repositório contém a configuração do ambiente, dos agentes de IA e a solução base (console + testes) com as dependências de RAG. O código de RAG será adicionado nas próximas etapas.

## Pré-requisitos

- **.NET 10 (LTS)** — versão fixada em [`global.json`](global.json) (aceita qualquer `10.0.x` mais recente).
- **git**
- **Docker** ou **Podman** — para rodar o Qdrant.
- **Ollama** — para rodar os modelos de IA localmente.
- **~10 GB livres em disco** — modelos e imagens de container.

## Início rápido

```bash
# SDK .NET (via mise)
mise trust && mise install

# Qdrant
docker compose up -d

# Modelos de embedding e de chat (com o Ollama instalado e rodando)
ollama pull embeddinggemma:300m
ollama pull gemma3:4b

# Build, testes e execução
dotnet build
dotnet test
dotnet run --project src/RagSystems.App
```

Primeira vez? Siga o passo a passo completo em [docs/ambiente.md](docs/ambiente.md).

## Documentação

| Documento | Conteúdo |
| --- | --- |
| [Ambiente](docs/ambiente.md) | .NET 10 com mise, Qdrant em container, Ollama e os modelos de embedding e de chat — o que é cada peça, como instalar e como conferir. |
| [Construindo o projeto](docs/construindo-o-projeto.md) | Como a solution foi criada, as dependências (e por que cada uma) e a arquitetura da aplicação. |
| [Codificando o projeto](docs/codificando-o-projeto/) | O código passo a passo, seguindo o fluxo RAG, com o porquê de cada decisão. |
| [Conceitos](docs/conceitos/) | Aprofundamentos sobre conceitos de RAG: [chunk por seção vs. por tamanho](docs/conceitos/chunk-secao-vs-tamanho.md), [quando usar (e quando não usar) RAG](docs/conceitos/quando-usar-rag.md) e [RAG vetorial vs. grafo](docs/conceitos/rag-vetorial-vs-grafo.md). |
| [Exercícios](docs/exercicios/) | Atividades em grupo, como o [ADR de estratégia de recuperação](docs/exercicios/adr-estrategia-de-recuperacao.md). |
| [Coleção do Bruno](bruno/) | Requisições prontas para explorar o Ollama e o Qdrant à mão: embeddings, chat com e sem contexto, contagem de pontos e busca por pergunta. |

## Agentes de IA

O projeto vem configurado para trabalhar com agentes de IA:

- [`AGENTS.md`](AGENTS.md) — fonte única de instruções (contexto, stack, convenções). É o padrão aberto lido por vários agentes (Copilot, Codex, Cursor etc.).
- [`CLAUDE.md`](CLAUDE.md) — apenas importa o `AGENTS.md` para o Claude Code.
- [`.claude/skills/`](.claude/skills) — skills do projeto:

| Skill | Quando usar |
| --- | --- |
| `dotnet-check` | Antes de dar uma tarefa como pronta: roda format, build e testes. |
| `open-pr` | Para enviar uma mudança: branch, commit convencional, push e PR. |

No Claude Code, digite `/` para ver e invocar as skills. Usando outro agente, aponte-o para o `AGENTS.md` — as skills são Markdown simples e podem ser lidas por qualquer ferramenta.

## Fluxo de contribuição

1. Crie uma branch por escopo a partir da `main` atualizada (ex.: `feat/chunking`).
2. Commits em [Conventional Commits](https://www.conventionalcommits.org/) (`feat:`, `fix:`, `docs:`…).
3. Abra um Pull Request para a `main`.

## Licença

[CC BY-NC-SA 4.0](LICENSE) — você pode estudar, copiar e adaptar este material, desde que dê o crédito, não o use para fins comerciais e distribua derivados sob a mesma licença.
