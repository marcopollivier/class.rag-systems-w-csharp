# Ambiente

Tudo o que precisa estar instalado e rodando na sua máquina antes de escrever a primeira linha de RAG.

| Peça | Versão | Para quê | Onde roda |
| --- | --- | --- | --- |
| .NET SDK | 10 (LTS) | compilar e rodar a aplicação | via `mise` (ou instalador oficial) |
| Qdrant | 1.20.3 | banco vetorial: guarda os embeddings e faz a busca por similaridade | container (Docker/Podman) |
| Ollama | 0.40.x | servidor de modelos de IA locais | app nativo |
| `embeddinggemma:300m` | — | modelo que transforma texto em vetor | dentro do Ollama |
| `gemma3:4b` | — | modelo de chat que escreve a resposta | dentro do Ollama |

> **Espaço em disco:** reserve pelo menos ~10 GB livres. O modelo de embedding ocupa ~620 MB, a imagem do Qdrant algumas centenas de MB, e o modelo de chat ~3,4 GB. Com o disco quase cheio o download falha ou o sistema fica instável — se precisar abrir espaço, `docker builder prune` e caches de gerenciadores de pacotes (`yarn cache clean`, `npm cache clean --force`) costumam liberar vários GB sem risco.

## 1. .NET 10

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
- [VS Code](https://code.visualstudio.com/) + extensão [C# Dev Kit](https://marketplace.visualstudio.com/items?itemName=ms-dotnettools.csdevkit) — ao abrir o repositório, o VS Code sugere as extensões recomendadas em `.vscode/extensions.json`
- Visual Studio 2026 (Windows)

## 2. Qdrant (banco vetorial)

O [Qdrant](https://qdrant.tech) guarda cada pedaço de documento junto com o seu vetor e, dada uma pergunta (também transformada em vetor), devolve os pedaços mais parecidos. Ele roda em container, definido no [`docker-compose.yml`](../docker-compose.yml) da raiz:

```yaml
name: rag-systems

services:
  qdrant:
    # Pinned to match Qdrant.Client 1.20.x — client and server should share major.minor
    image: qdrant/qdrant:v1.20.3
    restart: unless-stopped
    ports:
      - "6333:6333" # REST API + dashboard
      - "6334:6334" # gRPC (used by Qdrant.Client)
    volumes:
      - qdrant_data:/qdrant/storage

volumes:
  qdrant_data:
```

Alguns detalhes que importam:

- **Versão fixada, não `latest`.** No Qdrant a versão do client acompanha a do servidor (`Qdrant.Client` 1.20.x ↔ servidor 1.20.x). Com `latest`, quem rodar o projeto daqui a alguns meses recebe outro servidor e o client passa a avisar incompatibilidade.
- **Duas portas.** `6333` é a API REST e o dashboard; `6334` é o gRPC, que é o protocolo usado pelo `Qdrant.Client` no C#.
- **`name: rag-systems`** dá nome ao projeto Compose. Sem ele, o Docker usa o nome da pasta e os recursos viram `classrag-systems-w-csharp-...`.
- **Volume nomeado.** Os dados sobrevivem a `docker compose down`; só `docker compose down -v` apaga tudo.
- **`restart: unless-stopped`.** O Qdrant volta sozinho quando o Docker reinicia (depois de um reboot, por exemplo), a não ser que você tenha parado o container manualmente.

Suba e confira:

```bash
docker compose up -d

curl http://localhost:6333/          # {"title":"qdrant - vector search engine","version":"1.20.3",...}
curl http://localhost:6333/readyz    # all shards are ready
```

O dashboard fica em <http://localhost:6333/dashboard> — útil para ver as coleções e os pontos que a aplicação gravar.

> Se o `docker compose` falhar com `failed to connect to the docker API ... docker.sock`, o Docker não está rodando. Abra o Docker Desktop (`open -a Docker` no macOS) e tente de novo.

## 3. Ollama (modelos locais)

### Como funciona

O [Ollama](https://ollama.com) é um **servidor local de modelos**: ele baixa modelos com `ollama pull`, guarda em `~/.ollama/models`, carrega na memória quando são usados e expõe uma API HTTP em `http://localhost:11434`.

A aplicação C# **não roda o modelo**: ela faz requisições HTTP para esse servidor através do pacote `OllamaSharp`, do mesmo jeito que faria com uma API na nuvem — só que tudo local, sem custo e sem mandar dados para fora.

No RAG usamos **dois modelos com papéis diferentes**:

- **Embedding** (`embeddinggemma`) — transforma texto em vetor. É o que vai para o Qdrant e o que a busca compara.
- **Chat** (`gemma3:4b`) — recebe a pergunta + os trechos encontrados na busca e escreve a resposta.

### Por que app nativo e não container

Em container no macOS, o Ollama não tem acesso à GPU do Apple Silicon (Metal) e fica muito mais lento. Por isso ele **não** está no `docker-compose.yml`: instale o app nativo.

### Instalação

| Sistema | Como instalar |
| --- | --- |
| macOS | `brew install --cask ollama-app` (ou o instalador em <https://ollama.com/download>) |
| Windows | instalador em <https://ollama.com/download> |
| Linux | `curl -fsSL https://ollama.com/install.sh \| sh` |

No macOS, abra o app (`open -a Ollama`): aparece um ícone de lhama na barra de menu e o servidor passa a subir sozinho no login. Confira:

```bash
ollama --version
curl http://localhost:11434    # Ollama is running
```

### Modelo de embedding

```bash
ollama pull embeddinggemma:300m
ollama show embeddinggemma:300m
```

Usamos a tag `:300m` em vez de `latest` pelo mesmo motivo do Qdrant: se o modelo mudar, os vetores mudam e as coleções já indexadas deixam de ser comparáveis com as novas perguntas.

O que o `ollama show` revela e por que importa:

| Campo | Valor | Impacto no projeto |
| --- | --- | --- |
| `parameters` | ~300M | modelo pequeno (~620 MB): embedding não precisa "escrever", só representar o texto |
| `embedding length` | **768** | tamanho do vetor — a coleção no Qdrant precisa ser criada com esse mesmo tamanho |
| `context length` | **2048** tokens | máximo de texto lido de uma vez — cada chunk precisa caber nisso |
| `Capabilities` | `embedding` | só gera vetores, não conversa |

### Vendo um embedding na prática

Antes de chegar ao C#, dá para chamar a API do Ollama direto:

```bash
curl http://localhost:11434/api/embed -d '{
  "model": "embeddinggemma:300m",
  "input": [
    "O Qdrant armazena vetores.",
    "Bancos vetoriais guardam embeddings.",
    "Receita de bolo de cenoura."
  ]
}'
```

A resposta traz um vetor de 768 números para cada frase. Comparando os vetores com **similaridade de cosseno** — a mesma métrica que o Qdrant usa na busca:

| Comparação | Similaridade |
| --- | --- |
| "O Qdrant armazena vetores." ↔ "Bancos vetoriais guardam embeddings." | **~0.54** |
| "O Qdrant armazena vetores." ↔ "Receita de bolo de cenoura." | **~0.21** |

As duas primeiras frases não têm nenhuma palavra em comum e mesmo assim ficaram muito mais próximas: o embedding captura **significado**, não palavras. É isso que torna a busca do RAG melhor que uma busca por palavra-chave.

> A primeira chamada demora ~1 s porque o Ollama carrega o modelo na memória; as seguintes levam milissegundos. Depois de alguns minutos ocioso, o modelo é descarregado.

### Modelo de chat

```bash
ollama pull gemma3:4b
ollama show gemma3:4b
```

O que o `ollama show` revela e por que importa:

| Campo | Valor | Impacto no projeto |
| --- | --- | --- |
| `parameters` | 3.9B | pequeno o bastante para rodar em notebook (~3,4 GB), grande o bastante para responder bem em português |
| `context length` | 131072 tokens | cabem com folga a pergunta, as instruções e os trechos encontrados na busca |
| `quantization` | Q4_K_M | pesos comprimidos para 4 bits: ocupa ~1/4 da memória do modelo original, com pouca perda de qualidade |
| `Capabilities` | `completion`, `vision` | conversa (e entende imagens, que não vamos usar) |
| `temperature` | 1 | padrão "criativo"; no RAG vamos baixar para a resposta ficar fiel aos trechos |

Por que o `gemma3:4b` e não outro:

| Modelo | Tamanho | Por que não |
| --- | --- | --- |
| `qwen3.5:4b` | 3,3 GB | "pensa" antes de responder: mais lento, e o raciocínio vem misturado na saída |
| `gemma4:e2b` | 4,6 GB | geração mais nova, porém maior e ainda pouco testada no projeto |
| `llama3.2:3b` | 2,0 GB | o mais leve, mas o português é mais fraco |

O `gemma3:4b` responde direto, vai bem em português, é da mesma família do `embeddinggemma` e roda em máquinas com 8 GB de RAM. A tag `:4b` é fixada pelo mesmo motivo das outras: trocar o modelo muda as respostas, e os resultados da aula deixam de ser reproduzíveis.

### Vendo por que o RAG existe

A mesma pergunta, feita duas vezes ao mesmo modelo. Primeiro sem nenhum contexto:

```bash
curl http://localhost:11434/api/chat -d '{
  "model": "gemma3:4b",
  "stream": false,
  "messages": [
    { "role": "user", "content": "Qual o valor do auxílio mensal para home office na minha empresa?" }
  ]
}'
```

O modelo não conhece a empresa, então responde com generalidades: sugere procurar o RH e chuta valores "comuns" entre R$ 100 e R$ 500.

Agora com o trecho da [política de home office](../Documents/politica-home-office.md) no prompt:

```bash
curl http://localhost:11434/api/chat -d '{
  "model": "gemma3:4b",
  "stream": false,
  "messages": [
    { "role": "system", "content": "Responda usando apenas o contexto abaixo. Se a resposta não estiver no contexto, diga que não sabe.\n\nContexto:\nColaboradores nas modalidades híbrida e remota recebem ajuda de custo mensal de R$ 150,00 para despesas com internet e energia, paga junto com o salário." },
    { "role": "user", "content": "Qual o valor do auxílio mensal para home office na minha empresa?" }
  ]
}'
```

A resposta passa a ser `R$ 150,00` — mesmo com o documento falando em "ajuda de custo" e a pergunta em "auxílio". Encontrar esse trecho sozinho e colocá-lo no prompt é exatamente o que a aplicação faz: a busca (passo 4) acha o trecho e a geração (passo 6) monta o prompt.

> A primeira resposta demora alguns segundos enquanto o modelo é carregado (~3,4 GB na memória); depois, o `gemma3:4b` gera em torno de 45 tokens/s num M3 Pro.

## Checklist

Com tudo no ar, estes comandos devem responder:

```bash
dotnet --version                       # 10.0.x
curl http://localhost:6333/readyz      # all shards are ready
curl http://localhost:11434            # Ollama is running
ollama list                            # embeddinggemma:300m e gemma3:4b
```

## Desinstalando tudo

Para limpar a máquina ao final da aula. Siga na ordem — do mais específico do projeto ao mais geral — e pule o que você usa em outros projetos.

### 1. Qdrant (container, dados e imagem)

```bash
# Na raiz do repositório: para o container e apaga a rede e o volume com os dados
docker compose down -v

# Remove a imagem baixada
docker rmi qdrant/qdrant:v1.20.3
```

> `-v` apaga o volume `rag-systems_qdrant_data`, ou seja, todas as coleções e vetores gravados. Sem ele, o container some mas os dados ficam no disco.

### 2. Modelos do Ollama

```bash
ollama list                     # veja o que foi baixado
ollama rm embeddinggemma:300m
ollama rm gemma3:4b
```

Os modelos ficam em `~/.ollama/models`. Se for desinstalar o Ollama inteiro (próximo passo), dá para pular este.

### 3. Ollama

| Sistema | Como remover |
| --- | --- |
| macOS (Homebrew) | `brew uninstall --zap --cask ollama-app` — o `--zap` também apaga `~/.ollama` (modelos) e as configurações do app |
| macOS (instalador) | encerre o app pela barra de menu, apague `/Applications/Ollama.app` e a pasta `~/.ollama` |
| Windows | *Configurações → Aplicativos → Ollama → Desinstalar* e apague `%USERPROFILE%\.ollama` |
| Linux | seção *Uninstall* de <https://docs.ollama.com/linux> |

### 4. Pacotes NuGet em cache

Os pacotes do projeto (e de todos os outros projetos .NET da máquina) ficam em cache em `~/.nuget/packages`:

```bash
dotnet nuget locals all --clear
```

> Não quebra nada: projetos .NET baixam de novo o que precisarem no próximo `dotnet build`. Só fica mais lento na primeira vez.

### 5. .NET SDK

> **Atenção:** o SDK é compartilhado por todos os projetos .NET da máquina. Só remova se não usar mais.

```bash
# Instalado via mise
mise ls dotnet                  # veja as versões instaladas
mise uninstall dotnet@10        # remove a versão; o mise.toml do repositório não é alterado
```

Instalado pelo instalador oficial: siga <https://learn.microsoft.com/dotnet/core/install/remove-runtime-sdk-versions>.

### 6. Extensões do VS Code

```bash
code --uninstall-extension ms-dotnettools.csdevkit
code --uninstall-extension ms-dotnettools.csharp
code --uninstall-extension hverlin.mise-vscode
code --uninstall-extension EditorConfig.EditorConfig
```

### 7. Repositório

Por último, apague a pasta do repositório clonado.

### Conferindo

```bash
docker volume ls | grep rag-systems     # nada
docker images | grep qdrant             # nada
ollama --version                        # command not found
```
