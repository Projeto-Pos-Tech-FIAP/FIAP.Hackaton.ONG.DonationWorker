using FIAP.Hackaton.ONG.DonationWorker.Domain.Events;
using FIAP.Hackaton.ONG.DonationWorker.Domain.Ledger;

namespace FIAP.Hackaton.ONG.DonationWorker.Tests.Support;

public sealed class FixedTimeProvider : TimeProvider
{
    private readonly DateTimeOffset _agora;

    public FixedTimeProvider(DateTime agoraUtc)
    {
        _agora = new DateTimeOffset(DateTime.SpecifyKind(agoraUtc, DateTimeKind.Utc));
    }

    public override DateTimeOffset GetUtcNow() => _agora;
}

public static class TestData
{
    public static readonly DateTime Agora = new(2026, 12, 22, 15, 0, 0, DateTimeKind.Utc);
    public static readonly Guid CampanhaId = Guid.Parse("8d0b8b7e-4c4f-4b55-9f43-2f6f4d0c0a11");

    public static DoacaoRecebidaEvent Evento(decimal valor = 100m, Guid? doacaoId = null) => new()
    {
        DoacaoId = doacaoId ?? Guid.NewGuid(),
        CampanhaId = CampanhaId,
        CampanhaTitulo = "Natal Solidário",
        DoadorId = "doador-1",
        DoadorNome = "Maria Souza",
        DoadorEmail = "maria@email.com",
        Valor = valor,
        RecebidaEm = Agora.AddSeconds(-2),
        CorrelationId = "corr-1"
    };

    public static SituacaoCampanha Campanha(decimal arrecadado = 600m, int total = 4, string status = "Ativa") =>
        new(CampanhaId, "Natal Solidário", status, 10_000m, arrecadado, total);
}
