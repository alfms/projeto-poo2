# Registro de prompts · Spec 001

> Exigido pela Constituição (Art. 7.3). Ferramenta usada: **Claude Code** (agente de IA no terminal/VS Code).
> Os mesmos prompts funcionam no **GitHub Copilot Chat do Visual Studio** em modo *Agent*,
> que lê o contexto de [`.github/copilot-instructions.md`](../../.github/copilot-instructions.md).
> Com o GitHub Spec Kit instalado, cada fase vira um comando (`/speckit.specify`, `/speckit.plan`...).

Em cada fase: **a IA gera → o grupo revisa → só então passa para a próxima.**

---

## Fase 0 · Constituição (`/speckit.constitution`)

```text
Leia o README e o código das camadas Core, Data e App. Escreva uma constituição de projeto
(specs/constitution.md) com os princípios que JÁ são seguidos aqui: MVC em camadas, Core sem
EF/WinForms, SQL puro parametrizado na locação, testes xUnit com repositórios falsos, Clean Code
em português. Acrescente: todo critério de aceite vira teste com [Trait("Spec", ...)] e valores
em dinheiro usam arredondamento comercial.
```

**Revisão humana:** o Art. 5.1 (arredondamento) entrou depois de notar que o teste
`CalcularOrcamento_ArredondaADiariaComoValorEmDinheiro` já mostrava um bug com o arredondamento do banqueiro.

## Fase 1 · Especificar (`/speckit.specify`)

```text
Escreva a spec 001 em specs/001-devolucao-com-atraso/spec.md.
Problema: ao finalizar uma locação o sistema não cobra os dias de atraso.
Quero: história de usuário, regras de negócio numeradas (RNxx) e critérios de aceite
(CAxx) em formato Dado/Quando/Então com valores concretos em reais.
NÃO cite classes, tabelas ou tecnologia. Se faltar informação, NÃO invente:
liste como pergunta na seção "Pontos em aberto".
```

## Fase 2 · Esclarecer (`/speckit.clarify`)

A IA levantou 5 perguntas (multa sobre o quê, desconto na antecipação, qual diária usar,
arredondamento, guardar valor contratado). Depois das respostas:

```text
Atualize a spec com estas decisões: multa de 10% só sobre o valor do atraso; antecipação
não dá desconto; usar a diária praticada gravada na locação; arredondamento comercial;
o valor final substitui o total. Ajuste os critérios de aceite e inclua um caso de
arredondamento em que o banqueiro e o comercial dão resultados diferentes.
```

**Revisão:** a primeira versão usava multa de 20%. Com 20%, o terceiro dígito decimal é sempre par
e o caso de arredondamento (CA05) nunca aconteceria. Trocado para 10%.

## Fase 3 · Planejar (`/speckit.plan`)

```text
Com base na spec 001 e na constituição, escreva plan.md: em que camada fica cada regra,
quais classes e métodos mudam, o novo contrato de ILocacaoRepository, o SQL necessário,
decisões com alternativas descartadas e riscos. Faça a checagem artigo por artigo
da constituição. Prefira não mudar o schema do banco.
```

## Fase 4 · Tarefas (`/speckit.tasks`)

```text
Quebre o plan.md em tarefas pequenas e ordenadas (T001...), testes primeiro.
Marque com [P] o que pode ser paralelo. Termine com uma tabela de rastreabilidade
Regra → Critério → Teste → Código.
```

## Fase 5 · Implementar (`/speckit.implement`)

```text
Execute as tarefas do tasks.md em ordem. Comece pelos testes (T001) e confirme que falham.
Implemente o mínimo para cada grupo de testes passar. Não altere testes existentes.
Ao final rode dotnet build e dotnet test e mostre o resultado. Marque as tarefas concluídas.
```

**Revisão humana:** conferir que as 6 falhas *INCONSISTÊNCIA* antigas continuam as únicas falhas;
rodar um teste de integração no SQL Server LocalDB; revisar o SQL (parâmetros, transação, `COALESCE`).

---

## Resultado

| Métrica | Valor |
|---|---|
| Critérios de aceite | 10 |
| Testes novos | 15 (todos verdes) |
| Testes antigos quebrados | 0 |
| Arquivos de código alterados | 7 (Model, Controller, Interface, SQL, View, Fake, Teste) |
| Mudança de schema | nenhuma |
