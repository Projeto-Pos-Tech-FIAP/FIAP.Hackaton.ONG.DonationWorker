# FIAP.Hackaton.ONG.DonationWorker

Worker de **processamento de doações** da plataforma **Conexão Solidária**. Ele consome `DoacaoRecebidaEvent` do RabbitMQ e **atualiza o Valor Total Arrecadado** da campanha. É o segundo microsserviço exigido no fluxo assíncrono do enunciado.

```
CampaignsAPI ──(doacao.recebida)──▶ [donation-worker.doacao-recebida] ──▶ DonationWorker ──▶ MongoDB (campanhas.valorArrecadado)
                                                                              │
                                                                              └──(doacao.processada | doacao.rejeitada)──▶ BFF
```

## Como o processamento funciona

1. O consumidor (`BackgroundService`, ack manual, `prefetch` 10) recebe a mensagem da fila quorum `donation-worker.doacao-recebida`.
2. `ProcessarDoacaoHandler` chama o `CampanhaLedgerRepository`, que faz **uma única operação atômica** no documento da campanha:
   ```js
   findOneAndUpdate(
     { _id: campanhaId, status: "Ativa", doacoesProcessadas: { $ne: doacaoId } },
     { $inc: { valorArrecadado: valor, totalDoacoes: 1 },
       $push: { doacoesProcessadas: { $each: [doacaoId], $slice: -500 } } })
   ```
   - **Atômico:** o incremento e o registro da doação acontecem no mesmo documento. Não há janela para corrida entre duas réplicas do worker.
   - **Idempotente:** se a mesma mensagem chegar de novo (redelivery), o filtro `$ne` não casa e o valor **não é somado duas vezes**.
3. Registra a doação na coleção `doacoes` com upsert e `$setOnInsert`, também idempotente.
4. Publica `DoacaoProcessadaEvent` (com o novo total da campanha) ou `DoacaoRejeitadaEvent`, quando a campanha foi cancelada ou encerrada entre a intenção e o processamento.
5. Só dá `ack` depois disso. Se algo falhar, a mensagem volta para a fila (`nack` com requeue e backoff curto). Depois de **5 entregas** (`x-delivery-limit`), o RabbitMQ manda a mensagem para a DLQ `donation-worker.doacao-recebida.dlq`. Mensagens malformadas vão direto para a DLQ.

## Endpoints

O worker roda sobre o host web do ASP.NET Core só para expor a saúde e as métricas:

| Rota | Descrição |
|---|---|
| `GET /` | Identificação do worker, fila e DLQ |
| `GET /health` | MongoDB, RabbitMQ (conexão + topologia) e consumidor ativo |
| `GET /health/live` | Liveness |
| `GET /metrics` | Prometheus |

## Arquitetura

```
src/
├── ...Domain          Doacao, resultado da aplicação no ledger, eventos, contratos
├── ...Application     ProcessarDoacaoHandler (regra do processamento)
├── ...Infrastructure  Ledger MongoDB, repositório de doações, consumidor/publicador RabbitMQ, métricas
├── ...Worker          Host (health, metrics)
└── ...Tests           xUnit + Moq + FluentAssertions
```

Banco: **MongoDB `ong_campanhas`**, o mesmo bounded context da CampaignsAPI. A CampaignsAPI é dona dos dados cadastrais da campanha. O worker só escreve `valorArrecadado`, `totalDoacoes` e `doacoesProcessadas` e é dono da coleção `doacoes`.

## Testes

```bash
dotnet test FIAP.Hackaton.ONG.DonationWorker.slnx
```

- **21 testes unitários:** crédito, reentrega idempotente, rejeição por campanha cancelada ou inexistente, falha no broker propagada para a mensagem voltar à fila, validação de mensagens (JSON inválido, campos obrigatórios, routing key) e health do consumidor.
- **6 testes de integração com MongoDB real** (Testcontainers, `Integration/`): 60 doações concorrentes somadas sem perda; a **mesma doação entregue 25 vezes em paralelo creditada uma única vez**; campanha cancelada não recebe crédito; campanha inexistente; janela de idempotência limitada a 500 ids; upsert idempotente do registro da doação. A campanha de teste é gravada no formato exato da CampaignsAPI, o que valida o contrato entre os dois serviços.

Os testes de integração precisam de Docker. Na CI eles sempre rodam (e falham se o Docker não estiver disponível). Localmente, sem Docker, são marcados como ignorados em cerca de 15 s.

## Escalando

Por causa do filtro atômico, rodar várias réplicas é seguro. O manifesto K8s já sobe 2:

```bash
kubectl scale deployment/donation-worker --replicas=4 -n conexao-solidaria
```

## Métricas próprias

| Métrica | Descrição |
|---|---|
| `conexao_worker_doacoes_total{resultado}` | `aplicada`, `duplicada` ou `rejeitada` |
| `conexao_worker_valor_arrecadado_reais_total` | Soma em R$ efetivamente creditada |
| `conexao_worker_doacao_latencia_segundos` | Latência ponta a ponta (API aceitou → worker creditou) |
| `conexao_mensagens_consumidas_total{fila,evento,resultado}` | Throughput do consumidor |
| `conexao_mensagem_processamento_segundos` | Tempo de processamento até o ack |
| `conexao_consumidor_ativo{fila}` | 1 quando o consumidor está conectado |

## CI/CD

Pipeline reutilizável do Orchestration: build, testes, imagem Docker (`ghcr.io/projeto-pos-tech-fiap/conexao-donation-worker`), scan do Trivy e promoção GitOps.
