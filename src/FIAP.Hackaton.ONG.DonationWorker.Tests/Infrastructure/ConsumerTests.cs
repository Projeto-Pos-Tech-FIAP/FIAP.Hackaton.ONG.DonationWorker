using System.Text;
using System.Text.Json;
using FIAP.Hackaton.ONG.DonationWorker.Application.Services;
using FIAP.Hackaton.ONG.DonationWorker.Domain.Events;
using FIAP.Hackaton.ONG.DonationWorker.Domain.Ledger;
using FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Messaging;
using FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Messaging.Consumers;
using FIAP.Hackaton.ONG.DonationWorker.Tests.Support;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace FIAP.Hackaton.ONG.DonationWorker.Tests.Infrastructure;

public class ConsumerTests
{
    private sealed class ConsumerSobTeste : DoacaoRecebidaConsumer
    {
        public ConsumerSobTeste(IServiceScopeFactory scopeFactory)
            : base(
                scopeFactory,
                Mock.Of<IRabbitMqConnection>(),
                new RabbitMqTopologyState(),
                new RabbitMqConsumerState(),
                Options.Create(new RabbitMqSettings()),
                NullLogger<DoacaoRecebidaConsumer>.Instance)
        {
        }

        public Task Executar(MensagemRecebida mensagem) => ProcessarAsync(mensagem, CancellationToken.None);
    }

    private static (ConsumerSobTeste Consumer, Mock<IProcessarDoacaoHandler> Handler) CriarConsumer()
    {
        var handler = new Mock<IProcessarDoacaoHandler>();
        handler
            .Setup(h => h.ProcessarAsync(It.IsAny<DoacaoRecebidaEvent>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ResultadoAplicacaoDoacao.Aplicada(TestData.Campanha()));

        var services = new ServiceCollection().AddScoped(_ => handler.Object).BuildServiceProvider();
        return (new ConsumerSobTeste(services.GetRequiredService<IServiceScopeFactory>()), handler);
    }

    private static MensagemRecebida Mensagem(byte[] corpo, string routingKey = RoutingKeys.DoacaoRecebida) =>
        new(routingKey, nameof(DoacaoRecebidaEvent), corpo, "msg-1", "corr-1", 0);

    [Fact]
    public async Task ProcessarAsync_MensagemValida_DeveDesserializarEEncaminharAoHandler()
    {
        var (consumer, handler) = CriarConsumer();
        var evento = TestData.Evento(35m);

        await consumer.Executar(Mensagem(MessageSerializer.Serializar(evento)));

        handler.Verify(h => h.ProcessarAsync(
            It.Is<DoacaoRecebidaEvent>(e => e.DoacaoId == evento.DoacaoId && e.Valor == 35m && e.CampanhaId == evento.CampanhaId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ProcessarAsync_JsonMalformado_DeveLancarJsonExceptionParaIrDiretoADlq()
    {
        var (consumer, handler) = CriarConsumer();

        var acao = () => consumer.Executar(Mensagem(Encoding.UTF8.GetBytes("{ isso não é json")));

        await acao.Should().ThrowAsync<JsonException>();
        handler.Verify(h => h.ProcessarAsync(It.IsAny<DoacaoRecebidaEvent>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ProcessarAsync_EventoSemCamposObrigatorios_DeveSerConsideradoInvalido()
    {
        var (consumer, _) = CriarConsumer();

        var acao = () => consumer.Executar(Mensagem(Encoding.UTF8.GetBytes("{\"doacaoId\":\"" + Guid.NewGuid() + "\"}")));

        await acao.Should().ThrowAsync<JsonException>();
    }

    [Fact]
    public async Task ProcessarAsync_RoutingKeyInesperada_DeveSerConsideradaInvalida()
    {
        var (consumer, _) = CriarConsumer();

        var acao = () => consumer.Executar(Mensagem(MessageSerializer.Serializar(TestData.Evento()), "campanha.criada"));

        await acao.Should().ThrowAsync<MensagemInvalidaException>();
    }

    [Fact]
    public async Task ConsumersHealthCheck_DeveFicarSaudavelSoComConsumidorAtivo()
    {
        var state = new RabbitMqConsumerState();
        var check = new RabbitMqConsumersHealthCheck(state);
        var contexto = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration("rabbitmq-consumer", check, HealthStatus.Unhealthy, null)
        };

        state.Registrar(RabbitMqTopology.FilaDonationWorker);
        (await check.CheckHealthAsync(contexto)).Status.Should().Be(HealthStatus.Unhealthy);

        state.Marcar(RabbitMqTopology.FilaDonationWorker, true);
        (await check.CheckHealthAsync(contexto)).Status.Should().Be(HealthStatus.Healthy);
    }
}
