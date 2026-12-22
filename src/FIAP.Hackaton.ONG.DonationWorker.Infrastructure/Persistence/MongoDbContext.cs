using FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Persistence.Documents;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Persistence;

public sealed class MongoDbContext
{
    public const string CampanhasCollection = "campanhas";
    public const string DoacoesCollection = "doacoes";

    public MongoDbContext(IMongoClient client, IOptions<MongoDbSettings> options)
    {
        Database = client.GetDatabase(options.Value.Database);
    }

    public IMongoDatabase Database { get; }

    public IMongoCollection<CampanhaLedgerDocument> Campanhas => Database.GetCollection<CampanhaLedgerDocument>(CampanhasCollection);

    public IMongoCollection<DoacaoDocument> Doacoes => Database.GetCollection<DoacaoDocument>(DoacoesCollection);
}
