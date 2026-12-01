# Roteiro do vídeo · Seminário tema 8 · SDD com IA generativa e .NET

Duração sugerida: **15 a 18 min**. O texto de fala de cada slide está nas **notas do apresentador** dos slides.

> Regra do enunciado: **cada integrante apresenta uma parte** e, na edição, o início de cada parte
> mostra o **nome completo** de quem está falando (legenda na tela).

| Parte | Quem | Slides | Tempo | Critério do enunciado |
|---|---|---|---|---|
| 1 · Fundamentação teórica | Heitor Olmo | 1–5 (capa → ciclo) | ~4 min | Explicar o problema que o SDD resolve |
| 2 · Ferramentas e a spec no projeto | Luisa Demarco | 6–10 (ferramentas → spec) | ~4 min | Fundamentação + demonstração |
| 3 · Do plano ao código rodando | André Seder | 11–15 (clarify → resultado) | ~5 min | Demonstração técnica |
| 4 · Análise crítica e conclusão | Gabriel Ribeiro | 16–20 (vantagens → conclusão) | ~4 min | Análise crítica |

---

## Luisa · o que mostrar na tela (Visual Studio)

1. Abrir `projetoPOO2.slnx`. No **Solution Explorer**, expandir a pasta de solução **specs**.
2. Abrir `specs/constitution.md` (rolar pelos artigos 2, 4 e 5).
3. Abrir `specs/001-devolucao-com-atraso/spec.md`: mostrar a tabela de regras (RN) e a de critérios (CA).
4. Mostrar a seção **6. Pontos em aberto** (fase Clarify).
5. Abrir `plan.md` (desenho por camada + tabela de decisões) e `tasks.md` (checklist + rastreabilidade).

## André · o que mostrar na tela

1. `LocacaoVeiculos.Core/Models/Locacao.cs` → método `CalcularDevolucao` (comentários RN01–RN06).
2. `LocacaoVeiculos.Core/Controllers/LocacaoController.cs` → `Finalizar(id, data)` e `SimularDevolucao`.
3. `LocacaoVeiculos.Tests/Spec001_DevolucaoComAtrasoTests.cs` → um teste com `[Trait("Spec", "001-CA03")]`.
4. **Gerenciador de Testes** (Testar → Gerenciador de Testes) → *Agrupar por* → **Características** → grupo `Spec` → *Executar todos*. Tudo verde.
   - Se rodar a suíte inteira aparecem **6 falhas antigas** marcadas como *INCONSISTÊNCIA* (outra atividade). Não fazem parte do SDD; se aparecerem, explicar isso ou filtrar pelo grupo `Spec`.
5. Rodar o app (F5), login `admin` / `admin123`, aba **Locação → Consultar locações**.
   Para ter uma locação **atrasada** para mostrar: registrar uma locação hoje com devolução amanhã não serve (não está atrasada).
   Opção simples: no **Pesquisador de Objetos do SQL Server**, rodar
   `UPDATE Locacoes SET DataRetirada = DATEADD(day,-6,GETDATE()), DataPrevistaDevolucao = DATEADD(day,-3,GETDATE()) WHERE Id = <id>`
   e então clicar **Finalizar locação**: a confirmação mostra a prévia com dias de atraso, multa e valor final.

---

## Checklist da entrega (do PDF)

- [ ] Slides (exportar o deck em PDF ou PPTX)
- [ ] Vídeo gravado, com as 4 partes e o nome completo de cada integrante na tela
- [ ] Código funcionando: este repositório (zipar a pasta da solução **sem** `bin/`, `obj/` e `.vs/`)
- [ ] Cada integrante envia **individualmente** no Blog
- [x] Nomes reais nos slides

## Perguntas prováveis do professor (para estudar)

- **Qual a diferença entre spec e plano?** Spec = o quê e por quê (sem tecnologia). Plano = como (camadas, classes, SQL).
- **Por que o cálculo ficou no Model e não no Controller?** Só depende dos dados da própria locação; fica testável sem banco; domínio rico.
- **SDD substitui TDD?** Não. Usa TDD (teste antes) e BDD (critérios Dado/Quando/Então).
- **E se a IA gerar código diferente da spec?** Os testes derivados dos critérios falham; e há revisão humana em cada fase.
- **Por que `MidpointRounding.AwayFromZero`?** O padrão do `Math.Round` no .NET é o arredondamento do banqueiro (ToEven): 10,025 vira 10,02. Em cobrança se usa o comercial: 10,03.
- **Por que não criaram coluna `ValorFinal`?** Para não precisar de migration; a limitação (perder o valor contratado) está registrada no `plan.md`.
- **Qual a principal limitação do SDD?** Spec errada gera código errado com teste verde. A IA não valida a regra de negócio.
