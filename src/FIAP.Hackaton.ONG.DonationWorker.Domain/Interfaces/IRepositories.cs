using FIAP.Hackaton.ONG.DonationWorker.Domain.Entities;
using FIAP.Hackaton.ONG.DonationWorker.Domain.Ledger;

namespace FIAP.Hackaton.ONG.DonationWorker.Domain.Interfaces;

public interface ICampanhaLedger
{
    Task<ResultadoAplicacaoDoacao> AplicarDoacaoAsync(
        Guid campanhaId,
        Guid doacaoId,
        decimal valor,
        DateTime agora,
        CancellationToken cancellationToken);
}

public interface IDoacaoRepository
{
    Task RegistrarAsync(Doacao doacao, CancellationToken cancellationToken);
}
