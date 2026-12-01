# Constituição do Projeto · Locação de Veículos

> Princípios **inegociáveis** do projeto. Toda spec, plano e código gerado (por pessoa ou por IA)
> precisa respeitar este arquivo. Se uma spec contradiz a constituição, a constituição vence
> e a spec volta para revisão.
>
> No GitHub Spec Kit este arquivo fica em `.specify/memory/constitution.md` e é criado com
> `/speckit.constitution`. Aqui ele fica em `specs/` para aparecer no Solution Explorer do Visual Studio.

## Artigo 1 · A spec é a fonte da verdade
1. Nenhuma funcionalidade nova é implementada sem uma pasta `specs/NNN-nome/` com `spec.md`, `plan.md` e `tasks.md`.
2. A `spec.md` descreve **o quê** e **por quê** (regras de negócio e critérios de aceite). Não cita classe, tabela nem tecnologia.
3. A `plan.md` descreve **como**: camadas, classes, contratos e decisões técnicas.
4. Mudou a regra? Muda primeiro a spec, depois o código. Código que contradiz a spec é bug.

## Artigo 2 · Arquitetura em camadas (MVC)
1. `LocacaoVeiculos.Core` contém Models e Controllers e **não referencia** EF Core, SQL nem WinForms.
2. Regra de negócio fica no **Model** (domínio rico) ou no **Controller**. Nunca na View, nunca no repositório.
3. Controllers dependem só de **interfaces** de repositório (DIP). Só o `Program.cs` conhece classes concretas.
4. A View só chama o Controller e mostra `ResultadoOperacao`. Nada de `try/catch` de regra de negócio na tela.

## Artigo 3 · Persistência
1. Locação usa **SQL puro parametrizado** (`LocacaoSqlRepository`). Proibido concatenar valores no SQL.
2. Operações que mexem em mais de uma tabela rodam em **transação**.
3. Mudança de schema só com migration do EF Core (`dotnet ef migrations add`). Preferir soluções sem mudar schema.

## Artigo 4 · Testes primeiro, rastreáveis
1. Cada critério de aceite (`CAxx`) da spec vira **pelo menos um teste xUnit**.
2. O teste carrega o atributo `[Trait("Spec", "NNN-CAxx")]` para ligar código ↔ requisito.
3. Testes do Core usam os repositórios falsos de `LocacaoVeiculos.Tests/Fakes` (sem banco).
4. Uma tarefa só é marcada como concluída em `tasks.md` quando os testes dela passam.

## Artigo 5 · Dinheiro e datas
1. Valores monetários são `decimal`, com 2 casas, arredondados com `MidpointRounding.AwayFromZero` (arredondamento comercial).
2. Diárias contam **datas** (`.Date`), nunca horas.
3. Percentuais e limites são **constantes nomeadas** (sem número mágico).

## Artigo 6 · Clean Code e idioma
1. Código, mensagens e nomes em **português**, sem acento em identificadores.
2. Métodos curtos, guard clauses, nomes que dizem o que fazem.
3. Mensagens ao usuário são frases completas e terminam com ponto.

## Artigo 7 · Uso de IA generativa
1. A IA gera rascunhos de spec, plano, tarefas, código e testes. **Uma pessoa revisa e aprova cada fase** antes da próxima.
2. A IA nunca inventa regra de negócio: ambiguidade vira pergunta na seção *Pontos em aberto* da spec.
3. Os prompts usados ficam registrados em `specs/NNN-nome/prompts.md`.
