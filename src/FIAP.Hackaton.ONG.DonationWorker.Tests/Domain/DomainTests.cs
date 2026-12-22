using FIAP.Hackaton.ONG.DonationWorker.Domain.Entities;
using FIAP.Hackaton.ONG.DonationWorker.Domain.Ledger;
using FIAP.Hackaton.ONG.DonationWorker.Tests.Support;
using FluentAssertions;

namespace FIAP.Hackaton.ONG.DonationWorker.Tests.Domain;

public class DomainTests
{
    [Fact]
    public void Doacao_Processada_DeveCopiarDadosDoEvento()
    {
        var evento = TestData.Evento(42.5m);

        var doacao = Doacao.Processada(evento, "Natal Solidário", TestData.Agora);

        doacao.Id.Should().Be(evento.DoacaoId);
        doacao.CampanhaId.Should().Be(evento.CampanhaId);
        doacao.DoadorId.Should().Be("doador-1");
        doacao.Valor.Should().Be(42.5m);
        doacao.Status.Should().Be(StatusDoacao.Processada);
        doacao.Motivo.Should().BeNull();
        doacao.RecebidaEm.Should().Be(evento.RecebidaEm);
        doacao.ProcessadaEm.Should().Be(TestData.Agora);
        doacao.CorrelationId.Should().Be("corr-1");
    }

    [Fact]
    public void Doacao_Rejeitada_DeveGuardarMotivo()
    {
        var doacao = Doacao.Rejeitada(TestData.Evento(), "Natal", "Campanha cancelada", TestData.Agora);

        doacao.Status.Should().Be(StatusDoacao.Rejeitada);
        doacao.Motivo.Should().Be("Campanha cancelada");
    }

    [Theory]
    [InlineData(TipoResultadoAplicacao.Aplicada, true)]
    [InlineData(TipoResultadoAplicacao.JaAplicada, true)]
    [InlineData(TipoResultadoAplicacao.CampanhaInativa, false)]
    [InlineData(TipoResultadoAplicacao.CampanhaInexistente, false)]
    public void Resultado_ValorContabilizado_SoParaAplicadaOuJaAplicada(TipoResultadoAplicacao tipo, bool esperado)
    {
        new ResultadoAplicacaoDoacao(tipo, TestData.Campanha()).ValorContabilizado.Should().Be(esperado);
    }

    [Theory]
    [InlineData("Cancelada", "*cancelada*")]
    [InlineData("Concluida", "*encerrada*")]
    public void Resultado_MotivoRejeicao_DeveDiferenciarCanceladaDeEncerrada(string status, string padrao)
    {
        ResultadoAplicacaoDoacao.Inativa(TestData.Campanha(status: status)).MotivoRejeicao().Should().Match(padrao);
    }

    [Fact]
    public void Resultado_Inexistente_DeveExplicarMotivo()
    {
        ResultadoAplicacaoDoacao.Inexistente().MotivoRejeicao().Should().Contain("não existe");
    }
}
