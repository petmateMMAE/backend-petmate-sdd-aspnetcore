using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using PetMate.Application.Assistant;

namespace PetMate.Infrastructure.Persistence;

/// <summary>Consentimiento del asistente (pm-170): un documento por usuario, con el usuario como <c>_id</c>.</summary>
internal sealed class AssistantConsentDocument
{
    [BsonId]
    [BsonGuidRepresentation(GuidRepresentation.Standard)]
    public Guid UserId { get; set; }

    [BsonElement("accepted")]
    public bool Accepted { get; set; }

    [BsonElement("updatedAtUtc")]
    [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
    public DateTime UpdatedAtUtc { get; set; }
}

public sealed class MongoAssistantConsentRepository : IAssistantConsentRepository
{
    private readonly IMongoCollection<AssistantConsentDocument> collection;

    public MongoAssistantConsentRepository(IMongoDatabase database, MongoCollectionNames names)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(names);
        collection = database.GetCollection<AssistantConsentDocument>(names.AssistantConsents);
    }

    public async Task<AssistantConsent?> Find(Guid userId, CancellationToken cancellationToken)
    {
        var d = await MongoCall.Run(() => collection.Find(item => item.UserId == userId).FirstOrDefaultAsync(cancellationToken)).ConfigureAwait(false);
        return d is null ? null : new AssistantConsent(d.UserId, d.Accepted, d.UpdatedAtUtc);
    }

    public Task Save(AssistantConsent consent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(consent);
        var document = new AssistantConsentDocument { UserId = consent.UserId, Accepted = consent.Accepted, UpdatedAtUtc = consent.UpdatedAtUtc ?? DateTime.UtcNow };
        return MongoCall.Run(() => collection.ReplaceOneAsync(item => item.UserId == consent.UserId, document, new ReplaceOptions { IsUpsert = true }, cancellationToken));
    }

    public Task Delete(Guid userId, CancellationToken cancellationToken)
        => MongoCall.Run(() => collection.DeleteOneAsync(item => item.UserId == userId, cancellationToken));
}
