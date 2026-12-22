using FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Persistence.Documents;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;

namespace FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Persistence;

public sealed class MongoIndexesInitializer : BackgroundService
{
    private readonly MongoDbContext _context;
    private readonly ILogger<MongoIndexesInitializer> _logger;

    public MongoIndexesInitializer(MongoDbContext context, ILogger<MongoIndexesInitializer> logger)
    {
        _context = context;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var tentativa = 0;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await _context.Doacoes.Indexes.CreateManyAsync(
                [
                    new CreateIndexModel<DoacaoDocument>(
                        Builders<DoacaoDocument>.IndexKeys.Ascending(d => d.CampanhaId).Descending(d => d.ProcessadaEm),
                        new CreateIndexOptions { Name = "ix_campanha_processadaEm" }),
                    new CreateIndexModel<DoacaoDocument>(
                        Builders<DoacaoDocument>.IndexKeys.Ascending(d => d.DoadorId).Descending(d => d.ProcessadaEm),
                        new CreateIndexOptions { Name = "ix_doador_processadaEm" })
                ], stoppingToken);

                _logger.LogInformation("Índices do MongoDB garantidos na coleção {Colecao}", MongoDbContext.DoacoesCollection);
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
                _logger.LogWarning(ex, "Falha ao criar índices do MongoDB (tentativa {Tentativa}). Nova tentativa em {Espera}", tentativa, espera);
                await Task.Delay(espera, stoppingToken);
            }
        }
    }
}
