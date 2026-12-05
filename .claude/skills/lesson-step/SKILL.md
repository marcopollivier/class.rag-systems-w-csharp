---
name: lesson-step
description: Planeja e documenta uma etapa da aula de RAG com C# em docs/aulas/NN-<slug>.md — objetivo, conceito, passo a passo, exercício e verificação. Use quando pedirem para "planejar a próxima etapa", "documentar a aula", "criar o roteiro" ou explicar um passo do RAG para os alunos.
---

# lesson-step

Cada etapa da aula é um documento curto que o aluno segue sozinho e que termina com código
compilando e rodando.

## Passos

1. Liste `docs/aulas/` para descobrir o próximo número (`NN`, dois dígitos, começando em `01`)
   e o que as etapas anteriores já cobriram. Não repita conteúdo; referencie.
2. Confirme com a pessoa o escopo da etapa se ele não estiver claro (uma ideia por etapa).
3. Crie `docs/aulas/NN-<slug-em-kebab-case>.md` em pt-BR com esta estrutura:

   ```markdown
   # NN — <Título>

   ## Objetivo
   O que o aluno sabe/consegue fazer ao final (1–3 bullets).

   ## Conceito
   Explicação curta do conceito de RAG envolvido e onde ele entra no fluxo
   (ingestão → chunking → embeddings → armazenamento vetorial → busca → geração).

   ## Passo a passo
   Passos numerados, com trechos de código C# e comandos `dotnet` exatos.

   ## Exercício
   Uma variação para o aluno fazer sozinho.

   ## Como verificar
   Comando + saída esperada.
   ```
4. Se a etapa envolver código, implemente-o junto, mantendo-o simples e explícito, e rode a
   skill `dotnet-check`.
5. Não commite sem pedido; quando pedirem, use a skill `open-pr` com commit `docs:` ou `feat:`.
