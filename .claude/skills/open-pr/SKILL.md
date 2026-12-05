---
name: open-pr
description: Cria uma branch de escopo a partir da main atualizada, commita em Conventional Commits, faz push e abre o Pull Request com gh. Use quando pedirem para "abrir PR", "subir isso", "mandar para revisão" ou commitar uma mudança pronta.
---

# open-pr

Toda mudança neste repo entra via PR. Nunca commite nem dê push direto na `main`.

## Passos

1. `git status` e `git diff` — entenda o que será enviado. Se houver arquivo com cara de
   segredo (`.env`, chave, token), **pare** e avise.
2. Se estiver na `main`:
   ```bash
   git switch main && git pull --ff-only
   git switch -c <tipo>/<escopo-curto>   # ex.: feat/chunking-by-paragraph
   ```
3. Se houver código .NET, rode a skill `dotnet-check` antes de commitar.
4. Commit em Conventional Commits, em inglês (`feat:`, `fix:`, `docs:`, `refactor:`,
   `test:`, `chore:`). Um commit por mudança coesa.
5. `git push -u origin HEAD`
6. Abra o PR em pt-BR:
   ```bash
   gh pr create --base main --title "<mesmo título do commit principal>" --body-file -
   ```
   Corpo:
   ```markdown
   ## O quê
   <resumo da mudança>

   ## Por quê
   <motivação / etapa da aula relacionada>

   ## Como testar
   <comandos para validar>
   ```
7. Devolva a URL do PR. Não faça merge.
