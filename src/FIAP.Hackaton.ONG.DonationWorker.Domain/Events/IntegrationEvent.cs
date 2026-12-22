namespace FIAP.Hackaton.ONG.DonationWorker.Domain.Events;

public abstract record IntegrationEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime OcorridoEm { get; init; } = DateTime.UtcNow;
    public string? CorrelationId { get; init; }
}
