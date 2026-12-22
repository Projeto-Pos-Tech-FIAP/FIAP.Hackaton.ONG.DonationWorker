using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Messaging;

public sealed class RabbitMqTopologyState
{
    private volatile bool _pronta;

    public bool Pronta => _pronta;

    public void MarcarPronta() => _pronta = true;
}

public sealed class RabbitMqTopologyInitializer : BackgroundService
{
    private readonly IRabbitMqConnection _connection;
    private readonly RabbitMqTopologyState _state;
    private readonly ILogger<RabbitMqTopologyInitializer> _logger;

    public RabbitMqTopologyInitializer(
        IRabbitMqConnection connection,
        RabbitMqTopologyState state,
        ILogger<RabbitMqTopologyInitializer> logger)
    {
        _connection = connection;
        _state = state;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var tentativa = 0;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var connection = await _connection.GetConnectionAsync(stoppingToken);
                await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
                await RabbitMqTopology.DeclararAsync(channel, stoppingToken);
                _state.MarcarPronta();

                _logger.LogInformation(
                    "Topologia do RabbitMQ declarada: exchange {Exchange}, filas {Filas}",
                    RabbitMqTopology.EventsExchange,
                    string.Join(", ", RabbitMqTopology.Filas.Select(f => f.Fila)));
                return;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                tentativa++;
                var espera = TimeSpan.FromSeconds(Math.Min(30, Math.Pow(2, Math.Min(tentativa, 5))));
                _logger.LogWarning(ex, "RabbitMQ indisponível (tentativa {Tentativa}). Nova tentativa em {Espera}", tentativa, espera);
                await Task.Delay(espera, stoppingToken);
            }
        }
    }
}
