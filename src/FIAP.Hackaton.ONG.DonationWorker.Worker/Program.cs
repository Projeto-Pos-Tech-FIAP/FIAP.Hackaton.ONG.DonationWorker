using FIAP.Hackaton.ONG.DonationWorker.Application.Extensions;
using FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Extensions;
using FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Messaging;
using FIAP.Hackaton.ONG.DonationWorker.Worker.Configurations;
using Prometheus;

const string Servico = "donation-worker";

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHealthChecks().AddInfrastructureChecks().ForwardToPrometheus();

var app = builder.Build();

app.UseHttpMetrics();

app.MapGet("/", () => Results.Ok(new
{
    servico = Servico,
    descricao = "Consome DoacaoRecebidaEvent e atualiza o valor arrecadado das campanhas.",
    fila = RabbitMqTopology.FilaDonationWorker,
    dlq = RabbitMqTopology.FilaDeadLetter(RabbitMqTopology.FilaDonationWorker),
    endpoints = new[] { "/health", "/health/live", "/metrics" }
}));
app.MapHealthEndpoints(Servico);
app.MapMetrics();

app.Run();

public partial class Program;
