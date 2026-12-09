# Passo 5: Modelo de chat

Este passo não tem código: é a preparação para a geração. Até o passo 4, o RAG encontra os trechos certos, mas quem lê esses trechos e escreve a resposta é um segundo modelo, o de chat.

O modelo escolhido é o `gemma3:4b`. A instalação, o que cada campo do `ollama show` significa e a comparação com as alternativas estão em [`docs/ambiente.md`](../ambiente.md#modelo-de-chat).

## Baixar e conferir

```bash
ollama pull gemma3:4b
ollama list    # embeddinggemma:300m e gemma3:4b
```

## Dois modelos, dois papéis

```text
┌───────────────────┬─────────────────────────────────┬───────────────────────────────┐
│                   │ embeddinggemma:300m             │ gemma3:4b                     │
├───────────────────┼─────────────────────────────────┼───────────────────────────────┤
│ Papel             │ texto → vetor                   │ pergunta + trechos → resposta │
├───────────────────┼─────────────────────────────────┼───────────────────────────────┤
│ Usado em          │ passos 3 e 4 (indexar e buscar) │ passo 6 (gerar)               │
├───────────────────┼─────────────────────────────────┼───────────────────────────────┤
│ Tamanho           │ ~620 MB                         │ ~3,4 GB                       │
├───────────────────┼─────────────────────────────────┼───────────────────────────────┤
│ Interface no .NET │ IEmbeddingGenerator             │ IChatClient                   │
└───────────────────┴─────────────────────────────────┴───────────────────────────────┘
```

Os dois rodam no mesmo Ollama, em `localhost:11434`, e os dois são acessados pelo `OllamaApiClient`: muda só o nome do modelo e a interface do `Microsoft.Extensions.AI` que ele implementa.

## Testar o passo 5: por que o RAG existe

A seção [Vendo por que o RAG existe](../ambiente.md#vendo-por-que-o-rag-existe) faz a mesma pergunta duas vezes ao `gemma3:4b`:

- Sem contexto, ele não conhece a empresa e chuta valores "comuns" entre R$ 100 e R$ 500.
- Com o trecho da política de home office no prompt, responde `R$ 150,00`.

O passo 6 automatiza a segunda chamada: a pergunta vira vetor, a busca do passo 4 encontra os trechos e eles entram no prompt do modelo de chat.

---

[← Passo 4: Armazenamento e busca](04-armazenamento-e-busca.md) · [Índice](README.md) · [Passo 6: Geração →](06-geracao.md)
