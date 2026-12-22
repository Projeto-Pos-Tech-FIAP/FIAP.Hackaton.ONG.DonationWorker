using FIAP.Hackaton.ONG.DonationWorker.Domain.Entities;
using FIAP.Hackaton.ONG.DonationWorker.Domain.Ledger;
using FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Persistence;
using FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Persistence.Repositories;
using FIAP.Hackaton.ONG.DonationWorker.Tests.Support;
using FluentAssertions;
using MongoDB.Bson;
using MongoDB.Driver;

namespace FIAP.Hackaton.ONG.DonationWorker.Tests.Integration;

[Collection(MongoCollection.Nome)]
public class CampanhaLedgerIntegrationTests
{
    private readonly MongoFixture _mongo;

    public CampanhaLedgerIntegrationTests(MongoFixture mongo)
    {
        _mongo = mongo;
    }

    private async Task<(MongoDbContext Contexto, Guid CampanhaId)> CampanhaGravadaPelaCampaignsApi(string status = "Ativa")
    {
        var contexto = _mongo.NovoContexto();
        var id = Guid.NewGuid();
        var agora = DateTime.UtcNow;

        await contexto.Database.GetCollection<BsonDocument>(MongoDbContext.CampanhasCollection).InsertOneAsync(new BsonDocument
        {
            ["_id"] = new BsonBinaryData(id, GuidRepresentation.Standard),
            ["titulo"] = "Natal Solidário",
            ["descricao"] = "Brinquedos e cestas",
            ["dataInicio"] = agora.AddDays(-1),
            ["dataFim"] = agora.AddDays(30),
            ["metaFinanceira"] = new BsonDecimal128(10_000m),
            ["status"] = status,
            ["valorArrecadado"] = new BsonDecimal128(0m),
            ["totalDoacoes"] = 0,
            ["criadaPor"] = "gestor-1",
            ["criadaEm"] = agora,
            ["atualizadaEm"] = agora
        });

        return (contexto, id);
    }

    [SkippableFact]
    public async Task DoacoesDistintasConcorrentes_DevemSerTodasSomadasSemPerda()
    {
        Skip.IfNot(_mongo.Disponivel, _mongo.MotivoIndisponivel);
        var (contexto, campanhaId) = await CampanhaGravadaPelaCampaignsApi();
        var ledger = new CampanhaLedgerRepository(contexto);

        var resultados = await Task.WhenAll(Enumerable.Range(0, 60)
            .Select(_ => ledger.AplicarDoacaoAsync(campanhaId, Guid.NewGuid(), 12.50m, DateTime.UtcNow, CancellationToken.None)));

        resultados.Should().OnlyContain(r => r.Tipo == TipoResultadoAplicacao.Aplicada);
        var campanha = await contexto.Campanhas.Find(c => c.Id == campanhaId).FirstAsync();
        campanha.ValorArrecadado.Should().Be(750m);
        campanha.TotalDoacoes.Should().Be(60);
        campanha.Titulo.Should().Be("Natal Solidário");
    }

    [SkippableFact]
    public async Task MesmaDoacaoEntregueVariasVezesEmParalelo_DeveSerCreditadaUmaUnicaVez()
    {
        Skip.IfNot(_mongo.Disponivel, _mongo.MotivoIndisponivel);
        var (contexto, campanhaId) = await CampanhaGravadaPelaCampaignsApi();
        var ledger = new CampanhaLedgerRepository(contexto);
        var doacaoId = Guid.NewGuid();

        var resultados = await Task.WhenAll(Enumerable.Range(0, 25)
            .Select(_ => ledger.AplicarDoacaoAsync(campanhaId, doacaoId, 100m, DateTime.UtcNow, CancellationToken.None)));

        resultados.Count(r => r.Tipo == TipoResultadoAplicacao.Aplicada).Should().Be(1);
        resultados.Count(r => r.Tipo == TipoResultadoAplicacao.JaAplicada).Should().Be(24);
        var campanha = await contexto.Campanhas.Find(c => c.Id == campanhaId).FirstAsync();
        campanha.ValorArrecadado.Should().Be(100m);
        campanha.TotalDoacoes.Should().Be(1);
    }

    [SkippableFact]
    public async Task CampanhaCancelada_NaoDeveReceberCredito()
    {
        Skip.IfNot(_mongo.Disponivel, _mongo.MotivoIndisponivel);
        var (contexto, campanhaId) = await CampanhaGravadaPelaCampaignsApi(status: "Cancelada");
        var ledger = new CampanhaLedgerRepository(contexto);

        var resultado = await ledger.AplicarDoacaoAsync(campanhaId, Guid.NewGuid(), 50m, DateTime.UtcNow, CancellationToken.None);

        resultado.Tipo.Should().Be(TipoResultadoAplicacao.CampanhaInativa);
        resultado.Campanha!.Status.Should().Be("Cancelada");
        resultado.MotivoRejeicao().Should().Contain("cancelada");
        var campanha = await contexto.Campanhas.Find(c => c.Id == campanhaId).FirstAsync();
        campanha.ValorArrecadado.Should().Be(0m);
    }

    [SkippableFact]
    public async Task CampanhaInexistente_DeveSerIdentificada()
    {
        Skip.IfNot(_mongo.Disponivel, _mongo.MotivoIndisponivel);
        var ledger = new CampanhaLedgerRepository(_mongo.NovoContexto());

        var resultado = await ledger.AplicarDoacaoAsync(Guid.NewGuid(), Guid.NewGuid(), 50m, DateTime.UtcNow, CancellationToken.None);

        resultado.Tipo.Should().Be(TipoResultadoAplicacao.CampanhaInexistente);
    }

    [SkippableFact]
    public async Task JanelaDeIdempotencia_DeveGuardarApenasAsUltimasDoacoes()
    {
        Skip.IfNot(_mongo.Disponivel, _mongo.MotivoIndisponivel);
        var (contexto, campanhaId) = await CampanhaGravadaPelaCampaignsApi();
        var ledger = new CampanhaLedgerRepository(contexto);
        var total = CampanhaLedgerRepository.JanelaIdempotencia + 20;

        for (var i = 0; i < total; i++)
            await ledger.AplicarDoacaoAsync(campanhaId, Guid.NewGuid(), 1m, DateTime.UtcNow, CancellationToken.None);

        var campanha = await contexto.Campanhas.Find(c => c.Id == campanhaId).FirstAsync();
        campanha.ValorArrecadado.Should().Be(total);
        campanha.TotalDoacoes.Should().Be(total);
        campanha.DoacoesProcessadas.Should().HaveCount(CampanhaLedgerRepository.JanelaIdempotencia);
    }

    [SkippableFact]
    public async Task RegistrarDoacao_DuasVezes_DeveManterOPrimeiroRegistro()
    {
        Skip.IfNot(_mongo.Disponivel, _mongo.MotivoIndisponivel);
        var contexto = _mongo.NovoContexto();
        var repositorio = new DoacaoRepository(contexto);
        var evento = TestData.Evento(80m);
        var primeiro = new DateTime(2026, 12, 22, 10, 0, 0, DateTimeKind.Utc);

        await repositorio.RegistrarAsync(Doacao.Processada(evento, "Natal", primeiro), CancellationToken.None);
        await repositorio.RegistrarAsync(Doacao.Processada(evento, "Natal", primeiro.AddMinutes(5)), CancellationToken.None);

        var documentos = await contexto.Doacoes.Find(d => d.Id == evento.DoacaoId).ToListAsync();
        documentos.Should().ContainSingle();
        documentos[0].ProcessadaEm.Should().Be(primeiro);
        documentos[0].Valor.Should().Be(80m);
        documentos[0].Status.Should().Be(StatusDoacao.Processada);
    }
}
