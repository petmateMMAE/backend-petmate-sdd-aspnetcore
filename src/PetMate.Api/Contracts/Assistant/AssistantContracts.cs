using System.Text.Json.Serialization;

namespace PetMate.Api.Contracts.Assistant;

// Contratos de la pregunta al asistente (pm-173). Se rechazan miembros desconocidos.
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record AssistantTurnRequest(string? Role, string? Content)
{
    public override string ToString() => nameof(AssistantTurnRequest);
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record AskAssistantRequest(Guid? PetId, string? Question, IReadOnlyList<AssistantTurnRequest?>? History)
{
    public override string ToString() => nameof(AskAssistantRequest);
}

public sealed record AskAssistantResponse(string Answer, string Disclaimer);
