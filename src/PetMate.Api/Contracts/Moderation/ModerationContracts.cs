using System.Text.Json.Serialization;

namespace PetMate.Api.Contracts.Moderation;

// Contratos de moderación de texto (spec 004). Se rechazan miembros desconocidos.
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CheckTextRequest(string? Text)
{
    public override string ToString() => nameof(CheckTextRequest);
}

/// <summary>Solo sí o no: sin categorías, puntajes ni proveedor (G-05).</summary>
public sealed record CheckTextResponse(bool Approved);
