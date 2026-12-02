namespace PetMate.Application.Assistant;

/// <summary>Configuración del asistente (pm-171, pm-175). Deshabilitado o sin presupuesto diario no se llama al modelo.</summary>
public sealed record AssistantSettings(bool Enabled, int GlobalDailyBudget)
{
    public const int UserDailyQuestions = 10;

    public static AssistantSettings Disabled { get; } = new(false, 0);
}

public enum ChatRole
{
    System = 1,
    User = 2,
    Assistant = 3,
}

/// <summary>Mensaje para el modelo. <c>ToString</c> no imprime el contenido (pm-176#CA-01).</summary>
public sealed record ChatMessage(ChatRole Role, string Content)
{
    public override string ToString() => nameof(ChatMessage);
}

/// <summary>Puerto del modelo de lenguaje (pm-171#CA-01). Ante cualquier fallo lanza <see cref="AssistantUnavailableException"/>.</summary>
public interface IAssistantModel
{
    Task<string> Complete(IReadOnlyList<ChatMessage> messages, CancellationToken cancellationToken);
}

/// <summary>El modelo no respondió (pm-171#CA-03). No lleva detalles del proveedor.</summary>
public sealed class AssistantUnavailableException : Exception
{
    public AssistantUnavailableException()
        : base("El asistente no está disponible.")
    {
    }

    public AssistantUnavailableException(string message)
        : base(message)
    {
    }

    public AssistantUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
