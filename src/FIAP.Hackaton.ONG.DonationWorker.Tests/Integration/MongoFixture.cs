using FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Persistence;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using Testcontainers.MongoDb;

namespace FIAP.Hackaton.ONG.DonationWorker.Tests.Integration;

public sealed class MongoFixture : IAsyncLifetime
{
    private static readonly bool EmIntegracaoContinua = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("CI"));
    private static readonly TimeSpan EsperaMaxima = TimeSpan.FromSeconds(EmIntegracaoContinua ? 180 : 15);

    private MongoDbContainer? _container;

    public bool Disponivel { get; private set; }
    public string MotivoIndisponivel { get; private set; } = string.Empty;
    public IMongoClient Client { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        MongoConfiguration.Registrar();
        try
        {
            _container = await Task.Run(async () =>
            {
                var container = new MongoDbBuilder("mongo:7.0").Build();
                await container.StartAsync();
                return container;
            }).WaitAsync(EsperaMaxima);
            Client = new MongoClient(_container.GetConnectionString());
            Disponivel = true;
        }
        catch (Exception ex) when (!EmIntegracaoContinua)
        {
            MotivoIndisponivel = $"Docker indisponível para o Testcontainers ({ex.GetType().Name}); na CI estes testes rodam.";
        }
    }

    public async Task DisposeAsync()
    {
        if (_container is not null)
            await _container.DisposeAsync();
    }

    public MongoDbContext NovoContexto() =>
        new(Client, Options.Create(new MongoDbSettings { Database = $"teste_{Guid.NewGuid():N}" }));
}

[CollectionDefinition(Nome)]
public sealed class MongoCollection : ICollectionFixture<MongoFixture>
{
    public const string Nome = "mongodb";
}
