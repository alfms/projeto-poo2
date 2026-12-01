# Spec 001 · Devolução com cobrança de atraso

| Campo | Valor |
|---|---|
| Status | **Implementada** |
| Fase SDD | Specify → *Clarify* → Plan → Tasks → Implement |
| Autor | Grupo (rascunho gerado por IA, revisado pelo grupo) |
| Depende de | Registro de locação (já existente) |

## 1. Problema

Hoje, ao clicar em **Finalizar locação**, o sistema só troca o status para *Finalizada* e libera os veículos.
Se o cliente devolve **depois** da data prevista, ninguém cobra os dias a mais: o atendente teria que calcular
na mão, e o valor gravado continua sendo o valor contratado. A locadora perde dinheiro e o histórico fica errado.

## 2. História de usuário

> **Como** atendente da locadora,
> **quero** que o sistema calcule sozinho os dias de atraso e a multa no momento da devolução,
> **para** cobrar o valor correto do cliente sem fazer conta na mão e manter o histórico confiável.

## 3. Regras de negócio

| ID | Regra |
|---|---|
| **RN01** | Dias de atraso = dias corridos entre a data **prevista** de devolução e a data **real**. Conta-se só a data, não a hora. Se a devolução for no prazo ou antes, o atraso é zero. |
| **RN02** | Valor do atraso = dias de atraso × soma das **diárias praticadas** de todos os veículos da locação (a diária registrada no dia da locação, não a tabela atual). |
| **RN03** | Multa = **10%** sobre o valor do atraso. |
| **RN04** | Valor final = valor contratado + valor do atraso + multa. |
| **RN05** | Devolução antecipada **não** gera desconto: o valor final é o contratado. |
| **RN06** | Todo valor em dinheiro é arredondado para 2 casas pelo **arredondamento comercial** (0,005 sobe). |
| **RN07** | A data de devolução não pode ser anterior à data de retirada nem posterior a hoje. |
| **RN08** | Só locações **ativas** podem ser finalizadas. |
| **RN09** | Ao finalizar, o sistema grava a data real de devolução, passa a guardar o **valor final** como valor da locação e libera os veículos. |
| **RN10** | Antes de confirmar, o atendente vê uma **prévia** com dias de atraso, multa e valor final. |

## 4. Critérios de aceite

Cenário-base: locação de **3 diárias**, retirada em `D`, devolução prevista em `D+3`.

| ID | Dado | Quando | Então |
|---|---|---|---|
| **CA01** | 1 carro de R$ 120,00/dia, contratado R$ 360,00 | devolve em `D+3` (no prazo) | atraso 0, multa R$ 0,00, valor final **R$ 360,00** |
| **CA02** | mesma locação | devolve em `D+2` (antecipado) | valor final **R$ 360,00** (sem desconto) |
| **CA03** | mesma locação | devolve em `D+5` (2 dias de atraso) | atraso R$ 240,00, multa R$ 24,00, valor final **R$ 624,00** |
| **CA04** | carro R$ 120,00 + moto R$ 64,00, contratado R$ 552,00 | devolve com 1 dia de atraso | atraso R$ 184,00, multa R$ 18,40, valor final **R$ 754,40** |
| **CA05** | 1 veículo de R$ 100,25/dia | devolve com 1 dia de atraso | multa de R$ 10,025 vira **R$ 10,03** (comercial, não R$ 10,02) |
| **CA06** | locação ativa | data de devolução antes da retirada | recusa: *"A data de devolução não pode ser anterior à retirada."* |
| **CA07** | locação ativa | data de devolução no futuro | recusa: *"A data de devolução não pode ser futura."* |
| **CA08** | locação finalizada, cancelada ou inexistente | tenta finalizar | recusa: *"Só é possível finalizar locações ativas."* |
| **CA09** | locação ativa com atraso | finaliza com sucesso | mensagem: *"Locação #N finalizada. 2 dia(s) de atraso. Valor final: R$ 624,00."* e valor final + data gravados |
| **CA10** | locação ativa | pede a prévia | recebe dias de atraso, valor do atraso, multa e valor final **sem gravar nada** |

## 5. Fora do escopo

- Cobrança por quilometragem, combustível ou avarias.
- Devolução parcial (um veículo da locação sim, outro não).
- Escolher a data de devolução na tela: a tela usa a data de hoje. A regra aceita outra data para testes e uso futuro.

## 6. Pontos em aberto → resolvidos na fase *Clarify*

| Pergunta (levantada pela IA) | Decisão (revisada pelo grupo) |
|---|---|
| A multa incide sobre o valor total ou só sobre os dias de atraso? | Só sobre o valor do atraso (RN03). |
| Devolver antes do prazo dá desconto? | Não (RN05). |
| Qual diária usar se a categoria mudou de preço depois da locação? | A diária praticada, gravada na locação (RN02). |
| Arredondamento? | Comercial. O projeto já tinha um bug com o arredondamento do banqueiro no orçamento (ver teste `CalcularOrcamento_ArredondaADiariaComoValorEmDinheiro`); a constituição (Art. 5) foi atualizada para não repetir. |
| Precisa guardar valor contratado e valor final separados? | Não nesta versão: o valor final substitui o total (evita migration). Registrado como limitação no `plan.md`. |
