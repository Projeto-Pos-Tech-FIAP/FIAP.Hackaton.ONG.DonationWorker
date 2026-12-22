using FIAP.Hackaton.ONG.DonationWorker.Domain.Events;

namespace FIAP.Hackaton.ONG.DonationWorker.Domain.Entities;

public enum StatusDoacao
{
    Processada = 1,
    Rejeitada = 2
}

public sealed class Doacao
{
    public Guid Id { get; private init; }
    public Guid CampanhaId { get; private init; }
    public string CampanhaTitulo { get; private init; } = string.Empty;
    public string DoadorId { get; private init; } = string.Empty;
    public string DoadorNome { get; private init; } = string.Empty;
    public string DoadorEmail { get; private init; } = string.Empty;
    public decimal Valor { get; private init; }
    public StatusDoacao Status { get; private init; }
    public string? Motivo { get; private init; }
    public DateTime RecebidaEm { get; private init; }
    public DateTime ProcessadaEm { get; private init; }
    public string? CorrelationId { get; private init; }

    private Doacao()
    {
    }

    public static Doacao Processada(DoacaoRecebidaEvent evento, string campanhaTitulo, DateTime agora) =>
        Criar(evento, campanhaTitulo, StatusDoacao.Processada, null, agora);

    public static Doacao Rejeitada(DoacaoRecebidaEvent evento, string campanhaTitulo, string motivo, DateTime agora) =>
        Criar(evento, campanhaTitulo, StatusDoacao.Rejeitada, motivo, agora);

    public static Doacao Restaurar(
        Guid id,
        Guid campanhaId,
        string campanhaTitulo,
        string doadorId,
        string doadorNome,
        string doadorEmail,
        decimal valor,
        StatusDoacao status,
        string? motivo,
        DateTime recebidaEm,
        DateTime processadaEm,
        string? correlationId) => new()
    {
        Id = id,
        CampanhaId = campanhaId,
        CampanhaTitulo = campanhaTitulo,
        DoadorId = doadorId,
        DoadorNome = doadorNome,
        DoadorEmail = doadorEmail,
        Valor = valor,
        Status = status,
        Motivo = motivo,
        RecebidaEm = recebidaEm,
        ProcessadaEm = processadaEm,
        CorrelationId = correlationId
    };

    private static Doacao Criar(DoacaoRecebidaEvent evento, string campanhaTitulo, StatusDoacao status, string? motivo, DateTime agora) => new()
    {
        Id = evento.DoacaoId,
        CampanhaId = evento.CampanhaId,
        CampanhaTitulo = campanhaTitulo,
        DoadorId = evento.DoadorId,
        DoadorNome = evento.DoadorNome,
        DoadorEmail = evento.DoadorEmail,
        Valor = evento.Valor,
        Status = status,
        Motivo = motivo,
        RecebidaEm = evento.RecebidaEm,
        ProcessadaEm = agora,
        CorrelationId = evento.CorrelationId
    };
}
