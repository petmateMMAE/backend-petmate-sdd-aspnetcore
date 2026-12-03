using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace PetMate.Infrastructure.Persistence;

/// <summary>Nombres de colección. El prefijo existe solo para que las pruebas de integración usen colecciones propias.</summary>
public sealed record MongoCollectionNames(string Prefix = "")
{
    public string Users => Prefix + "users";

    public string Sessions => Prefix + "refresh_sessions";

    public string Tokens => Prefix + "refresh_tokens";

    public string Pets => Prefix + "pets";

    public string Vaccines => Prefix + "vaccines";

    public string Dewormings => Prefix + "dewormings";

    public string Weights => Prefix + "weights";

    public string Allergies => Prefix + "allergies";

    public string PasswordResets => Prefix + "password_resets";

    public string Businesses => Prefix + "businesses";

    public string BusinessServices => Prefix + "business_services";

    public string AccessGrants => Prefix + "access_grants";

    public string ScanLogs => Prefix + "scan_logs";

    public string Consultations => Prefix + "consultations";

    public string Followups => Prefix + "followups";

    public string Conversations => Prefix + "conversations";

    public string Messages => Prefix + "messages";

    public string Devices => Prefix + "devices";

    public string EmailVerifications => Prefix + "email_verifications";

    public string AccountDeletionTokens => Prefix + "account_deletion_tokens";

    public string Reminders => Prefix + "reminders";

    public string NotificationSettings => Prefix + "notification_settings";

    public string AssistantConsents => Prefix + "assistant_consents";
}

// Documentos de persistencia: viven en Infrastructure y mantienen Domain libre de atributos Bson.
// Guid en representación estándar (UUID) y fechas siempre en UTC.
internal sealed class UserDocument
{
    [BsonId]
    [BsonGuidRepresentation(GuidRepresentation.Standard)]
    public Guid Id { get; set; }

    [BsonElement("email")]
    public string Email { get; set; } = string.Empty;

    [BsonElement("passwordHash")]
    public string PasswordHash { get; set; } = string.Empty;

    [BsonElement("role")]
    public int Role { get; set; }

    /// <summary>Nombre visible (pm-038). Ausente en las cuentas que nunca lo han definido.</summary>
    [BsonElement("displayName")]
    [BsonIgnoreIfNull]
    public string? DisplayName { get; set; }

    /// <summary>Celular opcional (pm-091), 10 dígitos.</summary>
    [BsonElement("phone")]
    [BsonIgnoreIfNull]
    public string? Phone { get; set; }

    [BsonElement("createdAtUtc")]
    [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
    public DateTime CreatedAtUtc { get; set; }

    [BsonElement("updatedAtUtc")]
    [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
    public DateTime UpdatedAtUtc { get; set; }
}

internal sealed class RefreshSessionDocument
{
    [BsonId]
    [BsonGuidRepresentation(GuidRepresentation.Standard)]
    public Guid Id { get; set; }

    [BsonElement("userId")]
    [BsonGuidRepresentation(GuidRepresentation.Standard)]
    public Guid UserId { get; set; }

    [BsonElement("createdAtUtc")]
    [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
    public DateTime CreatedAtUtc { get; set; }

    [BsonElement("lastUsedAtUtc")]
    [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
    public DateTime LastUsedAtUtc { get; set; }

    [BsonElement("idleExpiresAtUtc")]
    [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
    public DateTime IdleExpiresAtUtc { get; set; }

    [BsonElement("absoluteExpiresAtUtc")]
    [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
    public DateTime AbsoluteExpiresAtUtc { get; set; }

    [BsonElement("revokedAtUtc")]
    [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
    public DateTime? RevokedAtUtc { get; set; }

    [BsonElement("revocationReason")]
    public int? RevocationReason { get; set; }
}

internal sealed class RefreshTokenDocument
{
    [BsonId]
    [BsonGuidRepresentation(GuidRepresentation.Standard)]
    public Guid Id { get; set; }

    [BsonElement("sessionId")]
    [BsonGuidRepresentation(GuidRepresentation.Standard)]
    public Guid SessionId { get; set; }

    [BsonElement("tokenHash")]
    public string TokenHash { get; set; } = string.Empty;

    [BsonElement("issuedAtUtc")]
    [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
    public DateTime IssuedAtUtc { get; set; }

    [BsonElement("consumedAtUtc")]
    [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
    public DateTime? ConsumedAtUtc { get; set; }

    /// <summary>Copia del límite absoluto de la sesión; la usa el índice TTL.</summary>
    [BsonElement("absoluteExpiresAtUtc")]
    [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
    public DateTime AbsoluteExpiresAtUtc { get; set; }
}

/// <summary>Mascota (pm-039). El borrado es físico: no hay campo de estado.</summary>
internal sealed class PetDocument
{
    [BsonId]
    [BsonGuidRepresentation(GuidRepresentation.Standard)]
    public Guid Id { get; set; }

    [BsonElement("ownerId")]
    [BsonGuidRepresentation(GuidRepresentation.Standard)]
    public Guid OwnerId { get; set; }

    [BsonElement("name")]
    public string Name { get; set; } = string.Empty;

    [BsonElement("species")]
    public string Species { get; set; } = string.Empty;

    [BsonElement("breed")]
    [BsonIgnoreIfNull]
    public string? Breed { get; set; }

    /// <summary>Fecha de nacimiento como fecha de calendario (sin hora ni zona), formato ISO yyyy-MM-dd.</summary>
    [BsonElement("birthDate")]
    [BsonIgnoreIfNull]
    public string? BirthDate { get; set; }

    [BsonElement("sex")]
    public int Sex { get; set; }

    [BsonElement("photoUrl")]
    [BsonIgnoreIfNull]
    public string? PhotoUrl { get; set; }

    /// <summary>Clave del objeto en el contenedor privado cuando la foto se subió a Blob (pm-080).</summary>
    [BsonElement("photoObjectKey")]
    [BsonIgnoreIfNull]
    public string? PhotoObjectKey { get; set; }

    [BsonElement("createdAtUtc")]
    [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
    public DateTime CreatedAtUtc { get; set; }

    [BsonElement("updatedAtUtc")]
    [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
    public DateTime UpdatedAtUtc { get; set; }

    /// <summary>Token del QR (pm-093). Es nulo solo en mascotas anteriores al QR, que se completan al leerlas.</summary>
    [BsonElement("qrToken")]
    [BsonIgnoreIfNull]
    public string? QrToken { get; set; }

    [BsonElement("qrCode")]
    [BsonIgnoreIfNull]
    public string? QrCode { get; set; }
}
