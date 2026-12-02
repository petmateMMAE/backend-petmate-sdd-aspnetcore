using PetMate.Application.Mediator;
using PetMate.Application.Security;
using PetMate.Application.Validation;
using PetMate.Domain.Businesses;

namespace PetMate.Application.Assistant;

/// <summary>Turno anterior que conserva la app (pm-173). El servidor no guarda ninguno.</summary>
public sealed record AssistantTurn(string? Role, string? Content)
{
    public const string UserRole = "user";
    public const string AssistantRole = "assistant";

    public override string ToString() => nameof(AssistantTurn);
}

public enum AssistantStatus
{
    Ok = 0,
    Disabled = 1,
    ConsentRequired = 2,
    PetNotFound = 3,
    QuotaExceeded = 4,
}

public sealed record AssistantAnswer(AssistantStatus Status, string? Answer = null, TimeSpan? RetryAfter = null)
{
    public override string ToString() => $"{nameof(AssistantAnswer)} {Status}";
}

/// <summary>pm-173: pregunta sobre una mascota propia. <c>ToString</c> no imprime la pregunta ni el historial.</summary>
public sealed record AskAssistantCommand(Guid OwnerId, Guid PetId, string? Question, IReadOnlyList<AssistantTurn?>? History) : ICommand<AssistantAnswer>
{
    public const int MaxQuestionLength = 500;
    public const int MaxHistoryTurns = 6;

    /// <summary>Máximo de un turno y de la respuesta, para que la app pueda devolverla en el historial.</summary>
    public const int MaxTurnLength = 1000;

    public override string ToString() => nameof(AskAssistantCommand);
}

public sealed class AskAssistantCommandValidator : IRequestValidator<AskAssistantCommand>
{
    public Task<IReadOnlyList<ValidationFailure>> Validate(AskAssistantCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var failures = new List<ValidationFailure>();
        if (request.PetId == Guid.Empty)
        {
            failures.Add(new ValidationFailure("petId", "La mascota es obligatoria."));
        }

        if (!IsText(request.Question, AskAssistantCommand.MaxQuestionLength))
        {
            failures.Add(new ValidationFailure("question", $"La pregunta es obligatoria y debe tener hasta {AskAssistantCommand.MaxQuestionLength} caracteres."));
        }

        if (request.History is { } history
            && (history.Count > AskAssistantCommand.MaxHistoryTurns
                || history.Any(t => t is null
                    || t.Role is not (AssistantTurn.UserRole or AssistantTurn.AssistantRole)
                    || !IsText(t.Content, AskAssistantCommand.MaxTurnLength))))
        {
            failures.Add(new ValidationFailure("history", $"El historial admite hasta {AskAssistantCommand.MaxHistoryTurns} mensajes, con rol user o assistant y hasta {AskAssistantCommand.MaxTurnLength} caracteres."));
        }

        return Task.FromResult<IReadOnlyList<ValidationFailure>>(failures);
    }

    // Se admiten saltos de línea y tabulaciones; ningún otro carácter de control.
    private static bool IsText(string? value, int maxLength)
        => !string.IsNullOrWhiteSpace(value) && value.Length <= maxLength && !value.Any(c => char.IsControl(c) && c is not ('\n' or '\r' or '\t'));
}

/// <summary>
/// pm-173 a pm-175. Orden: función habilitada, consentimiento, mascota propia y cupo; solo entonces salen datos hacia el modelo.
/// Una llamada fallida consume cupo (decisión del usuario, 2026-11-30). No guarda la pregunta ni la respuesta.
/// </summary>
public sealed class AskAssistantHandler(
    AssistantSettings settings,
    IAssistantConsentRepository consents,
    IRequestHandler<GetPetAssistantContextQuery, PetAssistantContext?> petContext,
    IAuthAttemptThrottle throttle,
    IAssistantModel model,
    TimeProvider timeProvider) : IRequestHandler<AskAssistantCommand, AssistantAnswer>
{
    // Ámbitos del contador compartido en Redis (letras y guiones, hasta 32 caracteres).
    public const string UserScope = "assistant-user";
    public const string GlobalScope = "assistant-global";

    public async Task<AssistantAnswer> Handle(AskAssistantCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!settings.Enabled || settings.GlobalDailyBudget <= 0)
        {
            return new AssistantAnswer(AssistantStatus.Disabled);
        }

        if (await consents.Find(request.OwnerId, cancellationToken).ConfigureAwait(false) is not { Accepted: true })
        {
            return new AssistantAnswer(AssistantStatus.ConsentRequired);
        }

        var context = await petContext.Handle(new GetPetAssistantContextQuery(request.OwnerId, request.PetId), cancellationToken).ConfigureAwait(false);
        if (context is null)
        {
            return new AssistantAnswer(AssistantStatus.PetNotFound);
        }

        // Primero el cupo del usuario: quien ya lo agotó no consume presupuesto global.
        var (day, untilMidnight) = QuotaDay(timeProvider.GetUtcNow());
        var locked = await Count(UserScope, $"{request.OwnerId:N}:{day}", AssistantSettings.UserDailyQuestions, untilMidnight, cancellationToken).ConfigureAwait(false)
            ?? await Count(GlobalScope, day, settings.GlobalDailyBudget, untilMidnight, cancellationToken).ConfigureAwait(false);
        if (locked is { } retryAfter)
        {
            return new AssistantAnswer(AssistantStatus.QuotaExceeded, RetryAfter: retryAfter);
        }

        var reply = await model.Complete(AssistantPrompt.Build(context, request.History, request.Question!), cancellationToken).ConfigureAwait(false);
        return new AssistantAnswer(AssistantStatus.Ok, AssistantPrompt.Clean(reply));
    }

    /// <summary>Día de la cuota en America/Mexico_City y tiempo que falta para su medianoche.</summary>
    private static (string Day, TimeSpan UntilMidnight) QuotaDay(DateTimeOffset now)
    {
        var local = TimeZoneInfo.ConvertTime(now, WeeklySchedule.MexicoCity);
        var untilMidnight = TimeSpan.FromDays(1) - local.TimeOfDay;
        return (local.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture), untilMidnight);
    }

    private Task<TimeSpan?> Count(string scope, string subject, int max, TimeSpan window, CancellationToken cancellationToken)
        => throttle.RecordAttempt(scope, subject, new AuthThrottleRule(max, window, window), cancellationToken);
}
