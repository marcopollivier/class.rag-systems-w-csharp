# class.rag-systems-w-csharp
Projeto base de utilização de RAG com C#.Net

## Sobre

Repositório base da aula de **Sistemas RAG (Retrieval-Augmented Generation) com C#/.NET**. Ao longo da aula vamos construir, passo a passo, um fluxo RAG completo.

> Por enquanto o repositório contém a configuração do ambiente, dos agentes de IA e a solução base (console + testes). O código de RAG será adicionado nas próximas etapas.

## Pré-requisitos

- **.NET 10 (LTS)** — versão fixada em [`global.json`](global.json) (aceita qualquer `10.0.x` mais recente).
- **git**
- **Docker** ou **Podman** — será usado nas próximas etapas.

## Ambiente

### Com mise (recomendado)

[mise](https://mise.jdx.dev) instala e isola a versão certa do SDK para este projeto, sem mexer no resto da sua máquina.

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

Instale o **.NET 10 SDK** pelo instalador oficial: <https://dotnet.microsoft.com/download/dotnet/10.0>. Depois confira se o SDK aparece:

```bash
dotnet --list-sdks
```

Deve aparecer algo como `10.0.1xx [/usr/local/share/dotnet/sdk]`. Se o terminal disser que o comando não existe, abra uma aba nova ou veja se `/usr/local/share/dotnet` está no `PATH`.

### IDE

Qualquer uma das opções:

- [JetBrains Rider](https://www.jetbrains.com/rider/)
- [VS Code](https://code.visualstudio.com/) + extensão [C# Dev Kit](https://marketplace.visualstudio.com/items?itemName=ms-dotnettools.csdevkit)
- Visual Studio 2026 (Windows)

## Como o projeto foi criado

A solução base foi criada só com a CLI do .NET. Os passos abaixo reproduzem o projeto do zero, e servem de referência para criar os seus.

### 1. Pasta, git e solution

```bash
mkdir class.rag-systems-w-csharp && cd class.rag-systems-w-csharp
git init
dotnet new gitignore
dotnet new sln -n RagSystems
```

No SDK 10 a solution é criada no formato novo `.slnx`, um XML curto e bem mais legível que o `.sln` antigo. Ela só agrupa projetos. Com um projeto só ela não é obrigatória, mas vale ter desde o começo.

### 2. Projeto da aplicação

```bash
dotnet new console -n RagSystems.App -o src/RagSystems.App
dotnet sln add src/RagSystems.App
```

Troque `console` pelo template que você precisa: `webapi` para uma API HTTP, `worker` para um serviço em background, `classlib` para uma biblioteca. O `dotnet new list` mostra todos.

### 3. Rodar

```bash
dotnet run --project src/RagSystems.App
```

Enquanto estiver desenvolvendo, use `dotnet watch --project src/RagSystems.App`. Ele recompila e reinicia o programa sempre que você salva um arquivo.

### 4. Projeto de testes

```bash
dotnet new xunit -n RagSystems.Tests -o tests/RagSystems.Tests
dotnet sln add tests/RagSystems.Tests
dotnet add tests/RagSystems.Tests reference src/RagSystems.App
dotnet test
```

### Resultado

```text
.
├── RagSystems.slnx
├── src/
│   └── RagSystems.App/        # aplicação (console)
└── tests/
    └── RagSystems.Tests/      # testes (xUnit)
```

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
