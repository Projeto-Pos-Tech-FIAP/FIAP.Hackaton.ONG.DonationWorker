using FIAP.Hackaton.ONG.DonationWorker.Application.Interfaces;
using Prometheus;

namespace FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Observability;

public sealed class DonationMetrics : IDonationMetrics
{
    private static readonly Counter Doacoes = Metrics.CreateCounter(
        "conexao_worker_doacoes_total",
        "Doações processadas pelo worker, por resultado (aplicada, duplicada, rejeitada).",
        "resultado", "motivo");

    private static readonly Counter ValorArrecadado = Metrics.CreateCounter(
        "conexao_worker_valor_arrecadado_reais_total",
        "Soma em reais efetivamente creditada no valor arrecadado das campanhas.");

    private static readonly Histogram Latencia = Metrics.CreateHistogram(
        "conexao_worker_doacao_latencia_segundos",
        "Tempo entre a API aceitar a intenção de doação e o worker creditar o valor na campanha.",
        new HistogramConfiguration
        {
            Buckets = [0.01, 0.025, 0.05, 0.1, 0.25, 0.5, 1, 2, 5, 10, 30, 60]
        });

    public void DoacaoAplicada(decimal valor, TimeSpan latenciaDesdeRecebimento)
    {
        Doacoes.WithLabels("aplicada", "").Inc();
        ValorArrecadado.Inc((double)valor);
        Latencia.Observe(Math.Max(0, latenciaDesdeRecebimento.TotalSeconds));
    }

    public void DoacaoDuplicada() => Doacoes.WithLabels("duplicada", "").Inc();

    public void DoacaoRejeitada(string motivo) => Doacoes.WithLabels("rejeitada", motivo).Inc();
}
