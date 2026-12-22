using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;

namespace FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Persistence;

public sealed class MongoHealthCheck : IHealthCheck
{
    private readonly IMongoClient _client;
    private readonly string _database;

    public MongoHealthCheck(IMongoClient client, IOptions<MongoDbSettings> options)
    {
        _client = client;
        _database = options.Value.Database;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await _client.GetDatabase(_database)
                .RunCommandAsync((Command<BsonDocument>)"{ ping: 1 }", cancellationToken: cancellationToken);

            return HealthCheckResult.Healthy($"MongoDB respondendo (database {_database}).");
        }
        catch (Exception ex)
        {
            return new HealthCheckResult(context.Registration.FailureStatus, "MongoDB indisponível.", ex);
        }
    }
}
