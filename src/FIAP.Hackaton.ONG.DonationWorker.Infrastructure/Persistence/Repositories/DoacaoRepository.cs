using FIAP.Hackaton.ONG.DonationWorker.Domain.Entities;
using FIAP.Hackaton.ONG.DonationWorker.Domain.Interfaces;
using FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Persistence.Documents;
using MongoDB.Driver;

namespace FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Persistence.Repositories;

public sealed class DoacaoRepository : IDoacaoRepository
{
    private readonly IMongoCollection<DoacaoDocument> _doacoes;

    public DoacaoRepository(MongoDbContext context)
    {
        _doacoes = context.Doacoes;
    }

    public Task RegistrarAsync(Doacao doacao, CancellationToken cancellationToken)
    {
        var documento = DoacaoDocument.FromDomain(doacao);

        var atualizacao = Builders<DoacaoDocument>.Update
            .SetOnInsert(d => d.CampanhaId, documento.CampanhaId)
            .SetOnInsert(d => d.CampanhaTitulo, documento.CampanhaTitulo)
            .SetOnInsert(d => d.DoadorId, documento.DoadorId)
            .SetOnInsert(d => d.DoadorNome, documento.DoadorNome)
            .SetOnInsert(d => d.DoadorEmail, documento.DoadorEmail)
            .SetOnInsert(d => d.Valor, documento.Valor)
            .SetOnInsert(d => d.Status, documento.Status)
            .SetOnInsert(d => d.Motivo, documento.Motivo)
            .SetOnInsert(d => d.RecebidaEm, documento.RecebidaEm)
            .SetOnInsert(d => d.ProcessadaEm, documento.ProcessadaEm)
            .SetOnInsert(d => d.CorrelationId, documento.CorrelationId);

        return _doacoes.UpdateOneAsync(
            d => d.Id == documento.Id,
            atualizacao,
            new UpdateOptions { IsUpsert = true },
            cancellationToken);
    }
}
