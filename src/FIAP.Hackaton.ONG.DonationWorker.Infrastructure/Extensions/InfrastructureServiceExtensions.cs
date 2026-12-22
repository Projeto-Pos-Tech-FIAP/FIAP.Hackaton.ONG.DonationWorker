using FIAP.Hackaton.ONG.DonationWorker.Application.Interfaces;
using FIAP.Hackaton.ONG.DonationWorker.Domain.Interfaces;
using FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Messaging;
using FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Messaging.Consumers;
using FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Observability;
using FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Persistence;
using FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Persistence.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Extensions;

public static class InfrastructureServiceExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        MongoConfiguration.Registrar();

        services.Configure<MongoDbSettings>(configuration.GetSection(MongoDbSettings.SectionName));
        services.AddSingleton<IMongoClient>(sp =>
        {
            var settings = sp.GetRequiredService<IOptions<MongoDbSettings>>().Value;
            var clientSettings = MongoClientSettings.FromConnectionString(settings.ConnectionString);
            clientSettings.ServerSelectionTimeout = TimeSpan.FromSeconds(5);
            clientSettings.ApplicationName = "donation-worker";
            return new MongoClient(clientSettings);
        });
        services.AddSingleton<MongoDbContext>();
        services.AddScoped<ICampanhaLedger, CampanhaLedgerRepository>();
        services.AddScoped<IDoacaoRepository, DoacaoRepository>();
        services.AddHostedService<MongoIndexesInitializer>();

        services.AddRabbitMqMessaging(configuration);
        services.AddSingleton<RabbitMqConsumerState>();
        services.AddHostedService<DoacaoRecebidaConsumer>();

        services.AddSingleton<IDonationMetrics, DonationMetrics>();

        return services;
    }

    public static IHealthChecksBuilder AddInfrastructureChecks(this IHealthChecksBuilder builder) =>
        builder
            .AddCheck<MongoHealthCheck>("mongodb", HealthStatus.Unhealthy, ["ready"], TimeSpan.FromSeconds(5))
            .AddCheck<RabbitMqHealthCheck>("rabbitmq", HealthStatus.Unhealthy, ["ready"], TimeSpan.FromSeconds(5))
            .AddCheck<RabbitMqConsumersHealthCheck>("rabbitmq-consumer", HealthStatus.Unhealthy, ["ready"], TimeSpan.FromSeconds(5));
}
