using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace FIAP.Hackaton.ONG.DonationWorker.Worker.Configurations;

public static class HealthEndpoints
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public static WebApplication MapHealthEndpoints(this WebApplication app, string servico)
    {
        app.MapHealthChecks("/health", new HealthCheckOptions
        {
            ResponseWriter = (context, report) => EscreverAsync(context, report, servico)
        });

        app.MapHealthChecks("/health/live", new HealthCheckOptions
        {
            Predicate = _ => false,
            ResponseWriter = (context, report) => EscreverAsync(context, report, servico)
        });

        return app;
    }

    private static Task EscreverAsync(HttpContext context, HealthReport report, string servico)
    {
        context.Response.ContentType = "application/json; charset=utf-8";

        var resposta = new
        {
            servico,
            status = report.Status.ToString(),
            duracaoMs = Math.Round(report.TotalDuration.TotalMilliseconds, 2),
            verificadoEm = DateTime.UtcNow,
            dependencias = report.Entries.Select(e => new
            {
                nome = e.Key,
                status = e.Value.Status.ToString(),
                descricao = e.Value.Description,
                duracaoMs = Math.Round(e.Value.Duration.TotalMilliseconds, 2),
                erro = e.Value.Exception?.Message
            })
        };

        return context.Response.WriteAsync(JsonSerializer.Serialize(resposta, JsonOptions));
    }
}
