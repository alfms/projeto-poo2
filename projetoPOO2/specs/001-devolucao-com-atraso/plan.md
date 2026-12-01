# Plano técnico · Spec 001 · Devolução com cobrança de atraso

> Responde **como** implementar a [`spec.md`](spec.md) respeitando a [constituição](../constitution.md).

## 1. Contexto técnico

| Item | Valor |
|---|---|
| Linguagem / runtime | C# 12 · .NET 8 |
| UI | WinForms (`LocacaoVeiculos.App`) |
| Persistência | SQL Server LocalDB · SQL puro em `LocacaoSqlRepository` |
| Testes | xUnit (`LocacaoVeiculos.Tests`) com repositórios falsos |
| Mudança de schema | **Nenhuma** (sem migration) |

## 2. Checagem da constituição

| Artigo | Como o plano atende |
|---|---|
| Art. 2 · Camadas | Cálculo no **Model** (`Locacao.CalcularDevolucao`), validação e orquestração no **Controller**, SQL no **Data**, tela só exibe. |
| Art. 3 · SQL | `UPDATE` parametrizado, dentro da transação que já existe em `Encerrar`. |
| Art. 4 · Testes | Um teste por CA, com `[Trait("Spec", "001-CAxx")]`. |
| Art. 5 · Dinheiro | `Math.Round(valor, 2, MidpointRounding.AwayFromZero)` e constante `PercentualMultaAtraso`. |

## 3. Desenho por camada

```
View (LocacaoView)                 Controller (LocacaoController)               Model (Locacao)
──────────────────                 ──────────────────────────────               ───────────────
Clique "Finalizar"  ──────────▶    SimularDevolucao(id, hoje)  ─────────▶       CalcularDevolucao(data)
mostra prévia (RN10) ◀──────────   Devolucao                    ◀─────────       → Devolucao (record)
confirma            ──────────▶    Finalizar(id, hoje)
                                     ├─ valida RN07 / RN08
                                     ├─ CalcularDevolucao
                                     └─ _locacoes.Finalizar(id, data, valorFinal) ──▶ Data (LocacaoSqlRepository)
                                                                                     UPDATE Locacoes ... ValorTotal
                                                                                     UPDATE Veiculos  ... Disponivel
```

### 3.1 Model · `LocacaoVeiculos.Core/Models`

- **Novo** `record Devolucao(int DiasAtraso, decimal ValorContratado, decimal ValorAtraso, decimal Multa, decimal ValorFinal)` em `Consultas.cs`.
- **Novo** em `Locacao`:
  - `const decimal PercentualMultaAtraso = 0.10m` (RN03)
  - `int CalcularDiasAtraso(DateTime dataDevolucao)` (RN01)
  - `decimal SomaDiarias()` → soma `Itens.ValorDiaria` (RN02)
  - `Devolucao CalcularDevolucao(DateTime dataDevolucao)` (RN01–RN06)
  - `static decimal Arredondar(decimal)` com `AwayFromZero` (RN06)

> Por que no Model? A regra só depende dos dados da própria locação. Fica testável sem controller e sem banco
> e segue a ideia de domínio rico (o objeto sabe calcular a si mesmo).

### 3.2 Contrato · `ILocacaoRepository`

```csharp
Locacao? ObterPorId(int locacaoId);                                    // NOVO: locação + itens
bool Finalizar(int locacaoId, DateTime dataDevolucao, decimal valorFinal); // ALTERADO: recebe o valor final
```

### 3.3 Controller · `LocacaoController`

- `Devolucao? SimularDevolucao(int locacaoId, DateTime dataDevolucao)` → `null` se não for ativa (RN10, CA10).
- `ResultadoOperacao Finalizar(int locacaoId, DateTime dataDevolucao)` → guard clauses na ordem RN08, RN07; calcula; grava; mensagem do CA09.
- `Finalizar(int locacaoId)` continua existindo e usa `DateTime.Today` (a tela não muda de assinatura).

### 3.4 Data · `LocacaoSqlRepository`

- `ObterPorId`: dois `SELECT` parametrizados (locação + itens).
- `SqlEncerrarLocacao` ganha `ValorTotal = COALESCE(@valorFinal, ValorTotal)`. `Cancelar` passa `null` e mantém o valor.

### 3.5 View · `LocacaoView`

- Ao finalizar, pede a prévia ao controller e mostra no `MessageBox` de confirmação: dias de atraso, multa e valor final.

### 3.6 Testes · `LocacaoVeiculos.Tests`

- `Spec001_DevolucaoComAtrasoTests.cs`, um teste por CA.
- `LocacaoRepositorioFalso` ganha `ObterPorId` e grava `DataDevolucao`/`ValorTotal` no `Finalizar`.

## 4. Decisões e alternativas

| Decisão | Alternativa descartada | Motivo |
|---|---|---|
| Cálculo no Model | Serviço `CalculadoraDevolucao` separado | Regra pequena e coesa com `Locacao`; um serviço só valeria com várias políticas de multa (aí: Strategy). |
| Valor final sobrescreve `ValorTotal` | Coluna nova `ValorFinal` | Evita migration (Art. 3.3). **Limitação:** o valor contratado original não fica salvo. |
| Data de hoje na tela | `DateTimePicker` de devolução | Fora do escopo; o controller já aceita qualquer data. |

## 5. Riscos

- **Assinatura de `ILocacaoRepository.Finalizar` muda** → quebra o fake de testes e o repositório SQL. Coberto nas tarefas T004/T005.
- Locação antiga com `ValorDiaria` zerado gera atraso zero. Aceito: o seed sempre grava a diária.
