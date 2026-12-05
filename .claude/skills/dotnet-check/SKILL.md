---
name: dotnet-check
description: Roda formatação, build e testes da solução .NET e reporta o resultado com o output das falhas. Use antes de declarar uma tarefa concluída, antes de commitar/abrir PR, ou quando pedirem para "checar", "validar" ou "rodar os testes".
---

# dotnet-check

Valida que o repositório está saudável. Não corrija nada sem antes mostrar o que falhou.

## Passos

1. Confirme o SDK: `dotnet --version` deve ser 10.0.x (respeitando `global.json`).
   Se não for, sugira `mise install` e pare.
2. Procure a solução na raiz (`*.slnx` ou `*.sln`). Se não existir, diga que ainda não há
   projeto para validar e pare — não crie um.
3. Rode, nesta ordem, parando no primeiro que falhar:
   ```bash
   dotnet format --verify-no-changes
   dotnet build
   dotnet test --no-build
   ```
   Warnings de nullable (`CS86xx`) contam como problema: liste-os mesmo com build verde.
4. Reporte:
   - ✅/❌ por etapa;
   - para falhas, o trecho relevante do output (erro + `arquivo:linha`), sem despejar o log inteiro;
   - a sugestão de correção. Se a falha for só de formatação, ofereça rodar `dotnet format`.
