using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using PetMate.Application.Access;
using PetMate.Application.Carnet;
using PetMate.Application.Mediator;
using PetMate.Application.Persistence;
using PetMate.Domain.Carnet;

namespace PetMate.Application.Assistant;

/// <summary>Información de una mascota en JSON, lista para entregarla al modelo (pm-172).</summary>
public sealed record PetAssistantContext(string Json, bool Truncated)
{
    // shortcut: tamaño fijo en caracteres; ajustarlo (o contar tokens) cuando pm-169 elija el modelo.
    public const int MaxLength = 12_000;

    public override string ToString() => nameof(PetAssistantContext);
}

/// <summary>pm-172: arma el contexto de una mascota propia; <c>null</c> si no existe o es ajena.</summary>
public sealed record GetPetAssistantContextQuery(Guid OwnerId, Guid PetId) : IQuery<PetAssistantContext?>;

public sealed class GetPetAssistantContextHandler(
    IPetRepository pets,
    IVaccineRepository vaccines,
    IDewormingRepository dewormings,
    IWeightRepository weights,
    IAllergyRepository allergies,
    IConsultationRepository consultations,
    TimeProvider timeProvider) : IRequestHandler<GetPetAssistantContextQuery, PetAssistantContext?>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Encoder = JavaScriptEncoder.Create(UnicodeRanges.All) };

    private static readonly string[] SectionNames = ["allergiesAndConditions", "vaccines", "dewormings", "weights", "consultations"];

    public async Task<PetAssistantContext?> Handle(GetPetAssistantContextQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var (ownerId, petId) = (request.OwnerId, request.PetId);
        var pet = await pets.FindOwned(petId, ownerId, cancellationToken).ConfigureAwait(false);
        if (pet is null)
        {
            return null;
        }

        const int take = CarnetLimits.MaxRecordsPerPetAndType;
        var allergyList = await allergies.ListByPet(petId, ownerId, 0, take, cancellationToken).ConfigureAwait(false);
        var vaccineList = await vaccines.ListByPet(petId, ownerId, 0, take, cancellationToken).ConfigureAwait(false);
        var dewormingList = await dewormings.ListByPet(petId, ownerId, 0, take, cancellationToken).ConfigureAwait(false);
        var weightList = await weights.ListByPet(petId, ownerId, 0, take, cancellationToken).ConfigureAwait(false);
        var consultationList = await consultations.ListByPet(petId, ownerId, 0, take, cancellationToken).ConfigureAwait(false);

        // Solo campos elegidos uno a uno (pm-172#CA-03): ni identificadores, ni QR, ni fotos, ni nombres de personas o negocios.
        var entries = allergyList
            .Select(a => new Entry("allergiesAndConditions", a.Status == AllergyStatus.Active, DateOnly.FromDateTime(a.CreatedAtUtc), new
            {
                a.Name,
                Kind = a.Kind.ToString(),
                Status = a.Status.ToString(),
                a.Notes,
                RecordedBy = By(a),
            }))
            .Concat(vaccineList.Select(v => new Entry("vaccines", false, v.AppliedOn, new { v.Name, v.AppliedOn, v.NextDoseOn, v.Batch, RecordedBy = By(v) })))
            .Concat(dewormingList.Select(d => new Entry("dewormings", false, d.AppliedOn, new { d.Product, Type = d.Type?.ToString(), d.AppliedOn, d.NextOn, RecordedBy = By(d) })))
            .Concat(weightList.Select(w => new Entry("weights", false, w.MeasuredOn, new { w.MeasuredOn, w.Kilograms, RecordedBy = By(w) })))
            .Concat(consultationList.Select(c => new Entry("consultations", false, c.ConsultedOn, new
            {
                c.ConsultedOn,
                c.Reason,
                c.Diagnosis,
                c.WeightKg,
                Prescription = c.Medications,
                RecordedBy = By(c),
            })))
            .OrderByDescending(e => e.Pinned)
            .ThenByDescending(e => e.Date);

        var sections = SectionNames.ToDictionary(name => name, _ => new List<object>());
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var profile = new { pet.Name, pet.Species, pet.Breed, pet.BirthDate, Sex = pet.Sex.ToString() };
        string Render(bool cut) => JsonSerializer.Serialize(new { today, pet = profile, truncated = cut, records = sections }, Json);

        var truncated = consultationList.Count == take
            && await consultations.CountByPet(petId, ownerId, cancellationToken).ConfigureAwait(false) > take;
        var length = Render(false).Length;
        foreach (var entry in entries)
        {
            // +1 por la coma que separa los elementos.
            length += JsonSerializer.Serialize(entry.Value, Json).Length + 1;
            if (length > PetAssistantContext.MaxLength)
            {
                truncated = true;
                break;
            }

            sections[entry.Section].Add(entry.Value);
        }

        return new PetAssistantContext(Render(truncated), truncated);
    }

    private static string By(HealthRecord record) => record.Provenance.Origin.ToString();

    private sealed record Entry(string Section, bool Pinned, DateOnly Date, object Value);
}
