using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;
using PetMate.Application.Authentication;

namespace PetMate.Infrastructure.Mail;

/// <summary>
/// Azure Communication Services Email: cadena de conexión (<c>ACS_CONNECTION_STRING</c>, secreta) y remitente del dominio
/// administrado por Azure (<c>ACS_EMAIL_FROM</c>). Sin enlace web: el correo lleva el código para pegarlo en la app.
/// </summary>
public sealed record AcsEmailOptions(Uri Endpoint, string AccessKey, string From)
{
    public const string ConnectionStringVariable = "ACS_CONNECTION_STRING";
    public const string FromVariable = "ACS_EMAIL_FROM";

    public override string ToString() => nameof(AcsEmailOptions);

    public static AcsEmailOptions? TryRead(Func<string, string?> read)
    {
        ArgumentNullException.ThrowIfNull(read);
        var from = read(FromVariable);
        var parts = (read(ConnectionStringVariable) ?? string.Empty)
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(p => p.Split('=', 2))
            .Where(p => p.Length == 2)
            .ToDictionary(p => p[0].ToLowerInvariant(), p => p[1]);
        return parts.TryGetValue("endpoint", out var endpoint) && parts.TryGetValue("accesskey", out var key)
            && Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps
            && !string.IsNullOrWhiteSpace(key) && !string.IsNullOrWhiteSpace(from)
            ? new AcsEmailOptions(uri, key, from.Trim())
            : null;
    }
}

public sealed partial class AcsEmailSender(HttpClient client, AcsEmailOptions options, TimeProvider clock, ILogger<AcsEmailSender> logger) : IEmailSender
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(8);

    public Task<bool> SendPasswordReset(string toEmail, string resetToken, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(toEmail);
        ArgumentException.ThrowIfNullOrWhiteSpace(resetToken);
        var code = System.Net.WebUtility.HtmlEncode(resetToken);
        return Send(
            toEmail,
            "Restablece tu contraseña de PetMate",
            $"<p>Recibimos una solicitud para restablecer tu contraseña de PetMate.</p><p>En la app, elige «Ya tengo un código» e ingresa este código junto con tu contraseña nueva:</p><p><code>{code}</code></p><p>El código vence en 1 hora y solo se puede usar una vez. Si no lo pediste, ignora este correo.</p>",
            cancellationToken);
    }

    public Task<bool> SendVerification(string toEmail, string code, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(toEmail);
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        return Send(
            toEmail,
            "Verifica tu correo de PetMate",
            $"<p>Tu código para verificar tu correo en PetMate es:</p><p><code>{System.Net.WebUtility.HtmlEncode(code)}</code></p><p>Vence en 1 hora. Si no lo pediste, ignora este correo.</p>",
            cancellationToken);
    }

    // La eliminación de cuenta ocurre dentro de la app (sin correo ni URL): no se envía nada.
    public Task<bool> SendAccountDeletion(string toEmail, string deletionToken, CancellationToken cancellationToken) => Task.FromResult(false);

    private async Task<bool> Send(string to, string subject, string html, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(Timeout);
        try
        {
            var body = JsonContent.Create(new
            {
                senderAddress = options.From,
                content = new { subject, html },
                recipients = new { to = new[] { new { address = to } } },
            });
            var bytes = await body.ReadAsByteArrayAsync(timeout.Token).ConfigureAwait(false);
            var pathAndQuery = "/emails:send?api-version=2023-03-31";
            var date = clock.GetUtcNow().UtcDateTime.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
            var hash = Convert.ToBase64String(SHA256.HashData(bytes));
            var signature = Convert.ToBase64String(HMACSHA256.HashData(
                Convert.FromBase64String(options.AccessKey),
                Encoding.UTF8.GetBytes($"POST\n{pathAndQuery}\n{date};{options.Endpoint.Host};{hash}")));

            using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(options.Endpoint, pathAndQuery)) { Content = body };
            request.Headers.TryAddWithoutValidation("x-ms-date", date);
            request.Headers.TryAddWithoutValidation("x-ms-content-sha256", hash);
            request.Headers.TryAddWithoutValidation("Authorization", $"HMAC-SHA256 SignedHeaders=x-ms-date;host;x-ms-content-sha256&Signature={signature}");
            using var response = await client.SendAsync(request, timeout.Token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                LogRejected(logger, (int)response.StatusCode);
                return false;
            }

            return true;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or OperationCanceledException or FormatException)
        {
            LogFailed(logger, exception.GetType().Name);
            return false;
        }
    }

    [LoggerMessage(EventId = 2104, Level = LogLevel.Warning, Message = "Correo no enviado: Communication Services respondió {Status}.")]
    private static partial void LogRejected(ILogger logger, int status);

    [LoggerMessage(EventId = 2105, Level = LogLevel.Warning, Message = "Correo no enviado: fallo o espera agotada de Communication Services ({Kind}).")]
    private static partial void LogFailed(ILogger logger, string kind);
}
