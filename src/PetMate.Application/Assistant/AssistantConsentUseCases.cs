using PetMate.Application.Mediator;
using PetMate.Application.Validation;

namespace PetMate.Application.Assistant;

/// <summary>Consentimiento para enviar datos de las mascotas al proveedor de IA (pm-170). Sin registro guardado no hay consentimiento.</summary>
public sealed record AssistantConsent(Guid UserId, bool Accepted, DateTime? UpdatedAtUtc)
{
    public static AssistantConsent None(Guid userId) => new(userId, false, null);
}

public interface IAssistantConsentRepository
{
    Task<AssistantConsent?> Find(Guid userId, CancellationToken cancellationToken);

    Task Save(AssistantConsent consent, CancellationToken cancellationToken);

    /// <summary>Borra el consentimiento del usuario (eliminación de cuenta).</summary>
    Task Delete(Guid userId, CancellationToken cancellationToken);
}

public sealed record GetAssistantConsentQuery(Guid UserId) : IQuery<AssistantConsent>;

public sealed record UpdateAssistantConsentCommand(Guid UserId, bool? Accepted) : ICommand<AssistantConsent>;

public sealed class GetAssistantConsentHandler(IAssistantConsentRepository consents) : IRequestHandler<GetAssistantConsentQuery, AssistantConsent>
{
    public async Task<AssistantConsent> Handle(GetAssistantConsentQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return await consents.Find(request.UserId, cancellationToken).ConfigureAwait(false) ?? AssistantConsent.None(request.UserId);
    }
}

public sealed class UpdateAssistantConsentHandler(IAssistantConsentRepository consents, TimeProvider timeProvider)
    : IRequestHandler<UpdateAssistantConsentCommand, AssistantConsent>
{
    public async Task<AssistantConsent> Handle(UpdateAssistantConsentCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var consent = new AssistantConsent(request.UserId, request.Accepted!.Value, timeProvider.GetUtcNow().UtcDateTime);
        await consents.Save(consent, cancellationToken).ConfigureAwait(false);
        return consent;
    }
}

public sealed class UpdateAssistantConsentCommandValidator : IRequestValidator<UpdateAssistantConsentCommand>
{
    public Task<IReadOnlyList<ValidationFailure>> Validate(UpdateAssistantConsentCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        IReadOnlyList<ValidationFailure> failures = request.Accepted is null ? [new ValidationFailure("accepted", "El campo es obligatorio.")] : [];
        return Task.FromResult(failures);
    }
}
