using System.Collections.Concurrent;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Prometheus;

namespace FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Messaging.Consumers;

public sealed class RabbitMqConsumerState
{
    private readonly ConcurrentDictionary<string, bool> _filas = new();

    public void Registrar(string fila) => _filas.TryAdd(fila, false);

    public void Marcar(string fila, bool ativo)
    {
        _filas[fila] = ativo;
        ConsumerMetrics.ConsumidorAtivo.WithLabels(fila).Set(ativo ? 1 : 0);
    }

    public IReadOnlyDictionary<string, bool> Filas => _filas;
}

public static class ConsumerMetrics
{
    public static readonly Counter MensagensConsumidas = Metrics.CreateCounter(
        "conexao_mensagens_consumidas_total",
        "Mensagens consumidas do RabbitMQ, por fila, tipo de evento e resultado (sucesso, erro, invalida).",
        "fila", "evento", "resultado");

    public static readonly Histogram DuracaoProcessamento = Metrics.CreateHistogram(
        "conexao_mensagem_processamento_segundos",
        "Tempo de processamento de cada mensagem consumida, até o ack.",
        new HistogramConfiguration
        {
            LabelNames = ["fila", "evento"],
            Buckets = Histogram.ExponentialBuckets(0.002, 2, 12)
        });

    public static readonly Gauge ConsumidorAtivo = Metrics.CreateGauge(
        "conexao_consumidor_ativo",
        "1 quando o consumidor da fila está conectado e recebendo mensagens.",
        "fila");
}

public sealed class RabbitMqConsumersHealthCheck : IHealthCheck
{
    private readonly RabbitMqConsumerState _state;

    public RabbitMqConsumersHealthCheck(RabbitMqConsumerState state)
    {
        _state = state;
    }

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var inativas = _state.Filas.Where(f => !f.Value).Select(f => f.Key).ToList();
        var dados = _state.Filas.ToDictionary(f => f.Key, f => (object)(f.Value ? "consumindo" : "parado"));

        return Task.FromResult(inativas.Count == 0 && _state.Filas.Count > 0
            ? HealthCheckResult.Healthy($"Consumindo {string.Join(", ", _state.Filas.Keys)}.", dados)
            : new HealthCheckResult(context.Registration.FailureStatus, $"Consumidor parado: {string.Join(", ", inativas)}.", data: dados));
    }
}
