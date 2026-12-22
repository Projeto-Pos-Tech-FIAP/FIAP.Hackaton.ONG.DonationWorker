namespace FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Messaging;

public sealed class RabbitMqSettings
{
    public const string SectionName = "RabbitMq";

    public string HostName { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string VirtualHost { get; set; } = "/";
    public string ClientName { get; set; } = "conexao-solidaria";
    public ushort PrefetchCount { get; set; } = 10;
}
