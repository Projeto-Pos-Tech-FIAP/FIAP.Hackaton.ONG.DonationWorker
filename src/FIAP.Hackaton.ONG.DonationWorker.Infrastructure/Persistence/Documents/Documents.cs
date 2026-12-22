using FIAP.Hackaton.ONG.DonationWorker.Domain.Entities;
using FIAP.Hackaton.ONG.DonationWorker.Domain.Ledger;
using MongoDB.Bson.Serialization.Attributes;

namespace FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Persistence.Documents;

public sealed class CampanhaLedgerDocument
{
    [BsonId]
    public Guid Id { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public decimal MetaFinanceira { get; set; }
    public decimal ValorArrecadado { get; set; }
    public int TotalDoacoes { get; set; }
    public List<Guid> DoacoesProcessadas { get; set; } = [];
    public DateTime AtualizadaEm { get; set; }

    public SituacaoCampanha ToSituacao() => new(Id, Titulo, Status, MetaFinanceira, ValorArrecadado, TotalDoacoes);
}

public sealed class DoacaoDocument
{
    [BsonId]
    public Guid Id { get; set; }
    public Guid CampanhaId { get; set; }
    public string CampanhaTitulo { get; set; } = string.Empty;
    public string DoadorId { get; set; } = string.Empty;
    public string DoadorNome { get; set; } = string.Empty;
    public string DoadorEmail { get; set; } = string.Empty;
    public decimal Valor { get; set; }
    public StatusDoacao Status { get; set; }
    public string? Motivo { get; set; }
    public DateTime RecebidaEm { get; set; }
    public DateTime ProcessadaEm { get; set; }
    public string? CorrelationId { get; set; }

    public static DoacaoDocument FromDomain(Doacao doacao) => new()
    {
        Id = doacao.Id,
        CampanhaId = doacao.CampanhaId,
        CampanhaTitulo = doacao.CampanhaTitulo,
        DoadorId = doacao.DoadorId,
        DoadorNome = doacao.DoadorNome,
        DoadorEmail = doacao.DoadorEmail,
        Valor = doacao.Valor,
        Status = doacao.Status,
        Motivo = doacao.Motivo,
        RecebidaEm = doacao.RecebidaEm,
        ProcessadaEm = doacao.ProcessadaEm,
        CorrelationId = doacao.CorrelationId
    };
}
