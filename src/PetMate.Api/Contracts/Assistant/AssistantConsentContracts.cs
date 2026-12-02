using System.Text.Json.Serialization;

namespace PetMate.Api.Contracts.Assistant;

// Contratos del consentimiento del asistente (pm-170). Se rechazan miembros desconocidos.
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record UpdateAssistantConsentRequest(bool? Accepted);

public sealed record AssistantConsentResponse(bool Accepted, DateTime? UpdatedAtUtc);
