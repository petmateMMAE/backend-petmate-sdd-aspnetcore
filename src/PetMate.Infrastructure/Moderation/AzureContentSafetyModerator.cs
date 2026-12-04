using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using PetMate.Application.Moderation;

namespace PetMate.Infrastructure.Moderation;

/// <summary>Proveedor de moderación, leído solo del entorno. <c>ToString</c> no imprime la clave.</summary>
public sealed record ModerationOptions(Uri Endpoint, string ApiKey)
{
    public const string UrlVariable = "MODERATION_API_URL";
    public const string KeyVariable = "MODERATION_API_KEY";

    public override string ToString() => nameof(ModerationOptions);

    /// <summary><c>null</c> (apagado) salvo URL HTTPS y clave sin caracteres de control.</summary>
    public static ModerationOptions? TryRead(Func<string, string?> read)
    {
        ArgumentNullException.ThrowIfNull(read);
        return Uri.TryCreate(read(UrlVariable), UriKind.Absolute, out var url) && url.Scheme == Uri.UriSchemeHttps
            && read(KeyVariable) is { Length: > 0 } key && !string.IsNullOrWhiteSpace(key) && !key.Any(char.IsControl)
                ? new ModerationOptions(url, key.Trim())
                : null;
    }
}

public sealed class DisabledContentModerator : IContentModerator
{
    public Task<bool> IsTextAcceptable(string text, CancellationToken cancellationToken)
        => throw new ModerationUnavailableException();

    public Task<bool> IsImageAcceptable(ReadOnlyMemory<byte> image, CancellationToken cancellationToken)
        => throw new ModerationUnavailableException();
}

/// <summary>
/// Azure AI Content Safety (<c>text:analyze</c> e <c>image:analyze</c>). Rechaza desde severidad baja (2) en Hate y Sexual,
/// y desde media (4) en Violence y SelfHarm (escala de 4 niveles: 0, 2, 4, 6).
/// Registra solo el código de estado: nunca el texto, el cuerpo de la respuesta ni la clave.
/// </summary>
public sealed partial class AzureContentSafetyModerator(HttpClient client, ModerationOptions options, ILogger<AzureContentSafetyModerator> logger) : IContentModerator
{
    // Un insulto simple ("idiota", "hijo de...") sale como Hate 2: con umbral 4 pasaba. Violence y SelfHarm se quedan en 4
    // porque el vocabulario veterinario ("castración, sangró", "sedar", "eutanasia") los activa en 2 sin ser ofensivo.
    private const int RejectFromSeverity = 4;
    private const int RejectFromSeverityStrict = 2;

    private static int ThresholdFor(string category)
        => category is "Hate" or "Sexual" ? RejectFromSeverityStrict : RejectFromSeverity;

    public Task<bool> IsTextAcceptable(string text, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(text);
        return Analyze("contentsafety/text:analyze?api-version=2024-09-01", new { text, outputType = "FourSeverityLevels" }, cancellationToken);
    }

    public Task<bool> IsImageAcceptable(ReadOnlyMemory<byte> image, CancellationToken cancellationToken)
        => Analyze(
            "contentsafety/image:analyze?api-version=2024-09-01",
            new { image = new { content = Convert.ToBase64String(image.Span) }, outputType = "FourSeverityLevels" },
            cancellationToken);

    private async Task<bool> Analyze(string path, object body, CancellationToken cancellationToken)
    {
        var status = 0;
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(options.Endpoint, path))
            {
                Content = JsonContent.Create(body),
            };
            request.Headers.Add("Ocp-Apim-Subscription-Key", options.ApiKey);
            using var response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
            status = (int)response.StatusCode;
            if (response.IsSuccessStatusCode)
            {
                using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false));
                return document.RootElement.GetProperty("categoriesAnalysis").EnumerateArray()
                    .All(c => c.GetProperty("severity").GetInt32() < ThresholdFor(c.GetProperty("category").GetString() ?? string.Empty));
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException or InvalidOperationException)
        {
            LogFailed(logger, status);
            throw new ModerationUnavailableException("La moderación no respondió.", ex);
        }

        LogFailed(logger, status);
        throw new ModerationUnavailableException();
    }

    [LoggerMessage(EventId = 2301, Level = LogLevel.Warning, Message = "Moderación no disponible (estado {Status}).")]
    private static partial void LogFailed(ILogger logger, int status);
}
