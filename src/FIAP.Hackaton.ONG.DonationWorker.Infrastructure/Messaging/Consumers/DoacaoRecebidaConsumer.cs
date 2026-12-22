using FIAP.Hackaton.ONG.DonationWorker.Application.Services;
using FIAP.Hackaton.ONG.DonationWorker.Domain.Events;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Messaging.Consumers;

public class DoacaoRecebidaConsumer : RabbitMqConsumer
{
    private readonly IServiceScopeFactory _scopeFactory;

    public DoacaoRecebidaConsumer(
        IServiceScopeFactory scopeFactory,
        IRabbitMqConnection connection,
        RabbitMqTopologyState topology,
        RabbitMqConsumerState state,
        IOptions<RabbitMqSettings> options,
        ILogger<DoacaoRecebidaConsumer> logger)
        : base(connection, topology, state, options, logger)
    {
        _scopeFactory = scopeFactory;
    }

    protected override string Fila => RabbitMqTopology.FilaDonationWorker;

    protected override async Task ProcessarAsync(MensagemRecebida mensagem, CancellationToken cancellationToken)
    {
        if (mensagem.RoutingKey != RoutingKeys.DoacaoRecebida)
            throw new MensagemInvalidaException($"Routing key inesperada na fila do worker: {mensagem.RoutingKey}.");

        var evento = MessageSerializer.Desserializar<DoacaoRecebidaEvent>(mensagem.Corpo);

        if (evento.DoacaoId == Guid.Empty || evento.CampanhaId == Guid.Empty)
            throw new MensagemInvalidaException("DoacaoRecebidaEvent sem DoacaoId ou CampanhaId.");

        Logger.LogInformation(
            "DoacaoRecebidaEvent {DoacaoId} consumido: {Valor} para a campanha {CampanhaId}",
            evento.DoacaoId, evento.Valor, evento.CampanhaId);

        await using var scope = _scopeFactory.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<IProcessarDoacaoHandler>();
        await handler.ProcessarAsync(evento, cancellationToken);
    }
}
