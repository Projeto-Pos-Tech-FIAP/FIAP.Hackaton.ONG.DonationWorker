using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Bson.Serialization.Serializers;

namespace FIAP.Hackaton.ONG.DonationWorker.Infrastructure.Persistence;

public static class MongoConfiguration
{
    private static int _registrado;

    public static void Registrar()
    {
        if (Interlocked.Exchange(ref _registrado, 1) == 1)
            return;

        BsonSerializer.TryRegisterSerializer(new GuidSerializer(GuidRepresentation.Standard));
        BsonSerializer.TryRegisterSerializer(new DecimalSerializer(BsonType.Decimal128));

        ConventionRegistry.Register(
            "conexao-solidaria",
            new ConventionPack
            {
                new CamelCaseElementNameConvention(),
                new IgnoreExtraElementsConvention(true),
                new EnumRepresentationConvention(BsonType.String)
            },
            _ => true);
    }
}
