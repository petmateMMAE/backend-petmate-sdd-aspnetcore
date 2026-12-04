using System.Text.Json.Serialization;

namespace PetMate.Api.Contracts.Users;

// Contratos HTTP del perfil propio (pm-037, pm-038). Se rechazan propiedades desconocidas: el correo y el rol
// no se pueden cambiar desde aquí (evita mass assignment).

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record UpdateProfileRequest(string? DisplayName, string? Phone = null);

/// <summary>Confirmación de contraseña para eliminar la cuenta (pm-161). <c>ToString</c> no la imprime.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record DeleteAccountRequest(string? Password)
{
    public override string ToString() => nameof(DeleteAccountRequest);
}

/// <summary>Código de 6 dígitos de la verificación de correo (pm-178). <c>ToString</c> no lo imprime.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record VerifyEmailRequest(string? Code)
{
    public override string ToString() => nameof(VerifyEmailRequest);
}

/// <summary>Perfil del usuario autenticado. Nunca incluye el hash de la contraseña ni tokens.</summary>
public sealed record UserProfileResponse(Guid Id, string Email, string Role, string? DisplayName, DateTime CreatedAt, string? Phone = null)
{
    public override string ToString() => nameof(UserProfileResponse);
}
