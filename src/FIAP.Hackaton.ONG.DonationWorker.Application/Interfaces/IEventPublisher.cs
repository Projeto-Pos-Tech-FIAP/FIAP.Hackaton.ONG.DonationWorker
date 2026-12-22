using FIAP.Hackaton.ONG.DonationWorker.Domain.Events;

namespace FIAP.Hackaton.ONG.DonationWorker.Application.Interfaces;

public interface IEventPublisher
{
    Task PublicarAsync(IntegrationEvent evento, string routingKey, CancellationToken cancellationToken);
}
