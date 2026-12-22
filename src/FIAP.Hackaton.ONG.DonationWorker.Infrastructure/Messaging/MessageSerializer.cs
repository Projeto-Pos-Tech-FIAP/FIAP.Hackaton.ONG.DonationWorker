using System.Text.Json;
using System.Text.Json.Serialization;
using FIAP.Hackaton.ONG.DonationWorker.Domain.Events;

namespace FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Messaging;

public static class MessageSerializer
{
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static byte[] Serializar(IntegrationEvent evento) =>
        JsonSerializer.SerializeToUtf8Bytes(evento, evento.GetType(), Options);

    public static T Desserializar<T>(ReadOnlyMemory<byte> corpo) =>
        JsonSerializer.Deserialize<T>(corpo.Span, Options)
        ?? throw new JsonException($"Mensagem vazia ao desserializar {typeof(T).Name}.");
}
