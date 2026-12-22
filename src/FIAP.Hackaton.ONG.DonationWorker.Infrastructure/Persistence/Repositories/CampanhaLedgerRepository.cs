using FIAP.Hackaton.ONG.DonationWorker.Domain.Interfaces;
using FIAP.Hackaton.ONG.DonationWorker.Domain.Ledger;
using FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Persistence.Documents;
using MongoDB.Driver;

namespace FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Persistence.Repositories;

public sealed class CampanhaLedgerRepository : ICampanhaLedger
{
    public const string StatusAtiva = "Ativa";
    public const int JanelaIdempotencia = 500;

    private static readonly ProjectionDefinition<CampanhaLedgerDocument> SemHistorico =
        Builders<CampanhaLedgerDocument>.Projection.Exclude(d => d.DoacoesProcessadas);

    private readonly IMongoCollection<CampanhaLedgerDocument> _campanhas;

    public CampanhaLedgerRepository(MongoDbContext context)
    {
        _campanhas = context.Campanhas;
    }

    public async Task<ResultadoAplicacaoDoacao> AplicarDoacaoAsync(
        Guid campanhaId,
        Guid doacaoId,
        decimal valor,
        DateTime agora,
        CancellationToken cancellationToken)
    {
        var filtro = Builders<CampanhaLedgerDocument>.Filter.And(
            Builders<CampanhaLedgerDocument>.Filter.Eq(d => d.Id, campanhaId),
            Builders<CampanhaLedgerDocument>.Filter.Eq(d => d.Status, StatusAtiva),
            Builders<CampanhaLedgerDocument>.Filter.AnyNe(d => d.DoacoesProcessadas, doacaoId));

        var atualizacao = Builders<CampanhaLedgerDocument>.Update
            .Inc(d => d.ValorArrecadado, valor)
            .Inc(d => d.TotalDoacoes, 1)
            .PushEach(d => d.DoacoesProcessadas, [doacaoId], slice: -JanelaIdempotencia)
            .Set(d => d.AtualizadaEm, agora);

        var aplicada = await _campanhas.FindOneAndUpdateAsync(
            filtro,
            atualizacao,
            new FindOneAndUpdateOptions<CampanhaLedgerDocument>
            {
                ReturnDocument = ReturnDocument.After,
                Projection = SemHistorico
            },
            cancellationToken);

        if (aplicada is not null)
            return ResultadoAplicacaoDoacao.Aplicada(aplicada.ToSituacao());

        var atual = await _campanhas
            .Find(d => d.Id == campanhaId)
            .Project<CampanhaLedgerDocument>(SemHistorico)
            .FirstOrDefaultAsync(cancellationToken);

        if (atual is null)
            return ResultadoAplicacaoDoacao.Inexistente();

        var jaAplicada = await _campanhas.CountDocumentsAsync(
            Builders<CampanhaLedgerDocument>.Filter.And(
                Builders<CampanhaLedgerDocument>.Filter.Eq(d => d.Id, campanhaId),
                Builders<CampanhaLedgerDocument>.Filter.AnyEq(d => d.DoacoesProcessadas, doacaoId)),
            cancellationToken: cancellationToken) > 0;

        return jaAplicada
            ? ResultadoAplicacaoDoacao.JaAplicada(atual.ToSituacao())
            : ResultadoAplicacaoDoacao.Inativa(atual.ToSituacao());
    }
}
