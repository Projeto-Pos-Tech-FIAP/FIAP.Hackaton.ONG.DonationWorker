using Prometheus;

namespace FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Messaging;

public static class MessagingMetrics
{
    public static readonly Counter EventosPublicados = Metrics.CreateCounter(
        "conexao_eventos_publicados_total",
        "Eventos de integração publicados no RabbitMQ.",
        "evento");

    public static readonly Counter FalhasPublicacao = Metrics.CreateCounter(
        "conexao_eventos_publicacao_falhas_total",
        "Falhas ao publicar eventos de integração no RabbitMQ.",
        "evento");

    public static readonly Histogram DuracaoPublicacao = Metrics.CreateHistogram(
        "conexao_evento_publicacao_segundos",
        "Tempo para publicar um evento e receber a confirmação do broker.",
        new HistogramConfiguration
        {
            LabelNames = ["evento"],
            Buckets = Histogram.ExponentialBuckets(0.001, 2, 12)
        });

    public static void Inicializar(string evento)
    {
        EventosPublicados.WithLabels(evento);
        FalhasPublicacao.WithLabels(evento);
    }
}
