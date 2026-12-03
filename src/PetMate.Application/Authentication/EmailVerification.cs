using System.Security.Cryptography;
using System.Text;
using PetMate.Application.Mediator;
using PetMate.Application.Persistence;
using PetMate.Application.Security;
using PetMate.Application.Validation;
using PetMate.Domain.Sessions;
using PetMate.Domain.Users;

namespace PetMate.Application.Authentication;

/// <summary>
/// Códigos de verificación de correo (pm-178): misma forma que los tokens de restablecimiento (solo hash, un solo uso, TTL) en su
/// propia colección. El hash incluye el usuario, así un mismo código de 6 dígitos de dos cuentas no colisiona.
/// </summary>
public interface IEmailVerificationRepository
{
    Task Add(PasswordResetToken token, CancellationToken cancellationToken);

    /// <summary>Marca el código como usado solo si existe, no se usó y no venció, y devuelve el usuario (atómico).</summary>
    Task<Guid?> TryConsume(RefreshTokenHash tokenHash, DateTime nowUtc, CancellationToken cancellationToken);

    Task InvalidateAllForUser(Guid userId, DateTime nowUtc, CancellationToken cancellationToken);

    /// <summary>Borra los códigos del usuario (eliminación de cuenta).</summary>
    Task DeleteByUser(Guid userId, CancellationToken cancellationToken);
}

public static class EmailVerificationCode
{
    public const int Length = 6;

    public static string NewCode() => RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6", System.Globalization.CultureInfo.InvariantCulture);

    public static RefreshTokenHash Hash(Guid userId, string code)
        => RefreshTokenHash.Create(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{userId:N}:{code}"))));

    public static bool IsWellFormed(string? code) => code is { Length: Length } && code.All(char.IsAsciiDigit);
}

// Los comandos transportan el código: su ToString nunca imprime valores.
public sealed record ResendVerificationCommand(Guid UserId) : ICommand<AuthResult<Unit>>
{
    public override string ToString() => nameof(ResendVerificationCommand);
}

public sealed record VerifyEmailCommand(Guid UserId, string Code) : ICommand<AuthResult<Unit>>
{
    public override string ToString() => nameof(VerifyEmailCommand);
}

/// <summary>Emite un código nuevo (invalida los anteriores) y lo envía a la cuenta autenticada; 3 solicitudes cada 15 minutos.</summary>
public sealed class ResendVerificationHandler(
    IUserRepository users,
    IEmailVerificationRepository codes,
    IEmailSender emailSender,
    IAuthAttemptThrottle throttle,
    TimeProvider timeProvider) : IRequestHandler<ResendVerificationCommand, AuthResult<Unit>>
{
    public async Task<AuthResult<Unit>> Handle(ResendVerificationCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var subject = request.UserId.ToString("N");
        var wait = await throttle.GetRemainingLock(AuthThrottleRules.ResendVerificationScope, subject, cancellationToken).ConfigureAwait(false)
            ?? await throttle.RecordAttempt(AuthThrottleRules.ResendVerificationScope, subject, AuthThrottleRules.ResendVerification, cancellationToken).ConfigureAwait(false);
        if (wait is { } remaining)
        {
            return AuthResult.Throttled<Unit>(remaining);
        }

        var user = await users.FindById(request.UserId, cancellationToken).ConfigureAwait(false);
        if (user is not null)
        {
            var now = timeProvider.GetUtcNow().UtcDateTime;
            var code = EmailVerificationCode.NewCode();
            await codes.InvalidateAllForUser(user.Id, now, cancellationToken).ConfigureAwait(false);
            await codes.Add(PasswordResetToken.Issue(user.Id, EmailVerificationCode.Hash(user.Id, code), now), cancellationToken).ConfigureAwait(false);
            _ = await emailSender.SendVerification(user.Email.Value, code, cancellationToken).ConfigureAwait(false);
        }

        return AuthResult.Success(Unit.Value);
    }
}

/// <summary>Confirma el código de la cuenta autenticada; 5 intentos cada 15 minutos. Vencido, usado o erróneo dan el mismo error.</summary>
public sealed class VerifyEmailHandler(
    IEmailVerificationRepository codes,
    IAuthAttemptThrottle throttle,
    TimeProvider timeProvider) : IRequestHandler<VerifyEmailCommand, AuthResult<Unit>>
{
    public async Task<AuthResult<Unit>> Handle(VerifyEmailCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var subject = request.UserId.ToString("N");
        var wait = await throttle.GetRemainingLock(AuthThrottleRules.VerifyEmailScope, subject, cancellationToken).ConfigureAwait(false)
            ?? await throttle.RecordAttempt(AuthThrottleRules.VerifyEmailScope, subject, AuthThrottleRules.VerifyEmail, cancellationToken).ConfigureAwait(false);
        if (wait is { } remaining)
        {
            return AuthResult.Throttled<Unit>(remaining);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (await codes.TryConsume(EmailVerificationCode.Hash(request.UserId, request.Code), now, cancellationToken).ConfigureAwait(false) != request.UserId)
        {
            return AuthResult.Failure<Unit>(AuthError.InvalidResetToken);
        }

        await throttle.Clear(AuthThrottleRules.VerifyEmailScope, subject, cancellationToken).ConfigureAwait(false);
        return AuthResult.Success(Unit.Value);
    }
}

public sealed class VerifyEmailCommandValidator : IRequestValidator<VerifyEmailCommand>
{
    public Task<IReadOnlyList<ValidationFailure>> Validate(VerifyEmailCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        IReadOnlyList<ValidationFailure> failures = EmailVerificationCode.IsWellFormed(request.Code)
            ? []
            : [new ValidationFailure("code", $"El código debe tener {EmailVerificationCode.Length} dígitos.")];
        return Task.FromResult(failures);
    }
}
