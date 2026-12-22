namespace FIAP.Hackaton.ONG.DonationWorker.Application.Interfaces;

public interface IDonationMetrics
{
    void DoacaoAplicada(decimal valor, TimeSpan latenciaDesdeRecebimento);
    void DoacaoDuplicada();
    void DoacaoRejeitada(string motivo);
}
