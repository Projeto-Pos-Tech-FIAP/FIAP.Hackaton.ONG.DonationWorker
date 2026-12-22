using FIAP.Hackaton.ONG.DonationWorker.Application.Interfaces;
using FIAP.Hackaton.ONG.DonationWorker.Application.Services;
using FIAP.Hackaton.ONG.DonationWorker.Domain.Entities;
using FIAP.Hackaton.ONG.DonationWorker.Domain.Events;
using FIAP.Hackaton.ONG.DonationWorker.Domain.Interfaces;
using FIAP.Hackaton.ONG.DonationWorker.Domain.Ledger;
using FIAP.Hackaton.ONG.DonationWorker.Tests.Support;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace FIAP.Hackaton.ONG.DonationWorker.Tests.Application;

public class ProcessarDoacaoHandlerTests
{
    private readonly Mock<ICampanhaLedger> _ledger = new();
    private readonly Mock<IDoacaoRepository> _doacoes = new();
    private readonly Mock<IEventPublisher> _publisher = new();
    private readonly Mock<IDonationMetrics> _metrics = new();
    private readonly ProcessarDoacaoHandler _handler;

    public ProcessarDoacaoHandlerTests()
    {
        _handler = new ProcessarDoacaoHandler(
            _ledger.Object,
            _doacoes.Object,
            _publisher.Object,
            _metrics.Object,
            new FixedTimeProvider(TestData.Agora),
            NullLogger<ProcessarDoacaoHandler>.Instance);
    }

    private void LedgerRetorna(ResultadoAplicacaoDoacao resultado) =>
        _ledger
            .Setup(l => l.AplicarDoacaoAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<decimal>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(resultado);

    [Fact]
    public async Task ProcessarAsync_CampanhaAtiva_DeveCreditarValorRegistrarDoacaoEPublicarProcessada()
    {
        var evento = TestData.Evento(150m);
        LedgerRetorna(ResultadoAplicacaoDoacao.Aplicada(TestData.Campanha(arrecadado: 750m, total: 5)));

        var resultado = await _handler.ProcessarAsync(evento, CancellationToken.None);

        resultado.Tipo.Should().Be(TipoResultadoAplicacao.Aplicada);
        _ledger.Verify(l => l.AplicarDoacaoAsync(TestData.CampanhaId, evento.DoacaoId, 150m, TestData.Agora, It.IsAny<CancellationToken>()), Times.Once);
        _doacoes.Verify(d => d.RegistrarAsync(
            It.Is<Doacao>(x => x.Id == evento.DoacaoId && x.Status == StatusDoacao.Processada && x.Valor == 150m && x.ProcessadaEm == TestData.Agora),
            It.IsAny<CancellationToken>()), Times.Once);
        _publisher.Verify(p => p.PublicarAsync(
            It.Is<DoacaoProcessadaEvent>(e =>
                e.DoacaoId == evento.DoacaoId &&
                e.ValorArrecadadoCampanha == 750m &&
                e.TotalDoacoesCampanha == 5 &&
                e.MetaFinanceira == 10_000m &&
                e.CorrelationId == "corr-1"),
            RoutingKeys.DoacaoProcessada,
            It.IsAny<CancellationToken>()), Times.Once);
        _metrics.Verify(m => m.DoacaoAplicada(150m, TimeSpan.FromSeconds(2)), Times.Once);
    }

    [Fact]
    public async Task ProcessarAsync_MensagemReentregue_NaoDeveContarDuasVezesMasDeveRepublicarProcessada()
    {
        var evento = TestData.Evento(80m);
        LedgerRetorna(ResultadoAplicacaoDoacao.JaAplicada(TestData.Campanha()));

        var resultado = await _handler.ProcessarAsync(evento, CancellationToken.None);

        resultado.Tipo.Should().Be(TipoResultadoAplicacao.JaAplicada);
        _metrics.Verify(m => m.DoacaoDuplicada(), Times.Once);
        _metrics.Verify(m => m.DoacaoAplicada(It.IsAny<decimal>(), It.IsAny<TimeSpan>()), Times.Never);
        _publisher.Verify(p => p.PublicarAsync(It.IsAny<DoacaoProcessadaEvent>(), RoutingKeys.DoacaoProcessada, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ProcessarAsync_CampanhaCanceladaAntesDoProcessamento_DeveRejeitarSemCreditar()
    {
        var evento = TestData.Evento(50m);
        LedgerRetorna(ResultadoAplicacaoDoacao.Inativa(TestData.Campanha(status: "Cancelada")));

        var resultado = await _handler.ProcessarAsync(evento, CancellationToken.None);

        resultado.Tipo.Should().Be(TipoResultadoAplicacao.CampanhaInativa);
        _doacoes.Verify(d => d.RegistrarAsync(
            It.Is<Doacao>(x => x.Status == StatusDoacao.Rejeitada && x.Motivo!.Contains("cancelada")),
            It.IsAny<CancellationToken>()), Times.Once);
        _publisher.Verify(p => p.PublicarAsync(
            It.Is<DoacaoRejeitadaEvent>(e => e.DoacaoId == evento.DoacaoId && e.Motivo.Contains("cancelada")),
            RoutingKeys.DoacaoRejeitada,
            It.IsAny<CancellationToken>()), Times.Once);
        _publisher.Verify(p => p.PublicarAsync(It.IsAny<DoacaoProcessadaEvent>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _metrics.Verify(m => m.DoacaoRejeitada("CampanhaInativa"), Times.Once);
    }

    [Fact]
    public async Task ProcessarAsync_CampanhaInexistente_DeveRejeitarUsandoTituloDoEvento()
    {
        var evento = TestData.Evento();
        LedgerRetorna(ResultadoAplicacaoDoacao.Inexistente());

        await _handler.ProcessarAsync(evento, CancellationToken.None);

        _publisher.Verify(p => p.PublicarAsync(
            It.Is<DoacaoRejeitadaEvent>(e => e.CampanhaTitulo == "Natal Solidário" && e.Motivo.Contains("não existe")),
            RoutingKeys.DoacaoRejeitada,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task ProcessarAsync_ValorInvalido_DeveLancarArgumentExceptionSemTocarNoLedger(decimal valor)
    {
        var acao = () => _handler.ProcessarAsync(TestData.Evento(valor), CancellationToken.None);

        await acao.Should().ThrowAsync<ArgumentException>();
        _ledger.Verify(l => l.AplicarDoacaoAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<decimal>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ProcessarAsync_FalhaAoPublicar_DevePropagarParaAMensagemVoltarParaAFila()
    {
        LedgerRetorna(ResultadoAplicacaoDoacao.Aplicada(TestData.Campanha()));
        _publisher
            .Setup(p => p.PublicarAsync(It.IsAny<IntegrationEvent>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("broker fora"));

        var acao = () => _handler.ProcessarAsync(TestData.Evento(), CancellationToken.None);

        await acao.Should().ThrowAsync<InvalidOperationException>();
    }
}
