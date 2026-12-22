using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Messaging;

public interface IRabbitMqConnection
{
    bool IsConnected { get; }
    Task<IConnection> GetConnectionAsync(CancellationToken cancellationToken);
}

public sealed class RabbitMqConnection : IRabbitMqConnection, IAsyncDisposable
{
    private readonly ConnectionFactory _factory;
    private readonly ILogger<RabbitMqConnection> _logger;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private IConnection? _connection;

    public RabbitMqConnection(IOptions<RabbitMqSettings> options, ILogger<RabbitMqConnection> logger)
    {
        var settings = options.Value;
        _logger = logger;
        _factory = new ConnectionFactory
        {
            HostName = settings.HostName,
            Port = settings.Port,
            UserName = settings.UserName,
            Password = settings.Password,
            VirtualHost = settings.VirtualHost,
            ClientProvidedName = settings.ClientName,
            AutomaticRecoveryEnabled = true,
            TopologyRecoveryEnabled = true,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(5),
            RequestedConnectionTimeout = TimeSpan.FromSeconds(10)
        };
    }

    public bool IsConnected => _connection is { IsOpen: true };

    public async Task<IConnection> GetConnectionAsync(CancellationToken cancellationToken)
    {
        if (_connection is not null)
            return _connection;

        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (_connection is not null)
                return _connection;

            _connection = await _factory.CreateConnectionAsync(cancellationToken);
            _logger.LogInformation(
                "Conectado ao RabbitMQ em {Host}:{Port} como {Cliente}",
                _factory.HostName, _factory.Port, _factory.ClientProvidedName);

            return _connection;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is null)
            return;

        try
        {
            await _connection.CloseAsync();
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Falha ao fechar a conexão com o RabbitMQ");
        }

        _connection.Dispose();
        _lock.Dispose();
    }
}
