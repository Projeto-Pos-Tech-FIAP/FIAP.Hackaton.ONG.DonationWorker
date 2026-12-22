using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Prometheus;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Messaging.Consumers;

public sealed record MensagemRecebida(
    string RoutingKey,
    string Tipo,
    ReadOnlyMemory<byte> Corpo,
    string? MessageId,
    string? CorrelationId,
    long Tentativa);

public sealed class MensagemInvalidaException : Exception
{
    public MensagemInvalidaException(string message) : base(message)
    {
    }
}

public abstract class RabbitMqConsumer : BackgroundService
{
    private readonly IRabbitMqConnection _connection;
    private readonly RabbitMqTopologyState _topology;
    private readonly RabbitMqConsumerState _state;
    private readonly ushort _prefetch;

    protected RabbitMqConsumer(
        IRabbitMqConnection connection,
        RabbitMqTopologyState topology,
        RabbitMqConsumerState state,
        IOptions<RabbitMqSettings> options,
        ILogger logger)
    {
        _connection = connection;
        _topology = topology;
        _state = state;
        _prefetch = options.Value.PrefetchCount;
        Logger = logger;
    }

    protected ILogger Logger { get; }

    protected abstract string Fila { get; }

    protected abstract Task ProcessarAsync(MensagemRecebida mensagem, CancellationToken cancellationToken);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _state.Registrar(Fila);
        var tentativa = 0;

        while (!stoppingToken.IsCancellationRequested)
        {
            IChannel? channel = null;
            try
            {
                if (!_topology.Pronta)
                {
                    await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
                    continue;
                }

                var connection = await _connection.GetConnectionAsync(stoppingToken);
                channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
                await channel.BasicQosAsync(0, _prefetch, false, stoppingToken);

                var consumer = new AsyncEventingBasicConsumer(channel);
                var canal = channel;
                consumer.ReceivedAsync += (_, entrega) => TratarAsync(canal, entrega, stoppingToken);

                await channel.BasicConsumeAsync(Fila, autoAck: false, consumer, stoppingToken);
                _state.Marcar(Fila, true);
                tentativa = 0;
                Logger.LogInformation("Consumindo a fila {Fila} (prefetch {Prefetch})", Fila, _prefetch);

                while (!stoppingToken.IsCancellationRequested && (channel.IsOpen || !connection.IsOpen))
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);

                _state.Marcar(Fila, false);
                Logger.LogWarning("Canal da fila {Fila} foi fechado; recriando o consumidor", Fila);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _state.Marcar(Fila, false);
                tentativa++;
                var espera = TimeSpan.FromSeconds(Math.Min(30, Math.Pow(2, Math.Min(tentativa, 5))));
                Logger.LogWarning(ex, "Falha ao consumir a fila {Fila} (tentativa {Tentativa}). Nova tentativa em {Espera}", Fila, tentativa, espera);
                await Task.Delay(espera, stoppingToken);
            }
            finally
            {
                if (channel is not null)
                    await DescartarAsync(channel);
            }
        }

        _state.Marcar(Fila, false);
    }

    private async Task TratarAsync(IChannel channel, BasicDeliverEventArgs entrega, CancellationToken cancellationToken)
    {
        var propriedades = entrega.BasicProperties;
        var mensagem = new MensagemRecebida(
            entrega.RoutingKey,
            propriedades.Type ?? entrega.RoutingKey,
            entrega.Body.ToArray(),
            propriedades.MessageId,
            propriedades.CorrelationId,
            LerTentativa(propriedades));

        using var escopo = Logger.BeginScope(new Dictionary<string, object?>
        {
            ["CorrelationId"] = mensagem.CorrelationId,
            ["MessageId"] = mensagem.MessageId,
            ["Fila"] = Fila
        });
        using var timer = ConsumerMetrics.DuracaoProcessamento.WithLabels(Fila, mensagem.Tipo).NewTimer();

        try
        {
            await ProcessarAsync(mensagem, cancellationToken);
            await channel.BasicAckAsync(entrega.DeliveryTag, multiple: false, cancellationToken);
            ConsumerMetrics.MensagensConsumidas.WithLabels(Fila, mensagem.Tipo, "sucesso").Inc();
        }
        catch (Exception ex) when (ex is JsonException or MensagemInvalidaException or ArgumentException)
        {
            Logger.LogError(ex, "Mensagem {MessageId} ({Tipo}) inválida; enviada para a DLQ sem novas tentativas", mensagem.MessageId, mensagem.Tipo);
            await channel.BasicNackAsync(entrega.DeliveryTag, multiple: false, requeue: false, cancellationToken);
            ConsumerMetrics.MensagensConsumidas.WithLabels(Fila, mensagem.Tipo, "invalida").Inc();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            Logger.LogWarning(
                ex,
                "Falha ao processar a mensagem {MessageId} ({Tipo}), entrega {Tentativa} de {Limite}; ela volta para a fila",
                mensagem.MessageId, mensagem.Tipo, mensagem.Tentativa + 1, RabbitMqTopology.DeliveryLimit + 1);

            await Task.Delay(TimeSpan.FromSeconds(Math.Min(5, mensagem.Tentativa + 1)), cancellationToken);
            await channel.BasicNackAsync(entrega.DeliveryTag, multiple: false, requeue: true, cancellationToken);
            ConsumerMetrics.MensagensConsumidas.WithLabels(Fila, mensagem.Tipo, "erro").Inc();
        }
    }

    private static long LerTentativa(IReadOnlyBasicProperties propriedades)
    {
        if (propriedades.Headers is null || !propriedades.Headers.TryGetValue("x-delivery-count", out var valor) || valor is null)
            return 0;

        return valor switch
        {
            long l => l,
            int i => i,
            byte[] bytes when long.TryParse(System.Text.Encoding.UTF8.GetString(bytes), out var parsed) => parsed,
            _ => 0
        };
    }

    private async Task DescartarAsync(IChannel channel)
    {
        try
        {
            await channel.DisposeAsync();
        }
        catch (Exception ex)
        {
            Logger.LogDebug(ex, "Falha ao descartar o canal da fila {Fila}", Fila);
        }
    }
}
