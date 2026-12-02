using System.Text.Json;
using PetMate.Application.Assistant;
using PetMate.Domain.Carnet;
using PetMate.Domain.Pets;
using PetMate.TestDoubles;

namespace PetMate.UnitTests.Assistant;

/// <summary>Contexto de la mascota para el asistente (pm-172).</summary>
public sealed class PetAssistantContextTests
{
    private static readonly DateTime Now = new(2026, 11, 29, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Today = DateOnly.FromDateTime(Now);

    private readonly InMemoryPetRepository pets = new();
    private readonly InMemoryVaccineRepository vaccines = new();
    private readonly InMemoryDewormingRepository dewormings = new();
    private readonly InMemoryWeightRepository weights = new();
    private readonly InMemoryAllergyRepository allergies = new();
    private readonly InMemoryConsultationRepository consultations = new();
    private readonly Guid owner = Guid.CreateVersion7();

    [Fact]
    public async Task A_foreign_or_unknown_pet_has_no_context()
    {
        var pet = await AddPet();

        Assert.Null(await Build(Guid.CreateVersion7(), pet.Id));
        Assert.Null(await Build(owner, Guid.CreateVersion7()));
    }

    [Fact]
    public async Task The_context_has_the_whole_record_of_that_pet_only()
    {
        var pet = await AddPet();
        var other = await AddPet("Michi");
        var clinic = RecordProvenance.ByBusiness(Guid.CreateVersion7(), "Clinica Secreta");
        await vaccines.Add(Vaccine.Create(pet.Id, owner, RecordProvenance.ByOwner, new VaccineDetails(Today, "Rabia", "L-1", "Dra. Nombre Privado", null), Today, Now), default);
        await vaccines.Add(Vaccine.Create(other.Id, owner, RecordProvenance.ByOwner, new VaccineDetails(Today, "Triple felina", null, null, null), Today, Now), default);
        await dewormings.Add(Deworming.Create(pet.Id, owner, RecordProvenance.ByOwner, new DewormingDetails(Today, "Pipeta", DewormingType.External, null, null), Today, Now), default);
        await weights.Add(WeightEntry.Create(pet.Id, owner, RecordProvenance.ByOwner, new WeightDetails(Today, 12.5m), Today, Now), default);
        await allergies.Add(Allergy.Create(pet.Id, owner, RecordProvenance.ByOwner, new AllergyDetails("Alergia al pollo", AllergyKind.Allergy, null, AllergyStatus.Active), Now), default);
        await consultations.Add(Consultation.Create(pet.Id, owner, clinic, new ConsultationDetails("Revisión", "Otitis", null, [new MedicationDetails("Gotas", "2", "12 h", "7 días", null)]), Today, Now), default);

        var context = await Build(owner, pet.Id);

        Assert.NotNull(context);
        Assert.False(context.Truncated);
        foreach (var expected in new[] { "Firulais", "Perro", "Rabia", "Pipeta", "12.5", "Alergia al pollo", "Otitis", "Gotas", "7 días", "Business", "2026-11-29" })
        {
            Assert.Contains(expected, context.Json, StringComparison.Ordinal);
        }

        // pm-172#CA-03: nada que identifique cuentas, registros, QR, fotos, personas o negocios.
        foreach (var excluded in new[] { "Michi", "Triple felina", owner.ToString(), pet.Id.ToString(), pet.Qr.Token, pet.Qr.Code, "foto-privada", "Nombre Privado", "Clinica Secreta", "ownerId", "petId", "businessId" })
        {
            Assert.DoesNotContain(excluded, context.Json, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task A_long_record_is_cut_keeping_active_allergies_and_the_newest_entries()
    {
        var pet = await AddPet();
        await allergies.Add(Allergy.Create(pet.Id, owner, RecordProvenance.ByOwner, new AllergyDetails("Alergia antigua", AllergyKind.Allergy, null, AllergyStatus.Active), Now.AddYears(-5)), default);
        for (var i = 0; i < 200; i++)
        {
            var day = Today.AddDays(-i);
            await vaccines.Add(Vaccine.Create(pet.Id, owner, RecordProvenance.ByOwner, new VaccineDetails(day, $"Vacuna numero {i:000}", null, null, null), Today, Now), default);
        }

        var context = await Build(owner, pet.Id);

        Assert.NotNull(context);
        Assert.True(context.Truncated);
        Assert.True(context.Json.Length <= PetAssistantContext.MaxLength, $"{context.Json.Length}");
        Assert.Contains("Alergia antigua", context.Json, StringComparison.Ordinal);
        Assert.Contains("Vacuna numero 000", context.Json, StringComparison.Ordinal);
        Assert.DoesNotContain("Vacuna numero 199", context.Json, StringComparison.Ordinal);
        using var document = JsonDocument.Parse(context.Json);
        Assert.True(document.RootElement.GetProperty("truncated").GetBoolean());
    }

    private async Task<Pet> AddPet(string name = "Firulais")
    {
        var pet = Pet.Create(owner, new PetDetails(name, Pet.SpeciesDog, null, new DateOnly(2020, 1, 1), PetSex.Male, "https://example.com/foto-privada.jpg"), Now);
        await pets.Add(pet, default);
        return pet;
    }

    private Task<PetAssistantContext?> Build(Guid ownerId, Guid petId)
        => new GetPetAssistantContextHandler(pets, vaccines, dewormings, weights, allergies, consultations, new FixedTime())
            .Handle(new GetPetAssistantContextQuery(ownerId, petId), default);

    private sealed class FixedTime : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
