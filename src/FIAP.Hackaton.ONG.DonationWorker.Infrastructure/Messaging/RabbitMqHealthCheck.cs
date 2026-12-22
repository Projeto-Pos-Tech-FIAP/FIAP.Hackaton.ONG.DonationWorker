using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Messaging;

public sealed class RabbitMqHealthCheck : IHealthCheck
{
    private readonly IRabbitMqConnection _connection;
    private readonly RabbitMqTopologyState _topology;

    public RabbitMqHealthCheck(IRabbitMqConnection connection, RabbitMqTopologyState topology)
    {
        _connection = connection;
        _topology = topology;
    }

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        if (!_topology.Pronta)
            return Task.FromResult(new HealthCheckResult(context.Registration.FailureStatus, "Topologia do RabbitMQ ainda não declarada."));

        if (!_connection.IsConnected)
            return Task.FromResult(new HealthCheckResult(context.Registration.FailureStatus, "Sem conexão com o RabbitMQ."));

        return Task.FromResult(HealthCheckResult.Healthy("Conectado ao RabbitMQ e topologia declarada."));
    }
}
