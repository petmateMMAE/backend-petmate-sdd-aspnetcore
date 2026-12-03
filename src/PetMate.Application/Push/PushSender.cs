namespace PetMate.Application.Push;

/// <summary>
/// Contenido de un aviso push. El título y el texto nombran a la mascota y al registro (pm-155#CA-04).
/// <paramref name="Data"/> son solo claves técnicas para que la app abra el destino (<c>category</c>, <c>targetId</c>, <c>eventKey</c>):
/// nunca texto clínico ni de personas.
/// </summary>
public sealed record PushMessage(string Title, string Body, IReadOnlyDictionary<string, string>? Data = null)
{
    /// <summary>Datos de destino para la app: categoría (<c>health</c>, <c>followup</c>, <c>chat</c>), id a abrir y clave de deduplicación.</summary>
    public static IReadOnlyDictionary<string, string> Target(string category, Guid targetId, string eventKey) => new Dictionary<string, string>
    {
        ["category"] = category,
        ["targetId"] = targetId.ToString(),
        ["eventKey"] = eventKey,
    };
}

/// <summary>Resultado de enviar un aviso a un dispositivo. Ningún valor es una excepción: un fallo del proveedor no rompe el flujo que originó el aviso.</summary>
public enum PushResult
{
    /// <summary>El proveedor aceptó el aviso.</summary>
    Sent = 0,

    /// <summary>El proveedor dice que el token ya no existe: quien llama debe borrarlo (pm-152#CA-02).</summary>
    InvalidToken = 1,

    /// <summary>Fallo transitorio, de configuración o de red: no se reintenta aquí y no se borra el token.</summary>
    Failed = 2,

    /// <summary>No hay proveedor configurado en este entorno.</summary>
    Disabled = 3,
}

/// <summary>
/// Puerto de envío de notificaciones push (pm-153#CA-01). Los casos de uso dependen de este puerto y no del proveedor.
/// Nunca lanza (pm-153#CA-03) y el token del dispositivo y la credencial nunca se registran.
/// </summary>
public interface IPushSender
{
    /// <summary>Falso cuando no hay proveedor configurado.</summary>
    bool IsEnabled { get; }

    Task<PushResult> Send(string deviceToken, PushMessage message, CancellationToken cancellationToken);
}
