using PetMate.Application.Mediator;
using PetMate.Application.Validation;

namespace PetMate.Application.Moderation;

public enum ModerationStatus
{
    Approved = 0,
    Rejected = 1,
    Unavailable = 2,
}

/// <summary>Puerto del moderador de contenido. Ante cualquier fallo lanza <see cref="ModerationUnavailableException"/>.</summary>
public interface IContentModerator
{
    /// <summary>Verdadero si el texto es aceptable. No expone categorías ni puntajes: el cliente solo necesita sí o no.</summary>
    Task<bool> IsTextAcceptable(string text, CancellationToken cancellationToken);

    /// <summary>Verdadero si la imagen (bytes ya validados como imagen) es aceptable.</summary>
    Task<bool> IsImageAcceptable(ReadOnlyMemory<byte> image, CancellationToken cancellationToken);
}

/// <summary>El moderador no respondió o está apagado. No lleva detalles del proveedor.</summary>
public sealed class ModerationUnavailableException : Exception
{
    public ModerationUnavailableException()
        : base("La moderación no está disponible.")
    {
    }

    public ModerationUnavailableException(string message)
        : base(message)
    {
    }

    public ModerationUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>Moderación de un texto (spec 004, T-002). <c>ToString</c> no imprime el texto.</summary>
public sealed record CheckTextCommand(string? Text) : ICommand<ModerationStatus>
{
    public const int MaxLength = 2000;

    public override string ToString() => nameof(CheckTextCommand);
}

/// <summary>Moderación de una imagen (hasta 4 MB, ya validada). <c>ToString</c> no imprime los bytes.</summary>
public sealed record CheckImageCommand(ReadOnlyMemory<byte> Image) : ICommand<ModerationStatus>
{
    public override string ToString() => nameof(CheckImageCommand);
}

public sealed class CheckImageHandler(IContentModerator moderator) : IRequestHandler<CheckImageCommand, ModerationStatus>
{
    public async Task<ModerationStatus> Handle(CheckImageCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        try
        {
            return await moderator.IsImageAcceptable(request.Image, cancellationToken).ConfigureAwait(false)
                ? ModerationStatus.Approved
                : ModerationStatus.Rejected;
        }
        catch (ModerationUnavailableException)
        {
            return ModerationStatus.Unavailable;
        }
    }
}

public sealed class CheckTextCommandValidator : IRequestValidator<CheckTextCommand>
{
    public Task<IReadOnlyList<ValidationFailure>> Validate(CheckTextCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        IReadOnlyList<ValidationFailure> failures = string.IsNullOrWhiteSpace(request.Text) || request.Text.Length > CheckTextCommand.MaxLength
            ? [new ValidationFailure("text", $"El texto es obligatorio y debe tener hasta {CheckTextCommand.MaxLength} caracteres.")]
            : [];
        return Task.FromResult(failures);
    }
}

public sealed class CheckTextHandler(IContentModerator moderator) : IRequestHandler<CheckTextCommand, ModerationStatus>
{
    public async Task<ModerationStatus> Handle(CheckTextCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (ProfanityFilter.Contains(request.Text))
        {
            return ModerationStatus.Rejected;
        }

        try
        {
            return await moderator.IsTextAcceptable(request.Text!, cancellationToken).ConfigureAwait(false)
                ? ModerationStatus.Approved
                : ModerationStatus.Rejected;
        }
        catch (ModerationUnavailableException)
        {
            return ModerationStatus.Unavailable;
        }
    }
}
