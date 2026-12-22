using FIAP.Hackaton.ONG.DonationWorker.Application.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FIAP.Hackaton.ONG.DonationWorker.Application.Extensions;

public static class ApplicationServiceExtensions
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IProcessarDoacaoHandler, ProcessarDoacaoHandler>();
        return services;
    }
}
