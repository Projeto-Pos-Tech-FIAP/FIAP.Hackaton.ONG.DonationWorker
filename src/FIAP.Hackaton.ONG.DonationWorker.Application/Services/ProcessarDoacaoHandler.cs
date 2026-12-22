using FIAP.Hackaton.ONG.DonationWorker.Application.Interfaces;
using FIAP.Hackaton.ONG.DonationWorker.Domain.Entities;
using FIAP.Hackaton.ONG.DonationWorker.Domain.Events;
using FIAP.Hackaton.ONG.DonationWorker.Domain.Interfaces;
using FIAP.Hackaton.ONG.DonationWorker.Domain.Ledger;
using Microsoft.Extensions.Logging;

namespace FIAP.Hackaton.ONG.DonationWorker.Application.Services;

public interface IProcessarDoacaoHandler
{
    Task<ResultadoAplicacaoDoacao> ProcessarAsync(DoacaoRecebidaEvent evento, CancellationToken cancellationToken);
}

public sealed class ProcessarDoacaoHandler : IProcessarDoacaoHandler
{
    private readonly ICampanhaLedger _ledger;
    private readonly IDoacaoRepository _doacoes;
    private readonly IEventPublisher _publisher;
    private readonly IDonationMetrics _metrics;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ProcessarDoacaoHandler> _logger;

    public ProcessarDoacaoHandler(
        ICampanhaLedger ledger,
        IDoacaoRepository doacoes,
        IEventPublisher publisher,
        IDonationMetrics metrics,
        TimeProvider timeProvider,
        ILogger<ProcessarDoacaoHandler> logger)
    {
        _ledger = ledger;
        _doacoes = doacoes;
        _publisher = publisher;
        _metrics = metrics;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<ResultadoAplicacaoDoacao> ProcessarAsync(DoacaoRecebidaEvent evento, CancellationToken cancellationToken)
    {
        if (evento.Valor <= 0)
            throw new ArgumentException($"Doação {evento.DoacaoId} com valor inválido ({evento.Valor}).", nameof(evento));

        var agora = _timeProvider.GetUtcNow().UtcDateTime;
        var resultado = await _ledger.AplicarDoacaoAsync(evento.CampanhaId, evento.DoacaoId, evento.Valor, agora, cancellationToken);

        if (resultado.ValorContabilizado)
            await ConfirmarAsync(evento, resultado, agora, cancellationToken);
        else
            await RejeitarAsync(evento, resultado, agora, cancellationToken);

        return resultado;
    }

    private async Task ConfirmarAsync(
        DoacaoRecebidaEvent evento,
        ResultadoAplicacaoDoacao resultado,
        DateTime agora,
        CancellationToken cancellationToken)
    {
        var campanha = resultado.Campanha!;

        await _doacoes.RegistrarAsync(Doacao.Processada(evento, campanha.Titulo, agora), cancellationToken);

        await _publisher.PublicarAsync(new DoacaoProcessadaEvent
        {
            DoacaoId = evento.DoacaoId,
            CampanhaId = campanha.Id,
            CampanhaTitulo = campanha.Titulo,
            DoadorId = evento.DoadorId,
            DoadorNome = evento.DoadorNome,
            Valor = evento.Valor,
            RecebidaEm = evento.RecebidaEm,
            ProcessadaEm = agora,
            ValorArrecadadoCampanha = campanha.ValorArrecadado,
            MetaFinanceira = campanha.MetaFinanceira,
            TotalDoacoesCampanha = campanha.TotalDoacoes,
            CorrelationId = evento.CorrelationId
        }, RoutingKeys.DoacaoProcessada, cancellationToken);

        if (resultado.Tipo == TipoResultadoAplicacao.Aplicada)
        {
            _metrics.DoacaoAplicada(evento.Valor, agora - evento.RecebidaEm);
            _logger.LogInformation(
                "Doação {DoacaoId} de {Valor} aplicada à campanha {CampanhaId}. Arrecadado: {Arrecadado} de {Meta}",
                evento.DoacaoId, evento.Valor, campanha.Id, campanha.ValorArrecadado, campanha.MetaFinanceira);
        }
        else
        {
            _metrics.DoacaoDuplicada();
            _logger.LogWarning(
                "Doação {DoacaoId} já havia sido contabilizada na campanha {CampanhaId}; mensagem reentregue ignorada",
                evento.DoacaoId, campanha.Id);
        }
    }

    private async Task RejeitarAsync(
        DoacaoRecebidaEvent evento,
        ResultadoAplicacaoDoacao resultado,
        DateTime agora,
        CancellationToken cancellationToken)
    {
        var motivo = resultado.MotivoRejeicao();
        var titulo = resultado.Campanha?.Titulo ?? evento.CampanhaTitulo;

        await _doacoes.RegistrarAsync(Doacao.Rejeitada(evento, titulo, motivo, agora), cancellationToken);

        await _publisher.PublicarAsync(new DoacaoRejeitadaEvent
        {
            DoacaoId = evento.DoacaoId,
            CampanhaId = evento.CampanhaId,
            CampanhaTitulo = titulo,
            DoadorId = evento.DoadorId,
            DoadorNome = evento.DoadorNome,
            Valor = evento.Valor,
            Motivo = motivo,
            RecebidaEm = evento.RecebidaEm,
            RejeitadaEm = agora,
            CorrelationId = evento.CorrelationId
        }, RoutingKeys.DoacaoRejeitada, cancellationToken);

        _metrics.DoacaoRejeitada(resultado.Tipo.ToString());
        _logger.LogWarning("Doação {DoacaoId} rejeitada: {Motivo}", evento.DoacaoId, motivo);
    }
}
