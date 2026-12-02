using PetMate.Application.Assistant;
using PetMate.Infrastructure.Persistence;

namespace PetMate.IntegrationTests.Mongo;

/// <summary>Consentimiento del asistente en Mongo (pm-170).</summary>
public sealed class AssistantConsentIntegrationTests
{
    private const string Uri = "MONGODB_TEST_URI";
    private const string Database = "MONGODB_TEST_DATABASE";

    [RequiresEnvironmentFact(Uri, Database)]
    public async Task Consent_is_saved_replaced_and_deleted_per_user()
    {
        await using var context = await MongoTestContext.Create();
        var repository = new MongoAssistantConsentRepository(context.Database, context.Names);
        var user = Guid.NewGuid();
        var at = new DateTime(2026, 11, 29, 12, 0, 0, DateTimeKind.Utc);

        Assert.Null(await repository.Find(user, CancellationToken.None));
        await repository.Save(new AssistantConsent(user, true, at), CancellationToken.None);
        await repository.Save(new AssistantConsent(user, false, at.AddMinutes(1)), CancellationToken.None);

        Assert.Equal(new AssistantConsent(user, false, at.AddMinutes(1)), await repository.Find(user, CancellationToken.None));
        Assert.Null(await repository.Find(Guid.NewGuid(), CancellationToken.None));

        await repository.Delete(user, CancellationToken.None);
        Assert.Null(await repository.Find(user, CancellationToken.None));
    }
}
