using FIAP.Hackaton.ONG.DonationWorker.Domain.Events;
using RabbitMQ.Client;

namespace FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Messaging;

public static class RabbitMqTopology
{
    public const string EventsExchange = "conexao-solidaria.events";
    public const string DeadLetterExchange = "conexao-solidaria.dlx";
    public const string FilaDonationWorker = "donation-worker.doacao-recebida";
    public const string FilaBffDashboard = "bff.dashboard";
    public const int DeliveryLimit = 5;

    public static IReadOnlyList<(string Fila, string[] RoutingKeys)> Filas { get; } =
    [
        (FilaDonationWorker, [RoutingKeys.DoacaoRecebida]),
        (FilaBffDashboard,
        [
            RoutingKeys.CampanhaCriada,
            RoutingKeys.CampanhaAtualizada,
            RoutingKeys.DoadorCadastrado,
            RoutingKeys.DoacaoRecebida,
            RoutingKeys.DoacaoProcessada,
            RoutingKeys.DoacaoRejeitada
        ])
    ];

    public static string FilaDeadLetter(string fila) => $"{fila}.dlq";

    public static async Task DeclararAsync(IChannel channel, CancellationToken cancellationToken)
    {
        await channel.ExchangeDeclareAsync(EventsExchange, ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: cancellationToken);
        await channel.ExchangeDeclareAsync(DeadLetterExchange, ExchangeType.Direct, durable: true, autoDelete: false, cancellationToken: cancellationToken);

        foreach (var (fila, routingKeys) in Filas)
        {
            var dlq = FilaDeadLetter(fila);

            await channel.QueueDeclareAsync(
                dlq,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: new Dictionary<string, object?> { ["x-queue-type"] = "quorum" },
                cancellationToken: cancellationToken);

            await channel.QueueBindAsync(dlq, DeadLetterExchange, fila, cancellationToken: cancellationToken);

            await channel.QueueDeclareAsync(
                fila,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: new Dictionary<string, object?>
                {
                    ["x-queue-type"] = "quorum",
                    ["x-delivery-limit"] = DeliveryLimit,
                    ["x-dead-letter-exchange"] = DeadLetterExchange,
                    ["x-dead-letter-routing-key"] = fila
                },
                cancellationToken: cancellationToken);

            foreach (var routingKey in routingKeys)
                await channel.QueueBindAsync(fila, EventsExchange, routingKey, cancellationToken: cancellationToken);
        }
    }
}
