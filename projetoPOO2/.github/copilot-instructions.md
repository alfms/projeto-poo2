# Instruções para assistentes de IA (GitHub Copilot, Claude Code, Cursor...)

Este projeto segue **Spec-Driven Development (SDD)**. Antes de gerar qualquer código:

1. Leia `specs/constitution.md`. Seus artigos são regras obrigatórias.
2. Toda funcionalidade nova tem uma pasta `specs/NNN-nome/` com `spec.md` (o quê/por quê),
   `plan.md` (como) e `tasks.md` (passos). Se a pasta não existe, **proponha a spec primeiro**, não o código.
3. Nunca invente regra de negócio. Dúvida vira pergunta em "Pontos em aberto" da spec.
4. Implemente seguindo `tasks.md` em ordem, **testes primeiro**. Cada critério `CAxx` vira teste xUnit com
   `[Trait("Spec", "NNN-CAxx")]` em `LocacaoVeiculos.Tests`.
5. Ao terminar: `dotnet build` e `dotnet test`, e marque as tarefas concluídas no `tasks.md`.

## Arquitetura (resumo)

- `LocacaoVeiculos.Core`: Models + Controllers. **Não referencia** EF Core, SQL nem WinForms.
- `LocacaoVeiculos.Data`: EF Core (Code First) + `LocacaoSqlRepository` em SQL puro **parametrizado**.
- `LocacaoVeiculos.App`: WinForms. Só chama controllers e mostra `ResultadoOperacao`.
- Controllers recebem interfaces de repositório no construtor (DIP).

## Estilo

- C# 12 / .NET 8, nullable habilitado, nomes e mensagens em português.
- Dinheiro em `decimal`, `Math.Round(x, 2, MidpointRounding.AwayFromZero)`.
- Guard clauses, métodos curtos, constantes nomeadas (sem número mágico).
