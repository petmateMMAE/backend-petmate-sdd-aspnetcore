using System.Diagnostics;
using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using PetMate.Application.Assistant;

namespace PetMate.Infrastructure.Assistant;

/// <summary>
/// Proveedor del modelo, leído solo del entorno (pm-171#CA-02). <c>ToString</c> no imprime la clave.
/// </summary>
public sealed record AssistantModelOptions(Uri Endpoint, string ApiKey, string Model, int DailyBudget)
{
    public const string EnabledVariable = "ASSISTANT_ENABLED";
    public const string UrlVariable = "ASSISTANT_API_URL";
    public const string KeyVariable = "ASSISTANT_API_KEY";
    public const string ModelVariable = "ASSISTANT_MODEL";
    public const string BudgetVariable = "ASSISTANT_DAILY_BUDGET";

    public override string ToString() => nameof(AssistantModelOptions);

    /// <summary><c>null</c> (función apagada) salvo interruptor en <c>true</c>, URL HTTPS, clave, modelo y presupuesto positivo.</summary>
    public static AssistantModelOptions? TryRead(Func<string, string?> read)
    {
        ArgumentNullException.ThrowIfNull(read);
        return bool.TryParse(read(EnabledVariable), out var enabled) && enabled
            && Uri.TryCreate(read(UrlVariable), UriKind.Absolute, out var url) && url.Scheme == Uri.UriSchemeHttps
            && read(KeyVariable) is { Length: > 0 } key && !string.IsNullOrWhiteSpace(key) && !key.Any(char.IsControl)
            && read(ModelVariable) is { Length: > 0 } model
            && int.TryParse(read(BudgetVariable), NumberStyles.None, CultureInfo.InvariantCulture, out var budget) && budget > 0
                ? new AssistantModelOptions(url, key.Trim(), model, budget)
                : null;
    }
}

public sealed class DisabledAssistantModel : IAssistantModel
{
    public Task<string> Complete(IReadOnlyList<ChatMessage> messages, CancellationToken cancellationToken)
        => throw new AssistantUnavailableException();
}

/// <summary>
/// Adaptador de «chat completions» con el formato compatible con OpenAI (pm-171), sin paquetes nuevos. Registra solo código de
/// estado, latencia y tokens (pm-176): nunca mensajes, respuesta, cuerpo de error ni clave.
/// </summary>
public sealed partial class OpenAiCompatibleAssistantModel(HttpClient client, AssistantModelOptions options, ILogger<OpenAiCompatibleAssistantModel> logger) : IAssistantModel
{
    // shortcut: límite fijo de salida; ajustarlo al elegir el modelo (pm-169), sobre todo si razona antes de responder.
    private const int MaxOutputTokens = 1000;

    public async Task<string> Complete(IReadOnlyList<ChatMessage> messages, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(messages);
        var started = Stopwatch.GetTimestamp();
        var status = 0;
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, options.Endpoint)
            {
                Content = JsonContent.Create(new
                {
                    model = options.Model,
                    max_completion_tokens = MaxOutputTokens,
                    messages = messages.Select(m => new { role = RoleName(m.Role), content = m.Content }),
                }),
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);
            using var response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
            status = (int)response.StatusCode;
            if (response.IsSuccessStatusCode)
            {
                using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false));
                var root = document.RootElement;
                var content = root.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
                if (!string.IsNullOrWhiteSpace(content))
                {
                    LogCompleted(root, started);

                    return content;
                }
            }
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested
            && exception is HttpRequestException or OperationCanceledException or JsonException or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException)
        {
            // Timeout, red o respuesta inesperada: se informa abajo sin el detalle del proveedor.
        }

        LogFailed(logger, status, Elapsed(started));
        throw new AssistantUnavailableException();
    }

    private void LogCompleted(JsonElement root, long started)
    {
        var elapsed = Elapsed(started);
        var prompt = Tokens(root, "prompt_tokens");
        var completion = Tokens(root, "completion_tokens");
        LogAnswered(logger, elapsed, prompt, completion);
    }

    private static string RoleName(ChatRole role) => role switch
    {
        ChatRole.System => "system",
        ChatRole.Assistant => "assistant",
        _ => "user",
    };

    private static double Elapsed(long started) => Math.Round(Stopwatch.GetElapsedTime(started).TotalMilliseconds, 1);

    private static int Tokens(JsonElement root, string name)
        => root.TryGetProperty("usage", out var usage) && usage.ValueKind == JsonValueKind.Object
            && usage.TryGetProperty(name, out var value) && value.TryGetInt32(out var count)
                ? count
                : -1;

    [LoggerMessage(Level = LogLevel.Information, Message = "Asistente respondió en {ElapsedMs} ms; tokens de entrada {PromptTokens}, de salida {CompletionTokens}.")]
    private static partial void LogAnswered(ILogger logger, double elapsedMs, int promptTokens, int completionTokens);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Asistente no disponible (estado {StatusCode}) tras {ElapsedMs} ms.")]
    private static partial void LogFailed(ILogger logger, int statusCode, double elapsedMs);
}
