using FIAP.Hackaton.ONG.DonationWorker.Application.Exceptions;
using FIAP.Hackaton.ONG.DonationWorker.Application.Interfaces;
using FIAP.Hackaton.ONG.DonationWorker.Domain.Events;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Prometheus;
using RabbitMQ.Client;

namespace FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Messaging;

public sealed class RabbitMqEventPublisher : IEventPublisher, IAsyncDisposable
{
    private readonly IRabbitMqConnection _connection;
    private readonly ILogger<RabbitMqEventPublisher> _logger;
    private readonly string _appId;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private IChannel? _channel;

    public RabbitMqEventPublisher(
        IRabbitMqConnection connection,
        IOptions<RabbitMqSettings> options,
        ILogger<RabbitMqEventPublisher> logger)
    {
        _connection = connection;
        _logger = logger;
        _appId = options.Value.ClientName;
    }

    public async Task PublicarAsync(IntegrationEvent evento, string routingKey, CancellationToken cancellationToken)
    {
        var tipo = evento.GetType().Name;
        MessagingMetrics.Inicializar(tipo);
        var corpo = MessageSerializer.Serializar(evento);
        var propriedades = new BasicProperties
        {
            MessageId = evento.EventId.ToString(),
            Type = tipo,
            CorrelationId = evento.CorrelationId,
            ContentType = "application/json",
            ContentEncoding = "utf-8",
            DeliveryMode = DeliveryModes.Persistent,
            Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds()),
            AppId = _appId
        };

        await _lock.WaitAsync(cancellationToken);
        try
        {
            using var timer = MessagingMetrics.DuracaoPublicacao.WithLabels(tipo).NewTimer();
            var channel = await ObterCanalAsync(cancellationToken);

            await channel.BasicPublishAsync(
                RabbitMqTopology.EventsExchange,
                routingKey,
                mandatory: true,
                basicProperties: propriedades,
                body: corpo,
                cancellationToken: cancellationToken);

            MessagingMetrics.EventosPublicados.WithLabels(tipo).Inc();
            _logger.LogInformation(
                "Evento {Evento} {EventId} publicado em {Exchange} com routing key {RoutingKey} (correlação {CorrelationId})",
                tipo, evento.EventId, RabbitMqTopology.EventsExchange, routingKey, evento.CorrelationId);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            MessagingMetrics.FalhasPublicacao.WithLabels(tipo).Inc();
            _logger.LogError(ex, "Falha ao publicar o evento {Evento} {EventId}", tipo, evento.EventId);
            await DescartarCanalAsync();
            throw new EventPublishException("Não foi possível publicar o evento no broker de mensageria.", ex);
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task<IChannel> ObterCanalAsync(CancellationToken cancellationToken)
    {
        if (_channel is { IsOpen: true })
            return _channel;

        await DescartarCanalAsync();

        var connection = await _connection.GetConnectionAsync(cancellationToken);
        _channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
            cancellationToken);

        return _channel;
    }

    private async Task DescartarCanalAsync()
    {
        if (_channel is null)
            return;

        try
        {
            await _channel.DisposeAsync();
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Falha ao descartar o canal de publicação");
        }

        _channel = null;
    }

    public async ValueTask DisposeAsync()
    {
        await DescartarCanalAsync();
        _lock.Dispose();
    }
}
