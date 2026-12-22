namespace FIAP.Hackaton.ONG.DonationWorker.Domain.Events;

public sealed record DoacaoRecebidaEvent : IntegrationEvent
{
    public required Guid DoacaoId { get; init; }
    public required Guid CampanhaId { get; init; }
    public required string CampanhaTitulo { get; init; }
    public required string DoadorId { get; init; }
    public required string DoadorNome { get; init; }
    public required string DoadorEmail { get; init; }
    public required decimal Valor { get; init; }
    public required DateTime RecebidaEm { get; init; }
}

public sealed record DoacaoProcessadaEvent : IntegrationEvent
{
    public required Guid DoacaoId { get; init; }
    public required Guid CampanhaId { get; init; }
    public required string CampanhaTitulo { get; init; }
    public required string DoadorId { get; init; }
    public required string DoadorNome { get; init; }
    public required decimal Valor { get; init; }
    public required DateTime RecebidaEm { get; init; }
    public required DateTime ProcessadaEm { get; init; }
    public required decimal ValorArrecadadoCampanha { get; init; }
    public required decimal MetaFinanceira { get; init; }
    public required int TotalDoacoesCampanha { get; init; }
}

public sealed record DoacaoRejeitadaEvent : IntegrationEvent
{
    public required Guid DoacaoId { get; init; }
    public required Guid CampanhaId { get; init; }
    public required string CampanhaTitulo { get; init; }
    public required string DoadorId { get; init; }
    public required string DoadorNome { get; init; }
    public required decimal Valor { get; init; }
    public required string Motivo { get; init; }
    public required DateTime RecebidaEm { get; init; }
    public required DateTime RejeitadaEm { get; init; }
}
