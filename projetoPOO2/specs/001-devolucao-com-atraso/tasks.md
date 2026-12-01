# Tarefas · Spec 001 · Devolução com cobrança de atraso

> Geradas a partir do [`plan.md`](plan.md). Ordem = ordem de execução.
> `[P]` = pode ser feita em paralelo com a anterior. Uma tarefa só é marcada quando os testes dela passam (Constituição, Art. 4.4).

## Fase 1 · Testes primeiro (vermelho)

- [x] **T001** Criar `Spec001_DevolucaoComAtrasoTests.cs` com um teste por critério CA01–CA10, cada um com `[Trait("Spec", "001-CAxx")]`. Os testes **não compilam/falham** neste ponto.
- [x] **T002** [P] Adicionar ao `Dados` (Fakes) um construtor de locação ativa: `Dados.LocacaoAtiva(...)`.

## Fase 2 · Domínio (Model)

- [x] **T003** Em `Consultas.cs`, criar `record Devolucao`. Em `Locacao`, criar `PercentualMultaAtraso`, `CalcularDiasAtraso`, `SomaDiarias`, `CalcularDevolucao` e `Arredondar`. → **CA01–CA05 passam.**

## Fase 3 · Contrato e Controller

- [x] **T004** Em `ILocacaoRepository`, adicionar `ObterPorId` e mudar `Finalizar` para receber `valorFinal`.
- [x] **T005** Atualizar `LocacaoRepositorioFalso` (testes) para o novo contrato.
- [x] **T006** Em `LocacaoController`, criar `SimularDevolucao` e `Finalizar(id, data)` com as guard clauses RN07/RN08. → **CA06–CA10 passam.**

## Fase 4 · Persistência (SQL puro)

- [x] **T007** Em `LocacaoSqlRepository`, implementar `ObterPorId` (SELECT locação + SELECT itens) e incluir `ValorTotal = COALESCE(@valorFinal, ValorTotal)` no `UPDATE` de encerramento.

## Fase 5 · Tela

- [x] **T008** Em `LocacaoView.EncerrarSelecionada`, mostrar a prévia (`SimularDevolucao`) na confirmação de finalizar.

## Fase 6 · Verificação

- [x] **T009** `dotnet build` da solução sem erros.
- [x] **T010** `dotnet test --filter "Spec=001"`: todos os testes da spec verdes.
- [x] **T011** Testes antigos: nenhum teste que passava antes passou a falhar (as 6 falhas marcadas como *INCONSISTÊNCIA* continuam sendo as únicas).
- [ ] **T012** Teste manual no Windows: finalizar uma locação atrasada do seed e conferir o valor na aba *Consultar locações*.

## Rastreabilidade

| Regra | Critério | Teste | Código |
|---|---|---|---|
| RN01 | CA01, CA03 | `CA01_...`, `CA03_...` | `Locacao.CalcularDiasAtraso` |
| RN02 | CA04 | `CA04_...` | `Locacao.SomaDiarias` |
| RN03 / RN04 | CA03, CA04 | `CA03_...`, `CA04_...` | `Locacao.CalcularDevolucao` |
| RN05 | CA02 | `CA02_...` | `Locacao.CalcularDiasAtraso` (`Math.Max(0, …)`) |
| RN06 | CA05 | `CA05_...` | `Locacao.Arredondar` |
| RN07 | CA06, CA07 | `CA06_...`, `CA07_...` | `LocacaoController.ValidarDataDevolucao` |
| RN08 | CA08 | `CA08_...` | `LocacaoController.Finalizar` |
| RN09 | CA09 | `CA09_...` | `LocacaoController.Finalizar` + `LocacaoSqlRepository.Encerrar` |
| RN10 | CA10 | `CA10_...` | `LocacaoController.SimularDevolucao` + `LocacaoView` |
