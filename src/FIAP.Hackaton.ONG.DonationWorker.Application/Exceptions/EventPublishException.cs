namespace FIAP.Hackaton.ONG.DonationWorker.Application.Exceptions;

public sealed class EventPublishException : Exception
{
    public EventPublishException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
