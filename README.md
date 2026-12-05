# class.rag-systems-w-csharp
Projeto base de utilização de RAG com C#.Net

## Sobre

Repositório base da aula de **Sistemas RAG (Retrieval-Augmented Generation) com C#/.NET**.
Ao longo da aula vamos construir, passo a passo, um fluxo RAG completo:
ingestão → chunking → embeddings → armazenamento vetorial → busca → geração.

> O código será adicionado nas próximas etapas. Por enquanto, este repositório contém apenas a
> configuração do ambiente e dos agentes de IA.

## Pré-requisitos

- **.NET 10 (LTS)** — versão fixada em [`global.json`](global.json) (aceita qualquer `10.0.x` mais recente).
- **git**
- **Docker** ou **Podman** — será usado nas próximas etapas.

## Ambiente

### Com mise (recomendado)

[mise](https://mise.jdx.dev) instala e isola a versão certa do SDK para este projeto, sem mexer
no resto da sua máquina.

```bash
# 1. Instale o mise (macOS/Linux; veja https://mise.jdx.dev/getting-started.html para Windows)
curl https://mise.run | sh

# 2. Na raiz do repositório, instale o SDK definido em mise.toml
mise trust
mise install

# 3. Confira
dotnet --version   # 10.0.x
```

### Sem mise

Instale o **.NET 10 SDK** pelo instalador oficial:
<https://dotnet.microsoft.com/download/dotnet/10.0>. Depois confira com `dotnet --version`.

### IDE

Qualquer uma das opções:

- [JetBrains Rider](https://www.jetbrains.com/rider/)
- [VS Code](https://code.visualstudio.com/) + extensão [C# Dev Kit](https://marketplace.visualstudio.com/items?itemName=ms-dotnettools.csdevkit)
- Visual Studio 2026 (Windows)

## Agentes de IA

O projeto vem configurado para trabalhar com agentes de IA:

- [`AGENTS.md`](AGENTS.md) — fonte única de instruções (contexto, stack, convenções). É o padrão
  aberto lido por vários agentes (Copilot, Codex, Cursor etc.).
- [`CLAUDE.md`](CLAUDE.md) — apenas importa o `AGENTS.md` para o Claude Code.
- [`.claude/skills/`](.claude/skills) — skills do projeto:

| Skill | Quando usar |
| --- | --- |
| `dotnet-check` | Antes de dar uma tarefa como pronta: roda format, build e testes. |
| `open-pr` | Para enviar uma mudança: branch, commit convencional, push e PR. |
| `lesson-step` | Para planejar/documentar uma etapa da aula em `docs/aulas/`. |

No Claude Code, digite `/` para ver e invocar as skills. Usando outro agente, aponte-o para o
`AGENTS.md` — as skills são Markdown simples e podem ser lidas por qualquer ferramenta.

## Fluxo de contribuição

1. Crie uma branch por escopo a partir da `main` atualizada (ex.: `feat/chunking`).
2. Commits em [Conventional Commits](https://www.conventionalcommits.org/) (`feat:`, `fix:`, `docs:`…).
3. Abra um Pull Request para a `main`.

## Licença

[CC BY-NC-SA 4.0](LICENSE) — você pode estudar, copiar e adaptar este material, desde que dê o
crédito, não o use para fins comerciais e distribua derivados sob a mesma licença.
